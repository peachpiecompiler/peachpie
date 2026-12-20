using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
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
        internal TargetType<TypeSymbol>? GetReturnTarget()
        {
            var routine = this.Routine;
            if (routine == null || routine.SyntaxReturnType == null)
            {
                return null;
            }

            return GetDeclaredTarget(DeclaringCompilation, routine.ReturnType, routine.SyntaxReturnType, routine.ContainingType as SourceTypeSymbol, defaultsToNull: false);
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
        bool TryEmitConversionPlan(TypeSymbol from, TargetType<TypeSymbol> to, ConversionMode mode, bool explicitCast)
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

            EmitConversionPlan(plan);
            return true;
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
        internal TypeSymbol EmitConversionPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan)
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
                        EmitConversionPlan(step);
                    }
                    return plan.To;

                case PlanKind.NullCheck:
                    return EmitNullCheckPlan(plan);

                case PlanKind.TypeCheck:
                    return EmitTypeCheckPlan(plan);

                case PlanKind.UnionDispatch:
                    return EmitUnionPlan(plan);

                default:
                    throw this.NotImplementedException($"Conversion from '{plan.From}' to '{plan.To}'");
            }
        }

        MethodSymbol PhpValue_IsNull => (MethodSymbol)((PropertySymbol)CoreTypes.PhpValue.Symbol.GetMembers("IsNull").Single()).GetMethod;

        /// <summary>
        /// Template: tmp = STACK; tmp is null ? (tmp | default) : plan(tmp)
        /// </summary>
        TypeSymbol EmitNullCheckPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan)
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
            EmitConversionPlan(plan.Steps[0]);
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
        TypeSymbol EmitTypeCheckPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan)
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
            EmitConversionPlan(plan.Steps[0]);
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
        /// if (TryStrictToA(v, out a)) result = a; else if ... else if (TryCoerceToX(v, out x)) result = x; else throw UnionTypeError(v, "A|B");
        /// </summary>
        TypeSymbol EmitUnionPlan(ConversionPlan<TypeSymbol, MethodSymbol> plan)
        {
            Debug.Assert(plan.From == CoreTypes.PhpValue);

            var v = GetTemporaryLocal(CoreTypes.PhpValue);
            var result = GetTemporaryLocal(CoreTypes.PhpValue);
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

                // result = (PhpValue)member
                _il.EmitLocalLoad(member);
                EmitConversionPlan(step.Steps[0]);
                _il.EmitLocalStore(result);
                _il.EmitBranch(ILOpCode.Br, endLbl);

                _il.MarkLabel(nextLbl);
                ReturnTemporaryLocal(member);
            }

            // throw UnionTypeError(v, "int|string")
            _il.EmitLocalLoad(v);
            _il.EmitStringConstant(plan.TypeName);
            EmitCall(ILOpCode.Call, plan.Method);
            _il.EmitThrow(false);

            _il.MarkLabel(endLbl);
            _il.EmitLocalLoad(result);

            ReturnTemporaryLocal(v);
            ReturnTemporaryLocal(result);

            return CoreTypes.PhpValue;
        }

        #endregion
    }
}
