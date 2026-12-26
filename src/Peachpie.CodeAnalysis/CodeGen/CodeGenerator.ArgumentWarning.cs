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
        /// A call whose failed argument conversion jumps to <see cref="FailLabel"/> (with the stack as before the call) instead of throwing.
        /// </summary>
        internal sealed class ArgumentFailure
        {
            /// <summary>The routine is not called; the call gives <c>NULL</c>.</summary>
            public readonly object FailLabel = new object();

            /// <summary>Number of values the call pushed on the stack so far (the instance, arguments already loaded); popped on failure.</summary>
            public int Loaded;
        }

        /// <summary>The failure of the argument being converted, see <see cref="EmitThrowTypeError"/>; <c>null</c> otherwise.</summary>
        ArgumentFailure _activeArgumentFailure;

        /// <summary>The module is compiled for PHP 7.</summary>
        internal static bool IsPhp7(PhpCompilation compilation) => compilation.Options.LanguageVersion.Major < 8;

        /// <summary>
        /// A parameter of a library routine whose argument PHP 7 checks with the warning (or <c>TypeError</c>) of <see cref="TypeErrorSite.IsLibraryArgument_Php7"/>:
        /// scalars, strings and arrays passed by value. Other parameters (<c>PhpValue</c>, <c>int|float</c>, objects, classes, resources, callables,
        /// nullable value types, <c>params</c> arrays) keep their conversion.
        /// </summary>
        internal static bool IsCheckedLibraryParameter_Php7(PhpCompilation compilation, ParameterSymbol p)
        {
            if (!IsPhp7(compilation) || p.RefKind != RefKind.None || p.IsParams || p.IsImplicitlyDeclared || DetermineStrictSemantic(p))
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
        /// Emits the conversion of an element of a params array (<see cref="ConvertsParamsElements"/>) by <paramref name="convert"/>.
        /// At PHP 7, a failed conversion raises the warning instead of the call (<see cref="EmitConvertArgument"/>), in every mode (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>).
        /// </summary>
        /// <param name="loaded">Values on the stack below the element (the instance, the arguments loaded so far, the array being filled and the index).</param>
        /// <param name="srcindex">The element's position is known only at run time: a local with its PHP argument number minus one, for the message.</param>
        void EmitConvertParamsElement(ParameterSymbol p, TypeSymbol element, int index, ArgumentFailure failure, int loaded, System.Action convert, LocalDefinition srcindex = null)
        {
            var savedNumber = _activeArgumentIndex;
            _activeArgumentIndex = srcindex;
            try
            {
                if (failure != null && IsCheckedParamsElement_Php7(DeclaringCompilation, p))
                {
                    var saved = failure.Loaded;
                    failure.Loaded = loaded;
                    EmitConvertArgument(failure, convert);
                    failure.Loaded = saved;
                }
                else
                {
                    convert();
                }
            }
            finally
            {
                _activeArgumentIndex = savedNumber;
            }
        }

        /// <summary>The local of <see cref="EmitConvertParamsElement"/>'s <c>srcindex</c> while the element is converted; <c>null</c> otherwise.</summary>
        LocalDefinition _activeArgumentIndex;

        /// <summary>
        /// Loads the message of a failed conversion. A message with <see cref="TypeErrorMessages.ArgumentNumberMarker"/> (an element whose position is known only at run time)
        /// gets the number there. Template: <c>message.Replace("{#}", (srcindex + 1).ToString())</c>.
        /// </summary>
        internal void EmitTypeErrorMessage(string message)
        {
            _il.EmitStringConstant(message);

            if (_activeArgumentIndex != null && message.Contains(TypeErrorMessages.ArgumentNumberMarker))
            {
                var number = GetTemporaryLocal(CoreTypes.Int32, immediateReturn: true);
                _il.EmitLocalLoad(_activeArgumentIndex);
                _il.EmitIntConstant(1);
                _il.EmitOpCode(ILOpCode.Add);
                _il.EmitLocalStore(number);

                _il.EmitStringConstant(TypeErrorMessages.ArgumentNumberMarker);
                _il.EmitLocalAddress(number);
                EmitCall(ILOpCode.Call, (MethodSymbol)CoreTypes.Int32.Symbol.GetMembers(WellKnownMemberNames.ObjectToString).OfType<MethodSymbol>().Single(m => m.ParameterCount == 0));
                EmitCall(ILOpCode.Callvirt, (MethodSymbol)CoreTypes.String.Symbol.GetMembers("Replace").OfType<MethodSymbol>().Single(m => m.ParameterCount == 2 && m.Parameters[0].Type.SpecialType == SpecialType.System_String && m.Parameters[1].Type.SpecialType == SpecialType.System_String));
            }
        }

        /// <summary>
        /// The params parameter of a library routine whose elements PHP 7 checks with the warning of <see cref="TypeErrorSite.IsArrayCheck_Php7"/>
        /// (<c>params PhpArray[]</c>: <c>array_merge</c>, <c>array_map</c>, ...); see <see cref="ConvertsParamsElements"/>.
        /// </summary>
        internal static bool IsCheckedParamsElement_Php7(PhpCompilation compilation, ParameterSymbol p) =>
            IsPhp7(compilation) && p.IsParams && ConvertsParamsElements(p) && p.ContainingSymbol is MethodSymbol method && IsArrayCheckRoutine_Php7(compilation, method);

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
            if (method == null || !IsPhp7(compilation) || method.MethodKind == MethodKind.Constructor || args.IsDefaultOrEmpty)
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
        /// method(tmp_this, convert(tmp_1), ..., convert(tmp_n))  // a failed conversion: pop, Conversions.ArgumentWarning_Php7(ctx, value, "f() expects ..."), goto fail
        /// result = (PhpValue)call; goto end;    // a reference type (string, PhpArray, objects) stays as it is
        /// fail: result = NULL;                   // or null
        /// end:
        /// </code>
        /// Arguments unpacked from an array are all evaluated into the array before any conversion, as by <see cref="EmitCall_UnpackingArgs"/>.
        /// </summary>
        /// <returns>The routine's type if it is a reference type, <c>void</c> if the routine returns <c>void</c>, otherwise <c>PhpValue</c>.</returns>
        internal TypeSymbol EmitCallArgumentWarnings_Php7(ILOpCode code, MethodSymbol method, BoundExpression thisExpr, ImmutableArray<BoundArgument> arguments, bool unpacking, BoundTypeRef staticType, BoundAccess access)
        {
            var failure = new ArgumentFailure();
            var temps = new List<LocalDefinition>();

            if (!unpacking)
            {
                // the instance and the arguments, in order, before any conversion
                thisExpr = EvaluateToTemporary(thisExpr, method, temps);
                arguments = EvaluateArgumentsToTemporaries(method, arguments, temps);
            }

            var stack = unpacking
                ? EmitCall_UnpackingArgs(code, method, thisExpr, arguments, staticType, failure)
                : EmitCall(code, method, thisExpr, arguments, staticType, failure);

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
            _il.MarkLabel(failure.FailLabel);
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
            var ps = method.Parameters;
            int pi = 0;
            while (pi < ps.Length && ps[pi].IsImplicitlyDeclared && !ps[pi].IsParams)
            {
                pi++;
            }

            var result = ImmutableArray.CreateBuilder<BoundArgument>(arguments.Length);

            for (int ai = 0; ai < arguments.Length; ai++, pi++)
            {
                var arg = arguments[ai];
                var p = pi < ps.Length ? ps[pi] : (ps.Length != 0 && ps[ps.Length - 1].IsParams ? ps[ps.Length - 1] : null);

                if (arg.Value.ConstantValue.HasValue || (p != null && p.RefKind != RefKind.None && !p.IsParams))
                {
                    result.Add(arg);
                    continue;
                }

                var expr = arg.Value;
                var type = Emit(expr);
                result.Add(BoundArgument.Create(StoreToTemporary(type, expr.TypeRefMask, temps)));
            }

            return result.MoveToImmutable();
        }

        /// <summary>Stores the value on the stack in a new temporary and gives an expression reading it.</summary>
        BoundExpression StoreToTemporary(TypeSymbol type, TypeRefMask typeHint, List<LocalDefinition> temps)
        {
            var tmp = GetTemporaryLocal(type);
            _il.EmitLocalStore(tmp);
            temps.Add(tmp);

            return new BoundVariableRef(new BoundVariableName(new VariableName("<arg>")))
            {
                Variable = new PlaceReference(new LocalPlace(tmp)),
                Access = BoundAccess.Read,
                TypeRefMask = typeHint,
            };
        }

        /// <summary>
        /// Converts an argument in the call of <paramref name="failure"/>: a failed conversion of a <see cref="TypeErrorSite.IsLibraryArgument_Php7"/> parameter
        /// raises the warning and jumps to <see cref="ArgumentFailure.FailLabel"/>.
        /// </summary>
        void EmitConvertArgument(ArgumentFailure failure, System.Action convert)
        {
            var saved = _activeArgumentFailure;
            _activeArgumentFailure = failure;
            try
            {
                convert();
            }
            finally
            {
                _activeArgumentFailure = saved;
            }
        }

        /// <summary>
        /// Instead of throwing (<see cref="EmitThrowTypeError"/>):
        /// pop the values of the call, <c>Conversions.ArgumentWarning_Php7(ctx, (PhpValue)v, message)</c>, goto fail.
        /// </summary>
        void EmitArgumentWarning(ConversionPlan<TypeSymbol, MethodSymbol> plan, LocalDefinition v, string message)
        {
            var failure = _activeArgumentFailure;

            for (int i = 0; i < failure.Loaded; i++)
            {
                _il.EmitOpCode(ILOpCode.Pop);
            }

            EmitLoadContext();
            _il.EmitLocalLoad(v);
            if (plan.From != CoreTypes.PhpValue)
            {
                EmitConvertToPhpValue(plan.From, 0);
            }
            EmitTypeErrorMessage(message);
            EmitCall(ILOpCode.Call, (MethodSymbol)CoreTypes.Conversions.Symbol.GetMembers("ArgumentWarning_Php7").Single());

            _il.EmitBranch(ILOpCode.Br, failure.FailLabel);

            // the code after continues with the values of the call on the stack
            _il.AdjustStack(failure.Loaded);
        }
    }
}
