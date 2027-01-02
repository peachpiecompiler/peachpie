using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeGen;
using Pchp.CodeAnalysis.FlowAnalysis;
using Pchp.CodeAnalysis.Semantics;
using Peachpie.CodeAnalysis.Utilities;
using Pchp.CodeAnalysis.Semantics.TypeRef;
using Pchp.CodeAnalysis.Symbols;
using Devsense.PHP.Syntax;
using Ast = Devsense.PHP.Syntax.Ast;

namespace Pchp.CodeAnalysis.CodeGen
{
    partial class CodeGenerator
    {
        #region Modes: the one place that decides how a value converts

        /// <summary>
        /// The file of the code being emitted declares <c>strict_types=1</c>.
        /// </summary>
        bool IsStrictTypes => ContainingFile != null && ContainingFile.StrictTypes;

        /// <summary>
        /// Conversion mode of an argument passed to <paramref name="targetp"/> from this routine.
        /// The calling file's <c>strict_types</c>: strict for all routines; otherwise user routines coercive,
        /// library routines coercive with <c>null</c> to scalars allowed.
        /// </summary>
        internal ConversionMode GetArgumentConversionMode(ParameterSymbol targetp)
        {
            if (IsStrictTypes) return ConversionMode.Strict;

            return DetermineStrictSemantic(targetp) ? ConversionMode.Coerce : ConversionMode.CoerceInternal;
        }

        /// <summary>
        /// Conversion mode of a value returned from this routine (a declared return type):
        /// the declaring file's <c>strict_types</c>.
        /// </summary>
        internal ConversionMode GetReturnConversionMode() => IsStrictTypes ? ConversionMode.Strict : ConversionMode.Coerce;

        /// <summary>
        /// Conversion mode of the check a routine does on entry for its parameters with a declared type narrower than their CLR type.
        /// The routine does not know the caller's <c>strict_types</c>, so coercive.
        /// </summary>
        internal ConversionMode GetParameterCheckConversionMode() => ConversionMode.Coerce;

        /// <summary>
        /// Conversion mode of a value stored to a property or a field from this routine:
        /// the <c>strict_types</c> of the file of the assignment, as for an argument to a user routine.
        /// </summary>
        internal ConversionMode GetFieldStoreConversionMode() => IsStrictTypes ? ConversionMode.Strict : ConversionMode.Coerce;

        /// <summary>
        /// Loads the packed <see cref="ConversionCallSite"/> constant of a dynamic call site in this routine:
        /// the caller's mode and the language version of this module, so the runtime binder converts the arguments as a direct call would.
        /// The mode is the calling file's <c>strict_types</c>: <see cref="ConversionMode.Strict"/> or <see cref="ConversionMode.Coerce"/>.
        /// </summary>
        internal void EmitLoadConversionCallSite()
        {
            var mode = IsStrictTypes ? ConversionMode.Strict : ConversionMode.Coerce;
            Builder.EmitIntConstant(ConversionCallSite.Pack(mode, DeclaringCompilation.Options.LanguageVersion));
        }

        /// <summary>
        /// A call of a callable value from this routine (<c>$f(...)</c>, or <c>call_user_func()</c> resolved at compile time as PHP compiles it)
        /// passes the caller's <see cref="ConversionCallSite"/>, so the callee converts the arguments in the caller's mode.
        /// Only a strict file needs it; otherwise the callee's own (coercive) mode applies, as the runtime binds it anyway.
        /// </summary>
        internal bool CallablesTakeConversionCallSite => IsStrictTypes;

        #endregion

        #region Targets

        /// <summary>
        /// The target of a parameter: its CLR type and, for a PHP parameter typed as <c>PhpValue</c>, its declared PHP types.
        /// Used by the routine's own check on entry and to describe the parameter (<c>[PhpDeclaredType]</c>).
        /// </summary>
        internal static TargetType<TypeSymbol> GetParameterTarget(PhpCompilation compilation, ParameterSymbol targetp)
        {
            if (targetp is SourceParameterSymbol srcp && srcp.Syntax != null)
            {
                return GetDeclaredTarget(compilation, srcp.Type, srcp.Syntax.TypeHint, srcp.Routine.ContainingType as SourceTypeSymbol, srcp.DefaultsToNull);
            }

            return new TargetType<TypeSymbol>(targetp.Type, allowsNull: !targetp.HasNotNull);
        }

        /// <summary>
        /// The target of an argument passed to <paramref name="targetp"/> in <paramref name="mode"/>.
        /// A <c>PhpValue</c> parameter with narrower declared PHP types is converted by the callee on entry (coercive),
        /// so the caller only passes a <c>PhpValue</c>; a strict caller keeps the declared types (the callee does not know the caller's mode).
        /// </summary>
        internal TargetType<TypeSymbol> GetArgumentTarget(ParameterSymbol targetp, ConversionMode mode)
        {
            var target = GetParameterTarget(DeclaringCompilation, targetp);

            if (target.Members.Length != 0 && mode != ConversionMode.Strict && targetp is SourceParameterSymbol srcp && !srcp.IsFake)
            {
                return new TargetType<TypeSymbol>(target.Clr, allowsNull: true);
            }

            return target;
        }

        /// <summary>
        /// The target of a value returned from this routine, or <c>null</c> if the routine has no declared return type.
        /// </summary>
        internal TargetType<TypeSymbol>? GetReturnTarget() => this.Routine != null ? GetReturnTarget(DeclaringCompilation, this.Routine) : default;

        /// <summary>
        /// The target of a value returned from <paramref name="routine"/>, or <c>null</c> if the routine has no declared return type.
        /// Also describes the return value (<c>[return: PhpDeclaredType]</c>).
        /// </summary>
        internal static TargetType<TypeSymbol>? GetReturnTarget(PhpCompilation compilation, SourceRoutineSymbol routine) => routine.SyntaxReturnType != null
            ? GetDeclaredTarget(compilation, routine.ReturnType, routine.SyntaxReturnType, routine.ContainingType as SourceTypeSymbol, defaultsToNull: false)
            : default(TargetType<TypeSymbol>?);

        /// <summary>
        /// What a failed conversion of an argument passed to <paramref name="targetp"/> does: for a parameter of a user routine of this compilation,
        /// <c>TypeError</c> worded by the runtime from the routine's metadata; at PHP 7, for a checked library parameter, PHP 7's <c>TypeError</c> or warning;
        /// otherwise <c>null</c> (parameters filled from an implicit params array, the other library parameters).
        /// </summary>
        internal ConversionError GetArgumentError(ParameterSymbol targetp)
        {
            var srcp = targetp as SourceParameterSymbol ?? (targetp.OriginalDefinition as SynthesizedParameterSymbol)?.SourceParameter; // a copy: an overload, a CLR constructor, a trait method in the class using the trait

            return srcp != null && srcp.Syntax != null && !srcp.IsFake
                ? ConversionError.ForDeclaration((MethodSymbol)targetp.ContainingSymbol, targetp.Ordinal)
                : ConversionError.For(GetLibraryArgumentTypeErrorSite_Php7(DeclaringCompilation, targetp));
        }

        /// <summary>At PHP 7, a library parameter PHP 7 checks as PHP 7 names it (<c>f() expects parameter 1 to be int, string given</c>); otherwise <c>null</c>.</summary>
        internal static TypeErrorSite? GetLibraryArgumentTypeErrorSite_Php7(PhpCompilation compilation, ParameterSymbol targetp)
        {
            if (IsCheckedLibraryParameter_Php7(compilation, targetp) && targetp.ContainingSymbol is MethodSymbol method)
            {
                // PHP 7: "f() expects parameter 1 to be int, string given", the number among the parameters PHP sees
                var number = PhpParameterNumber(method, targetp);

                if (IsArrayCheckParameter_Php7(compilation, targetp))
                {
                    return TypeErrorSite.ForLibraryArrayArgument_Php7(LibraryRoutineName(method), number);
                }

                return TypeErrorSite.ForLibraryArgument_Php7(LibraryRoutineName(method), number, compilation.Conversions.TypeFacts.PhpTypeName(targetp.Type));
            }

            return null;
        }

        /// <summary>
        /// The site of an element of the params array <paramref name="targetp"/> of a library routine (<see cref="ConvertsParamsElements"/>):
        /// at PHP 7, an array element of a routine PHP 7 checks in its body (<see cref="TypeErrorSite.IsArrayCheck_Php7"/>); otherwise <c>null</c>, as for the other library parameters.
        /// </summary>
        /// <param name="index">0-based index of the element.</param>
        internal TypeErrorSite? GetParamsElementTypeErrorSite(ParameterSymbol targetp, TypeSymbol element, int index)
        {
            var compilation = DeclaringCompilation;
            if (compilation.ArgumentErrorsWarn() && element == CoreTypes.PhpArray && targetp.ContainingSymbol is MethodSymbol method && IsArrayCheckRoutine_Php7(compilation, method))
            {
                return TypeErrorSite.ForLibraryArrayArgument_Php7(LibraryRoutineName(method), PhpParameterNumber(method, targetp) + index);
            }

            return null;
        }

        /// <summary>
        /// A library routine whose last parameter is <c>params PhpArray[]</c> (<c>array_merge</c>, <c>array_map</c>, <c>array_diff</c>, ...):
        /// PHP 7 checks all its array arguments in the body, with a warning (<see cref="TypeErrorSite.IsArrayCheck_Php7"/>).
        /// </summary>
        static bool IsArrayCheckRoutine_Php7(PhpCompilation compilation, MethodSymbol method)
        {
            var ps = method.Parameters;
            return ps.Length != 0 && ps[ps.Length - 1].IsParams && ps[ps.Length - 1].Type is ArrayTypeSymbol arr && arr.ElementType == compilation.CoreTypes.PhpArray;
        }

        /// <summary>An array parameter of an <see cref="IsArrayCheckRoutine_Php7"/> routine (<c>array_map</c>'s second, <c>array_diff</c>'s first).</summary>
        static bool IsArrayCheckParameter_Php7(PhpCompilation compilation, ParameterSymbol p) =>
            p.Type == compilation.CoreTypes.PhpArray && p.ContainingSymbol is MethodSymbol method && IsArrayCheckRoutine_Php7(compilation, method);

        /// <summary>The 1-based number of <paramref name="targetp"/> among the parameters PHP sees (implicit parameters come first).</summary>
        static int PhpParameterNumber(MethodSymbol method, ParameterSymbol targetp)
        {
            var number = 1;
            foreach (var p in method.Parameters)
            {
                if (p.Ordinal >= targetp.Ordinal) break;
                if (!p.IsImplicitlyDeclared || p.IsParams) number++;
            }

            return number;
        }

        /// <summary>A library routine as PHP names it in messages: <c>f</c>, <c>A::m</c>.</summary>
        static string LibraryRoutineName(MethodSymbol method)
        {
            var type = method.ContainingType;
            var name = method.MethodKind == MethodKind.Constructor ? "__construct" : method.RoutineName;
            return type.IsPhpType() ? type.PhpQualifiedName().ToString() + "::" + name : name;
        }

        /// <summary>
        /// What a failed conversion of a value returned from this routine does: <c>TypeError</c> worded by the runtime from the routine's metadata.
        /// </summary>
        internal ConversionError GetReturnError() => this.Routine != null ? ConversionError.ForDeclaration(this.Routine, TypeErrorMessages.ReturnValue) : null;

        /// <summary>
        /// The target of a value stored to <paramref name="field"/>: for a PHP property, its CLR type and its declared PHP types
        /// (<c>PhpValue</c> with <c>int</c>, <c>?int</c>, <c>int|string</c>), a property of a trait as declared in the trait; for other fields (a .NET class), its CLR type.
        /// Also describes the property (<c>[PhpDeclaredType]</c>).
        /// </summary>
        internal static TargetType<TypeSymbol> GetFieldTarget(PhpCompilation compilation, FieldSymbol field)
        {
            var declaration = field as SourceFieldSymbol ?? (field as SynthesizedTraitFieldSymbol)?.TraitSourceField;

            return declaration != null
                ? GetDeclaredTarget(compilation, field.Type, declaration.SyntaxTypeRef, ((IPhpPropertySymbol)field).DeclaringType as SourceTypeSymbol, defaultsToNull: false)
                : new TargetType<TypeSymbol>(field.Type, allowsNull: true);
        }

        /// <summary>
        /// Whether a value stored to <paramref name="place"/> is converted (<see cref="EmitConvertToStoreTarget"/>): a typed property, or a field or a property
        /// of a .NET class that is not a <c>PhpValue</c>. Such a place is not changed in place (<c>.=</c>), since the stored value has to be converted.
        /// </summary>
        internal static bool ConvertsStores(PhpCompilation compilation, IConvertingReference place)
        {
            var target = place.GetStoreTarget(compilation);
            return target.Members.Length != 0 || target.Clr != compilation.CoreTypes.PhpValue;
        }

        /// <summary>
        /// Converts the value on the stack stored to <paramref name="place"/> to its target (<see cref="IConvertingReference.GetStoreTarget"/>),
        /// in the mode of the file of the assignment, as an argument to a user routine; a union fails with the <c>TypeError</c> of the property.
        /// The value of an untyped property is stored as it is.
        /// </summary>
        /// <returns>The type of the value on the stack.</returns>
        internal TypeSymbol EmitConvertToStoreTarget(IConvertingReference place, TypeSymbol stack)
        {
            if (!ConvertsStores(DeclaringCompilation, place))
            {
                return stack;
            }

            if (stack.SpecialType == SpecialType.System_Int32)
            {
                // a CLR int (a small literal, a library's return value) is a PHP int
                _il.EmitOpCode(ILOpCode.Conv_i8);
                stack = CoreTypes.Long;
            }

            var target = place.GetStoreTarget(DeclaringCompilation);
            EmitConvert(stack, 0, target, GetFieldStoreConversionMode(), target.Members.Length != 0 ? ConversionError.ForProperty(place.StoreField) : null);
            return target.Clr;
        }

        /// <summary>
        /// A declared PHP type as a conversion target.
        /// </summary>
        static TargetType<TypeSymbol> GetDeclaredTarget(PhpCompilation compilation, TypeSymbol clr, Ast.TypeRef hint, SourceTypeSymbol self, bool defaultsToNull)
        {
            var ct = compilation.CoreTypes;

            if (hint == null)
            {
                return new TargetType<TypeSymbol>(clr, allowsNull: true);
            }

            var bound = compilation.TypeRefFactory.CreateFromTypeRef(hint, self: self, phpLang: true);
            var allowsNull = bound.IsNullable || defaultsToNull;

            if (clr != ct.PhpValue)
            {
                return new TargetType<TypeSymbol>(clr, allowsNull);
            }

            // PhpValue: the PHP types are narrower (?int, int|string)
            var trefs = bound is BoundMultipleTypeRef multiple ? multiple.TypeRefs : ImmutableArrayFrom(bound);
            var members = new List<TypeSymbol>(trefs.Length);
            foreach (var t in trefs)
            {
                if (t is BoundPrimitiveTypeRef p && p.TypeCode == PhpTypeCode.Null)
                {
                    continue; // null is AllowsNull
                }

                var symbol = (TypeSymbol)t.ResolveRuntimeType(compilation);
                if (symbol == null || symbol.IsErrorType())
                {
                    return new TargetType<TypeSymbol>(clr, allowsNull: true); // not resolved in compile time: not checked
                }

                // a string member is a CLR string for the check
                members.Add(symbol == ct.PhpString ? ct.String.Symbol : symbol);
            }

            return members.Count != 0
                ? new TargetType<TypeSymbol>(clr, allowsNull, members.ToArray())
                : new TargetType<TypeSymbol>(clr, allowsNull: true);
        }

        static System.Collections.Immutable.ImmutableArray<BoundTypeRef> ImmutableArrayFrom(BoundTypeRef t) => System.Collections.Immutable.ImmutableArray.Create(t);

        #endregion

        #region Resolution

        internal ConversionPlan<TypeSymbol, MethodSymbol> ResolveConversion(TypeSymbol from, TargetType<TypeSymbol> to, ConversionMode mode)
        {
            return ConversionResolver<TypeSymbol, MethodSymbol>.Resolve(from, to, mode, DeclaringCompilation.Options.LanguageVersion, DeclaringCompilation.Conversions.TypeFacts);
        }

        /// <summary>
        /// Whether the resolver decides this conversion. Other conversions (CLR interop types, <c>PhpNumber</c> for operators,
        /// the compiler's own implicit conversions to arrays and objects) keep the code in <c>EmitConvert</c>.
        /// </summary>
        bool UsesResolver(TypeSymbol from, TargetType<TypeSymbol> to, ConversionMode mode, bool explicitCast)
        {
            var facts = DeclaringCompilation.Conversions.TypeFacts;
            var fk = facts.Classify(from);
            var tk = facts.Classify(to.Clr);

            if (fk == PhpKind.Other || tk == PhpKind.Other || fk == PhpKind.Void || tk == PhpKind.Void || tk == PhpKind.PhpAlias ||
                fk == PhpKind.Int32) // CLR int values (library return values) keep the code in EmitConvert
            {
                return false;
            }

            if (tk == PhpKind.PhpNumber)
            {
                // int|float parameters and return values; PhpNumber in operators stays as it is
                return mode != ConversionMode.Cast && fk != PhpKind.PhpNumber;
            }

            if (mode == ConversionMode.Cast)
            {
                // casts and operators: scalar targets; (array) and (object) casts
                if (fk == PhpKind.PhpNumber) return false; // operators
                return tk switch
                {
                    PhpKind.Boolean or PhpKind.Long or PhpKind.Double or PhpKind.String or PhpKind.PhpString or PhpKind.PhpValue => true,
                    PhpKind.PhpArray or PhpKind.Object => explicitCast,
                    _ => false,
                };
            }

            return true;
        }

        /// <summary>
        /// Emits the conversion of the value on the stack by the resolver's plan, if the resolver decides this conversion.
        /// </summary>
        /// <param name="from">Type of the value on the stack.</param>
        /// <param name="to">The target.</param>
        /// <param name="mode">The conversion mode.</param>
        /// <param name="explicitCast">A PHP cast (<c>(array)$x</c>).</param>
        /// <param name="error">What a failed conversion does (an argument or the return value of a routine), or <c>null</c> for the plain <c>TypeError</c>.</param>
        bool TryEmitConversionPlan(TypeSymbol from, TargetType<TypeSymbol> to, ConversionMode mode, bool explicitCast, ConversionError error = null)
        {
            if (!UsesResolver(from, to, mode, explicitCast))
            {
                return false;
            }

            var plan = ResolveConversion(from, to, mode);
            if (!plan.Exists)
            {
                return false;
            }

            error = mode != ConversionMode.Cast ? error : null; // a cast fails with its plain TypeError
            if (error != null)
            {
                var facts = DeclaringCompilation.Conversions.TypeFacts;
                var language = DeclaringCompilation.Options.LanguageVersion;
                plan = error.Field != null ? ConversionResolver<TypeSymbol, MethodSymbol>.WithPropertyTypeError(plan, facts)
                    : error.Routine != null ? ConversionResolver<TypeSymbol, MethodSymbol>.WithDeclaredTypeError(plan, language, facts)
                    : ConversionResolver<TypeSymbol, MethodSymbol>.WithTypeError(plan, language, facts);
            }

            EmitConversionPlan(plan, error);
            return true;
        }

        /// <summary>
        /// PHP 7: emits the conversion of the value on the stack to an argument of a library routine that raises the warning instead of the call
        /// (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>, <see cref="ConversionResolver{TType, TMethod}.ResolveArgumentWarning_Php7"/>):
        /// a failed conversion jumps to <paramref name="warningLabel"/>, with the stack as before the value.
        /// </summary>
        /// <returns>The temporary holding the converted value; the caller returns it.</returns>
        internal LocalDefinition EmitConvertArgumentOrWarn_Php7(TypeSymbol from, TargetType<TypeSymbol> to, ConversionMode mode, TypeErrorSite site, object warningLabel)
        {
            if (from.IsNullableType())
            {
                from = EmitNullableCastToNull(from, false); // HasValue ? Value : NULL, the plan converts a PhpValue
            }

            var plan = ConversionResolver<TypeSymbol, MethodSymbol>.ResolveArgumentWarning_Php7(from, to, mode, site.IsArrayCheck_Php7, DeclaringCompilation.Options.LanguageVersion, DeclaringCompilation.Conversions.TypeFacts);
            if (!plan.Exists)
            {
                throw this.NotImplementedException($"Conversion from '{from}' to '{to.Clr}'");
            }

            return EmitConversionPlanToTemporary(plan, new ConversionError(site, warningLabel));
        }

        /// <summary>
        /// Emits the plan and gives a temporary holding its result. A plan ending with a <see cref="PlanKind.ArgumentWarning"/>
        /// gives the out variable of its <c>Try*OrWarn</c> call, so the result is not stored again.
        /// </summary>
        LocalDefinition EmitConversionPlanToTemporary(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            switch (plan.Kind)
            {
                case PlanKind.ArgumentWarning:
                    return EmitArgumentWarningCall(plan, error);

                case PlanKind.Sequence:
                    for (int i = 0; i < plan.Steps.Length - 1; i++)
                    {
                        EmitConversionPlan(plan.Steps[i], error);
                    }
                    return EmitConversionPlanToTemporary(plan.Steps[plan.Steps.Length - 1], error);

                default:
                    var result = GetTemporaryLocal(EmitConversionPlan(plan, error));
                    _il.EmitLocalStore(result);
                    return result;
            }
        }

        /// <summary>
        /// What a failed conversion of a plan does: for a parameter or the return value of a user routine, <c>TypeError</c> the runtime words
        /// from <see cref="Routine"/> and <see cref="Position"/>; for a value stored to a typed property, a union's <c>TypeError</c> the runtime words from <see cref="Field"/>; for an argument of a library routine at PHP 7 (<see cref="TypeErrorSite.IsLibraryArgument_Php7"/>),
        /// PHP 7's <c>TypeError</c>, and a <see cref="PlanKind.ArgumentWarning"/> jumps to <see cref="WarningLabel"/> instead.
        /// </summary>
        internal sealed class ConversionError
        {
            /// <summary>The user routine, or <c>null</c>.</summary>
            public MethodSymbol Routine { get; }

            /// <summary>The typed property, or <c>null</c>.</summary>
            public FieldSymbol Field { get; }

            /// <summary>The CLR position of the parameter of <see cref="Routine"/>, or <see cref="TypeErrorMessages.ReturnValue"/>.</summary>
            public int Position { get; }

            /// <summary>At PHP 7, an argument of a library routine; otherwise <c>null</c>.</summary>
            public TypeErrorSite? Site { get; }

            /// <summary>The routine is not called, the call gives <c>NULL</c>.</summary>
            public object WarningLabel { get; }

            ConversionError(MethodSymbol routine, int position)
            {
                Routine = routine;
                Position = position;
            }

            ConversionError(FieldSymbol field)
            {
                Field = field;
            }

            public ConversionError(TypeErrorSite site, object warningLabel)
            {
                Site = site;
                WarningLabel = warningLabel;
            }

            public static ConversionError ForDeclaration(MethodSymbol routine, int position) => new ConversionError(routine, position);

            public static ConversionError ForProperty(FieldSymbol field) => new ConversionError(field);

            public static ConversionError For(TypeErrorSite? site) => site.HasValue ? new ConversionError(site.Value, warningLabel: null) : null;
        }

        /// <summary>
        /// Emits a PHP cast (<c>(int)$x</c>) of the value on the stack, if the resolver decides it.
        /// </summary>
        internal bool TryEmitCast(TypeSymbol from, TypeSymbol to) => TryEmitConversionPlan(from, to, ConversionMode.Cast, explicitCast: true);

        #endregion

        #region Emit

        /// <summary>
        /// Emits a conversion plan; the value of type <c>plan.From</c> is on the stack.
        /// </summary>
        /// <param name="plan">The plan.</param>
        /// <param name="error">What a failed <see cref="PlanKind.UnionDispatch"/>, <see cref="PlanKind.ThrowingCall"/> or <see cref="PlanKind.ArgumentWarning"/> does;
        /// <c>null</c> for plans that cannot fail with <c>TypeError</c>.</param>
        internal TypeSymbol EmitConversionPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error = null)
        {
            switch (plan.Kind)
            {
                case PlanKind.Identity:
                case PlanKind.ReferenceCast:
                    return plan.To;

                case PlanKind.NumericIL:
                    ConversionsExtensions.EmitNumericConversion(this, plan.From, plan.To);
                    return plan.To;

                case PlanKind.Call:
                    if (plan.TakesContext) EmitLoadContext();
                    return EmitCall(ILOpCode.Call, plan.Method).Expect(plan.To);

                case PlanKind.Sequence:
                    foreach (var step in plan.Steps)
                    {
                        EmitConversionPlan(step, error);
                    }
                    return plan.To;

                case PlanKind.NullCheck:
                    return EmitNullCheckPlan(plan, error);

                case PlanKind.TypeCheck:
                    return EmitTypeCheckPlan(plan, error);

                case PlanKind.UnionDispatch:
                    return EmitUnionPlan(plan, error);

                case PlanKind.ArgumentWarning:
                    return EmitArgumentWarningPlan(plan, error);

                case PlanKind.ThrowingCall:
                    return EmitThrowingCall(plan, error);

                default:
                    throw this.NotImplementedException($"Conversion from '{plan.From}' to '{plan.To}'");
            }
        }

        MethodSymbol PhpValue_IsNull => (MethodSymbol)((PropertySymbol)CoreTypes.PhpValue.Symbol.GetMembers("IsNull").Single()).GetMethod;

        /// <summary>
        /// Template: tmp = STACK; tmp is null ? (tmp | default) : plan(tmp)
        /// </summary>
        TypeSymbol EmitNullCheckPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            var from = plan.From;
            var tmp = GetTemporaryLocal(from);
            _il.EmitLocalStore(tmp);

            var nullLbl = new object();
            var endLbl = new object();

            if (from == CoreTypes.PhpValue)
            {
                _il.EmitLocalAddress(tmp);
                EmitCall(ILOpCode.Call, PhpValue_IsNull);
                _il.EmitBranch(ILOpCode.Brtrue, nullLbl);
            }
            else if (from == CoreTypes.PhpAlias)
            {
                _il.EmitLocalLoad(tmp);
                Emit_PhpAlias_GetValue();
                EmitPhpValueAddr();
                EmitCall(ILOpCode.Call, PhpValue_IsNull);
                _il.EmitBranch(ILOpCode.Brtrue, nullLbl);
            }
            else
            {
                Debug.Assert(from.IsReferenceType);
                _il.EmitLocalLoad(tmp);
                _il.EmitBranch(ILOpCode.Brfalse, nullLbl);
            }

            // not null:
            _il.EmitLocalLoad(tmp);
            EmitConversionPlan(plan.Steps[0], error);
            _il.EmitBranch(ILOpCode.Br, endLbl);
            _il.AdjustStack(-1);

            // null:
            _il.MarkLabel(nullLbl);
            if (plan.To == from)
            {
                _il.EmitLocalLoad(tmp); // PhpValue -> PhpValue: the null itself
            }
            else
            {
                EmitLoadDefault(plan.To);
            }

            _il.MarkLabel(endLbl);
            ReturnTemporaryLocal(tmp);

            return plan.To;
        }

        MethodSymbol PhpValue_TypeCode => (MethodSymbol)((PropertySymbol)CoreTypes.PhpValue.Symbol.GetMembers("TypeCode").Single()).GetMethod;

        /// <summary>
        /// Template: tmp = STACK; (tmp.TypeCode == A || tmp.TypeCode == B ...) ? tmp : plan(tmp)
        /// The <c>PhpTypeCode</c> values are read from the runtime's metadata.
        /// </summary>
        TypeSymbol EmitTypeCheckPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            Debug.Assert(plan.From == CoreTypes.PhpValue && plan.To == CoreTypes.PhpValue);

            var gettypecode = PhpValue_TypeCode;
            var typecodes = gettypecode.ReturnType;

            var tmp = GetTemporaryLocal(plan.From);
            _il.EmitLocalStore(tmp);

            var passLbl = new object();
            var endLbl = new object();

            foreach (var kind in plan.PassKinds)
            {
                foreach (var name in ConversionResolver<TypeSymbol, MethodSymbol>.TypeCodeNames(kind))
                {
                    var field = (FieldSymbol)typecodes.GetMembers(name).Single();

                    // if (tmp.TypeCode == <code>) goto pass;
                    _il.EmitLocalAddress(tmp);
                    EmitCall(ILOpCode.Call, gettypecode);
                    _il.EmitIntConstant(System.Convert.ToInt32(field.ConstantValue));
                    _il.EmitBranch(ILOpCode.Beq, passLbl);
                }
            }

            // other types:
            _il.EmitLocalLoad(tmp);
            EmitConversionPlan(plan.Steps[0], error);
            _il.EmitBranch(ILOpCode.Br, endLbl);
            _il.AdjustStack(-1);

            // the value as it is:
            _il.MarkLabel(passLbl);
            _il.EmitLocalLoad(tmp);

            _il.MarkLabel(endLbl);
            ReturnTemporaryLocal(tmp);

            return plan.To;
        }

        /// <summary>
        /// Template:
        /// v = STACK;
        /// if (TryStrictToA(v, out a)) result = a; else if ... else if (TryCoerceToX(v, out x)) result = x; else throw DeclaredTypeError((PhpValue)v, routine, type, parameter);
        /// A single <c>Try*</c> step (<see cref="ConversionResolver{TType, TMethod}.WithTypeError"/>) may convert from and to any type.
        /// </summary>
        TypeSymbol EmitUnionPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            if (plan.Steps.Length == 1)
            {
                return EmitTryPlan(plan, error);
            }

            var v = GetTemporaryLocal(plan.From);
            var result = GetTemporaryLocal(plan.To);
            _il.EmitLocalStore(v);

            var endLbl = new object();

            foreach (var step in plan.Steps)
            {
                var nextLbl = new object();
                var member = GetTemporaryLocal(step.To);

                // if (Try(v, [ctx,] out member))
                _il.EmitLocalLoad(v);
                if (step.TakesContext) EmitLoadContext();
                _il.EmitLocalAddress(member);
                EmitCall(ILOpCode.Call, step.Method);
                _il.EmitBranch(ILOpCode.Brfalse, nextLbl);

                // result = (T)member
                _il.EmitLocalLoad(member);
                EmitConversionPlan(step.Steps[0]);
                _il.EmitLocalStore(result);
                _il.EmitBranch(ILOpCode.Br, endLbl);

                _il.MarkLabel(nextLbl);
                ReturnTemporaryLocal(member);
            }

            // throw DeclaredTypeError((PhpValue)v, routine, type, parameter)
            EmitThrowTypeError(plan, v, error);

            _il.MarkLabel(endLbl);
            _il.EmitLocalLoad(result);

            ReturnTemporaryLocal(v);
            ReturnTemporaryLocal(result);

            return plan.To;
        }

        /// <summary>
        /// Template (one step):
        /// v = STACK;
        /// if (!TryX(v, [ctx,] out x)) throw DeclaredTypeError((PhpValue)v, routine, type, parameter);
        /// back(x)
        /// </summary>
        TypeSymbol EmitTryPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            var step = plan.Steps[0];
            var v = GetTemporaryLocal(plan.From);
            var member = GetTemporaryLocal(step.To);
            var okLbl = new object();

            _il.EmitLocalStore(v);

            // if (Try(v, [ctx,] out member)) goto ok;
            _il.EmitLocalLoad(v);
            if (step.TakesContext) EmitLoadContext();
            _il.EmitLocalAddress(member);
            EmitCall(ILOpCode.Call, step.Method);
            _il.EmitBranch(ILOpCode.Brtrue, okLbl);

            EmitThrowTypeError(plan, v, error);

            // ok: back(member)
            _il.MarkLabel(okLbl);
            _il.EmitLocalLoad(member);
            EmitConversionPlan(step.Steps[0]);

            ReturnTemporaryLocal(v);
            ReturnTemporaryLocal(member);

            return plan.To;
        }

        /// <summary>
        /// Template: if (!TryXOrWarn(STACK, ctx, argument, "routine", out x)) goto warning; x
        /// </summary>
        TypeSymbol EmitArgumentWarningPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            var result = EmitArgumentWarningCall(plan, error);
            _il.EmitLocalLoad(result);
            ReturnTemporaryLocal(result);

            return plan.To;
        }

        /// <summary>
        /// Template: if (!TryXOrWarn(STACK, ctx, argument, "routine", out x)) goto warning;
        /// </summary>
        /// <returns>The temporary <c>x</c>; the caller returns it.</returns>
        LocalDefinition EmitArgumentWarningCall(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            Debug.Assert(error?.WarningLabel != null);

            var result = GetTemporaryLocal(plan.To);

            EmitLoadContext();
            _il.EmitIntConstant(error.Site.Value.Argument);
            _il.EmitStringConstant(error.Site.Value.Routine);
            _il.EmitLocalAddress(result);
            EmitCall(ILOpCode.Call, plan.Method);
            _il.EmitBranch(ILOpCode.Brfalse, error.WarningLabel);

            return result;
        }

        /// <summary>
        /// Template: XOrThrow(STACK, ctx, routine, type, parameter)
        /// </summary>
        TypeSymbol EmitThrowingCall(ConversionPlan<TypeSymbol, MethodSymbol> plan, ConversionError error)
        {
            EmitLoadContext();
            EmitDeclaration(error);
            return EmitCall(ILOpCode.Call, plan.Method).Expect(plan.To);
        }

        /// <summary>
        /// Template: ldtoken routine; ldtoken type; ldc.i4 parameter (<see cref="ConversionError.Routine"/>, its declaring type, <see cref="ConversionError.Position"/>).
        /// The type of a trait method is generic (<c>T`1&lt;!TSelf&gt;</c>), so the runtime gets the class using the trait.
        /// </summary>
        void EmitDeclaration(ConversionError error)
        {
            EmitLoadToken(error.Routine, null);
            EmitLoadToken(error.Routine.ContainingType, null);
            _il.EmitIntConstant(error.Position);
        }

        /// <summary>
        /// throw DeclaredTypeError((PhpValue)v, routine, type, parameter);
        /// a typed property: throw DeclaredTypeError((PhpValue)v, field, type);
        /// PHP 7, an argument of a library routine: throw Conversions.ArgumentTypeError_Php7((PhpValue)v, argument, "routine", typeof(T));
        /// </summary>
        void EmitThrowTypeError(ConversionPlan<TypeSymbol, MethodSymbol> plan, Microsoft.CodeAnalysis.CodeGen.LocalDefinition v, ConversionError error)
        {
            if (error == null) throw this.NotImplementedException($"TypeError of '{plan.TypeName}' with no routine");

            _il.EmitLocalLoad(v);
            if (plan.From != CoreTypes.PhpValue)
            {
                EmitConvertToPhpValue(plan.From, 0);
            }

            if (error.Field != null)
            {
                _il.EmitOpCode(ILOpCode.Ldtoken);
                EmitSymbolToken(error.Field, null);
                EmitLoadToken(error.Field.ContainingType, null);
                EmitCall(ILOpCode.Call, plan.Method);
            }
            else if (error.Routine != null)
            {
                EmitDeclaration(error);
                EmitCall(ILOpCode.Call, plan.Method);
            }
            else
            {
                _il.EmitIntConstant(error.Site.Value.Argument);
                _il.EmitStringConstant(error.Site.Value.Routine);
                _il.EmitOpCode(ILOpCode.Ldtoken);
                EmitSymbolToken(plan.To, null);
                EmitCall(ILOpCode.Call, (MethodSymbol)CoreTypes.Conversions.Symbol.GetMembers("ArgumentTypeError_Php7").Single());
            }

            _il.EmitThrow(false);
        }

        #endregion
    }
}
