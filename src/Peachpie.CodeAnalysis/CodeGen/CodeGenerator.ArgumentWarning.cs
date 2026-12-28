using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Diagnostics;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeGen;
using Pchp.CodeAnalysis.FlowAnalysis;
using Pchp.CodeAnalysis.Semantics;
using Pchp.CodeAnalysis.Symbols;
using Devsense.PHP.Syntax;

namespace Pchp.CodeAnalysis.CodeGen
{
    /// <summary>
    /// PHP 7: an argument of a library routine that does not convert to its parameter in coercive mode raises <c>E_WARNING</c>
    /// "f() expects parameter 1 to be int, string given", the routine is not called and the call gives <c>NULL</c>
    /// (strict mode and constructors throw <c>TypeError</c> with the same text).
    /// PHP evaluates all the arguments first, then converts them in order and stops at the first failure.
    /// </summary>
    partial class CodeGenerator
    {
        /// <summary>
        /// A parameter of a library routine whose argument PHP 7 checks with the warning (or <c>TypeError</c>) of <see cref="TypeErrorSite.IsLibraryArgument_Php7"/>:
        /// scalars, strings and arrays passed by value. Other parameters (<c>PhpValue</c>, <c>int|float</c>, objects, classes, resources, callables,
        /// nullable value types, <c>params</c> arrays) keep their conversion.
        /// </summary>
        internal static bool IsCheckedLibraryParameter_Php7(PhpCompilation compilation, ParameterSymbol p)
        {
            if (!compilation.ArgumentErrorsWarn() || p.RefKind != RefKind.None || p.IsParams || p.IsImplicitlyDeclared || DetermineStrictSemantic(p))
            {
                return false;
            }

            var t = p.ContainingType;
            if (t == null || t.IsPhpSourceFile() || t.IsPhpUserType())
            {
                return false;
            }

            switch (compilation.Conversions.TypeFacts.Classify(p.Type))
            {
                case PhpKind.Boolean:
                case PhpKind.Long:
                case PhpKind.Int32:
                case PhpKind.Double:
                case PhpKind.String:
                case PhpKind.PhpString:
                case PhpKind.PhpArray:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The params parameter of a library routine (<c>params PhpArray[]</c> of <c>array_merge</c>, <c>array_map</c>, ...): its elements are the routine's arguments
        /// and are converted as arguments are (the resolver, in the argument's mode, <see cref="GetParamsElementTypeErrorSite"/>), not cast.
        /// Elements of type <c>PhpValue</c> and <c>PhpAlias</c> need no conversion; params of user routines (<c>array ...$a</c>) and of other .NET methods
        /// (<c>params string[]</c> of <c>System\IO\Path::Combine</c>) keep their conversion.
        /// </summary>
        internal static bool ConvertsParamsElements(ParameterSymbol p)
        {
            if (!p.IsParams || p.RefKind != RefKind.None || !(p.Type is ArrayTypeSymbol arr))
            {
                return false;
            }

            var t = p.ContainingType;
            if (t == null || t.IsPhpSourceFile() || t.IsPhpUserType() || DetermineClrSemantic(p))
            {
                return false;
            }

            return !arr.ElementType.Is_PhpValue() && !arr.ElementType.Is_PhpAlias();
        }

        /// <summary>The target of an element of a params array (<see cref="ConvertsParamsElements"/>): <c>null</c> passes, as for the other library parameters (#1238).</summary>
        static TargetType<TypeSymbol> GetParamsElementTarget(TypeSymbol element) => new TargetType<TypeSymbol>(element, allowsNull: true);

        /// <summary>
        /// The params parameter of a library routine whose elements PHP 7 checks with the warning of <see cref="TypeErrorSite.IsArrayCheck_Php7"/>
        /// (<c>params PhpArray[]</c>: <c>array_merge</c>, <c>array_map</c>, ...); see <see cref="ConvertsParamsElements"/>.
        /// </summary>
        internal static bool IsCheckedParamsElement_Php7(PhpCompilation compilation, ParameterSymbol p) =>
            compilation.ArgumentErrorsWarn() && p.IsParams && ConvertsParamsElements(p) && p.ContainingSymbol is MethodSymbol method && IsArrayCheckRoutine_Php7(compilation, method);

        /// <summary>
        /// A parameter whose failed conversion raises the PHP 7 warning in the caller's mode (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>):
        /// with <c>strict_types</c>, only the arrays PHP 7 checks in the body.
        /// </summary>
        static bool RaisesArgumentWarning_Php7(PhpCompilation compilation, bool strictTypes, ParameterSymbol p) =>
            IsCheckedParamsElement_Php7(compilation, p) ||
            (IsCheckedLibraryParameter_Php7(compilation, p) && (!strictTypes || IsArrayCheckParameter_Php7(compilation, p)));

        /// <summary>
        /// Whether an argument of type <paramref name="mask"/> may not convert to <paramref name="ptype"/>, the type of a parameter (<see cref="IsCheckedLibraryParameter_Php7"/>)
        /// or of a params element (<see cref="IsCheckedParamsElement_Php7"/>).
        /// <c>null</c> converts to all of them (as library parameters take it).
        /// </summary>
        static bool MayFailArgument_Php7(PhpCompilation compilation, TypeRefContext ctx, TypeSymbol ptype, TypeRefMask mask)
        {
            if (mask.IsAnyType || mask.IsRef || mask.IsUninitialized || ctx == null)
            {
                return true;
            }

            TypeRefMask safe;
            switch (compilation.Conversions.TypeFacts.Classify(ptype))
            {
                case PhpKind.Long:
                case PhpKind.Int32:
                    safe = ctx.GetLongTypeMask() | ctx.GetBooleanTypeMask();
                    break;
                case PhpKind.Double:
                    safe = ctx.GetLongTypeMask() | ctx.GetDoubleTypeMask() | ctx.GetBooleanTypeMask();
                    break;
                case PhpKind.Boolean:
                case PhpKind.String:
                case PhpKind.PhpString:
                    safe = ctx.GetLongTypeMask() | ctx.GetDoubleTypeMask() | ctx.GetBooleanTypeMask() | ctx.GetStringTypeMask() | ctx.GetWritableStringTypeMask();
                    break;
                case PhpKind.PhpArray:
                    safe = ctx.GetArrayTypeMask();
                    break;
                default:
                    return false;
            }

            safe |= ctx.GetNullTypeMask();

            return (mask.TypesMask & ~safe.TypesMask) != 0;
        }

        /// <summary>
        /// Whether a call of <paramref name="method"/> with <paramref name="args"/> raises the PHP 7 warning instead of the call when an argument does not convert,
        /// so the call may give <c>NULL</c>. The same for the type analysis (the call's type includes <c>null</c>) and the emitter.
        /// In strict mode only for the arrays PHP 7 checks in the body (<see cref="RaisesArgumentWarning_Php7(PhpCompilation, bool, ParameterSymbol)"/>);
        /// not for constructors (they throw <c>TypeError</c>), and not when the call's value is accessed for writing or by reference.
        /// </summary>
        internal static bool IsArgumentWarningCall_Php7(PhpCompilation compilation, bool strictTypes, MethodSymbol method, ImmutableArray<BoundArgument> args, BoundAccess access, TypeRefContext ctx)
        {
            if (method == null || !compilation.ArgumentErrorsWarn() || method.MethodKind == MethodKind.Constructor || args.IsDefaultOrEmpty)
            {
                return false;
            }

            if (!(access.IsNone || (access.IsRead && !access.IsEnsure && !access.IsWrite)))
            {
                return false;
            }

            if (method.HasThis && method.ContainingType.IsValueType)
            {
                return false;
            }

            var ps = method.Parameters;
            int pi = 0;
            while (pi < ps.Length && ps[pi].IsImplicitlyDeclared && !ps[pi].IsParams)
            {
                pi++;
            }

            for (int ai = 0; ai < args.Length && pi < ps.Length; ai++, pi++)
            {
                var p = ps[pi];

                if (args[ai].IsUnpacking)
                {
                    // the values are not known: any parameter from here on
                    for (; pi < ps.Length; pi++)
                    {
                        if (RaisesArgumentWarning_Php7(compilation, strictTypes, ps[pi])) return true;
                    }

                    return false;
                }

                if (p.IsParams)
                {
                    // the remaining arguments are its elements
                    if (!IsCheckedParamsElement_Php7(compilation, p))
                    {
                        return false;
                    }

                    var element = ((ArrayTypeSymbol)p.Type).ElementType;
                    for (; ai < args.Length; ai++)
                    {
                        if (args[ai].IsUnpacking || MayFailArgument_Php7(compilation, ctx, element, args[ai].Value.TypeRefMask)) return true;
                    }

                    return false;
                }

                if (RaisesArgumentWarning_Php7(compilation, strictTypes, p) && MayFailArgument_Php7(compilation, ctx, p.Type, args[ai].Value.TypeRefMask))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// <see cref="IsArgumentWarningCall_Php7(PhpCompilation, bool, MethodSymbol, ImmutableArray{BoundArgument}, BoundAccess, TypeRefContext)"/> for a call in this routine.
        /// </summary>
        internal bool IsArgumentWarningCall_Php7(MethodSymbol method, ImmutableArray<BoundArgument> arguments, BoundAccess access) =>
            IsArgumentWarningCall_Php7(DeclaringCompilation, IsStrictTypes, method, arguments, access, TypeRefContext);

        /// <summary>
        /// Emits the call of a library routine at PHP 7 when an argument may not convert (<see cref="IsArgumentWarningCall_Php7(PhpCompilation, bool, MethodSymbol, ImmutableArray{BoundArgument}, BoundAccess, TypeRefContext)"/>).
        /// Template:
        /// <code>
        /// tmp_this = INSTANCE; tmp_1 = ARG1; ... tmp_n = ARGn;   // all the arguments first (not those passed by reference)
        /// TryX1OrWarn(tmp_1, ctx, 1, "f", out s_1) &amp;&amp; ... &amp;&amp; TryXnOrWarn(tmp_n, ctx, n, "f", out s_n)   // then the conversions, in order
        ///     ? (PhpValue)method(tmp_this, s_1, ..., s_n)        // a reference type (string, PhpArray, objects) stays as it is
        ///     : NULL;                                            // or null
        /// </code>
        /// Arguments the routine does not check convert as they do, in their order. Arguments unpacked from an array are all evaluated into the array first, then converted in order (<see cref="EmitCall_UnpackingArgs"/>).
        /// </summary>
        /// <returns>The routine's type if it is a reference type, <c>void</c> if the routine returns <c>void</c>, otherwise <c>PhpValue</c>.</returns>
        internal TypeSymbol EmitCallArgumentWarnings_Php7(ILOpCode code, MethodSymbol method, BoundExpression thisExpr, ImmutableArray<BoundArgument> arguments, bool unpacking, BoundTypeRef staticType, BoundAccess access)
        {
            var failLbl = new object();
            var temps = new List<LocalDefinition>();

            thisExpr = EvaluateToTemporary(thisExpr, method, temps);

            var stack = unpacking
                ? EmitCall_UnpackingArgs(code, method, thisExpr, arguments, staticType, failLbl)
                : EmitCall(code, method, thisExpr, ConvertArgumentsToTemporaries(method, EvaluateArgumentsToTemporaries(method, arguments, temps), failLbl, temps), staticType);

            stack = EmitMethodAccess(stack, method, access);

            var endLbl = new object();
            var isvoid = stack.SpecialType == SpecialType.System_Void;

            // a reference type keeps its type, NULL is a null reference (as a library routine returns NULL); other types become PhpValue
            var asnull = !isvoid && stack.IsReferenceType;
            if (!isvoid && !asnull)
            {
                stack = EmitConvertToPhpValue(stack, 0);
            }

            _il.EmitBranch(ILOpCode.Br, endLbl);

            if (!isvoid)
            {
                _il.AdjustStack(-1); // the value is not on the stack at the label
            }

            // fail: NULL
            _il.MarkLabel(failLbl);
            if (asnull)
            {
                _il.EmitNullConstant();
            }
            else if (!isvoid)
            {
                Emit_PhpValue_Null();
            }

            _il.MarkLabel(endLbl);

            foreach (var t in temps)
            {
                ReturnTemporaryLocal(t);
            }

            return stack;
        }
        /// <summary>The instance of an instance method in a temporary, or <c>null</c>.</summary>
        BoundExpression EvaluateToTemporary(BoundExpression thisExpr, MethodSymbol method, List<LocalDefinition> temps)
        {
            if (thisExpr == null)
            {
                return null;
            }

            if (!method.HasThis)
            {
                // evaluated for its side effects, as EmitCall does
                EmitPop(Emit(thisExpr));
                return null;
            }

            var type = method.ContainingType;
            EmitConvert(thisExpr, type);
            return StoreToTemporary(type, thisExpr.TypeRefMask, temps);
        }

        /// <summary>
        /// The arguments passed by value in temporaries (constants as they are), in order;
        /// arguments passed by reference stay as they are and are loaded when the routine is called.
        /// </summary>
        ImmutableArray<BoundArgument> EvaluateArgumentsToTemporaries(MethodSymbol method, ImmutableArray<BoundArgument> arguments, List<LocalDefinition> temps)
        {
            var result = ImmutableArray.CreateBuilder<BoundArgument>(arguments.Length);

            for (int i = 0; i < arguments.Length; i++)
            {
                var arg = arguments[i];
                var p = ArgumentParameter(method, i);

                if (arg.Value.ConstantValue.HasValue || (p != null && p.RefKind != RefKind.None && !p.IsParams))
                {
                    result.Add(arg);
                    continue;
                }

                var expr = arg.Value;
                result.Add(BoundArgument.Create(StoreToTemporary(Emit(expr), expr.TypeRefMask, temps)));
            }

            return result.MoveToImmutable();
        }

        /// <summary>
        /// The arguments (<see cref="EvaluateArgumentsToTemporaries"/>) converted to their parameters in temporaries, in order.
        /// A failed conversion of an argument that raises the PHP 7 warning (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>) jumps to <paramref name="failLbl"/>.
        /// Arguments passed by reference, and elements of a params array that are not converted (<see cref="ConvertsParamsElements"/>), stay as they are.
        /// </summary>
        ImmutableArray<BoundArgument> ConvertArgumentsToTemporaries(MethodSymbol method, ImmutableArray<BoundArgument> arguments, object failLbl, List<LocalDefinition> temps)
        {
            var result = ImmutableArray.CreateBuilder<BoundArgument>(arguments.Length);

            for (int i = 0; i < arguments.Length; i++)
            {
                var arg = arguments[i];
                var p = ArgumentParameter(method, i);

                if (p == null || (p.IsParams ? !ConvertsParamsElements(p) : p.RefKind != RefKind.None))
                {
                    result.Add(arg);
                    continue;
                }

                TypeSymbol type;
                if (p.IsParams)
                {
                    type = ((ArrayTypeSymbol)p.Type).ElementType;
                    EmitConvertParamsElement(p, EmitArgumentValue(arg.Value), i - PhpParameterIndex(method, p), failLbl);
                }
                else
                {
                    type = p.Type;
                    EmitLoadArgument(p, arg.Value, null, failLbl);
                }

                result.Add(BoundArgument.Create(StoreToTemporary(type, arg.Value.TypeRefMask, temps)));
            }

            return result.MoveToImmutable();
        }

        /// <summary>
        /// Converts the value on the stack to an element of the params array <paramref name="p"/> (<see cref="ConvertsParamsElements"/>), as an argument;
        /// at PHP 7 a failed conversion of an element PHP 7 checks (<see cref="IsCheckedParamsElement_Php7"/>) raises the warning, in every mode, and jumps to <paramref name="failLbl"/> if it is given.
        /// </summary>
        /// <param name="index">0-based index of the element, or <c>-1</c> if it is known only at run time: <paramref name="argumentIndex"/>, the PHP argument's position.</param>
        void EmitConvertParamsElement(ParameterSymbol p, TypeSymbol from, int index, object failLbl, LocalDefinition argumentIndex = null)
        {
            var element = ((ArrayTypeSymbol)p.Type).ElementType;
            var target = GetParamsElementTarget(element);
            var mode = GetArgumentConversionMode(p);
            var site = GetParamsElementTypeErrorSite(p, element, index);

            if (failLbl != null && site.HasValue && IsCheckedParamsElement_Php7(DeclaringCompilation, p))
            {
                EmitConvertArgumentOrWarn_Php7(from, target, mode, site.Value, failLbl, argumentIndex);
            }
            else
            {
                EmitConvert(from, 0, target, mode, site, argumentIndex);
            }
        }

        /// <summary>
        /// Emits the value of an argument to convert at run time: a constant of its natural type (as <c>EmitConvert</c> converts a constant argument), otherwise the expression.
        /// </summary>
        TypeSymbol EmitArgumentValue(BoundExpression expr)
        {
            if (expr.ConstantValue.HasValue && NaturalConstantType(expr.ConstantValue.Value) is TypeSymbol natural)
            {
                var value = expr.ConstantValue.Value;
                return value == null ? Emit_PhpValue_Null() : EmitLoadConstant(value, natural);
            }

            return Emit(expr);
        }

        /// <summary>The parameter of the argument at <paramref name="index"/>: the params parameter for the arguments from its position on; <c>null</c> if there is none.</summary>
        static ParameterSymbol ArgumentParameter(MethodSymbol method, int index)
        {
            var ps = method.Parameters;
            var pi = PhpParameterIndex(method, null) + index;

            return pi < ps.Length ? ps[pi] : (ps.Length != 0 && ps[ps.Length - 1].IsParams ? ps[ps.Length - 1] : null);
        }

        /// <summary>The index of <paramref name="p"/> among the parameters of <paramref name="method"/>, after the implicit ones; the first after them if <paramref name="p"/> is <c>null</c>.</summary>
        static int PhpParameterIndex(MethodSymbol method, ParameterSymbol p)
        {
            var ps = method.Parameters;
            int first = 0;
            while (first < ps.Length && ps[first].IsImplicitlyDeclared && !ps[first].IsParams)
            {
                first++;
            }

            return p != null ? p.Ordinal - first : first;
        }

        /// <summary>Stores the value on the stack in a new temporary and gives an expression reading it.</summary>
        BoundExpression StoreToTemporary(TypeSymbol type, TypeRefMask typeHint, List<LocalDefinition> temps)
        {
            return new BoundVariableRef(new BoundVariableName(new VariableName("<arg>")))
            {
                Variable = new PlaceReference(new LocalPlace(StoreToLocal(type, temps))),
                Access = BoundAccess.Read,
                TypeRefMask = typeHint,
            };
        }

        /// <summary>Stores the value on the stack in a new temporary.</summary>
        LocalDefinition StoreToLocal(TypeSymbol type, List<LocalDefinition> temps)
        {
            var tmp = GetTemporaryLocal(type);
            _il.EmitLocalStore(tmp);
            temps.Add(tmp);
            return tmp;
        }
    }
}
