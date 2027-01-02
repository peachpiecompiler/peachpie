#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Pchp.CodeAnalysis.Semantics;

namespace Pchp.Core.Dynamic
{
    /// <summary>
    /// Builds an <see cref="Expression"/> from a <see cref="ConversionPlan{TType, TMethod}"/> of the shared resolver.
    /// The runtime counterpart of the compiler's IL emitter for plans.
    /// </summary>
    internal static class ConversionPlanExpression
    {
        /// <summary>
        /// Resolves the conversion and builds the expression, or returns <c>null</c> if the resolver has no plan.
        /// </summary>
        public static Expression? TryBuild(Expression value, TargetType<Type> target, ConversionMode mode, Version? language, Expression ctx)
        {
            var plan = ConversionResolver<Type, MethodInfo>.Resolve(value.Type, target, mode, language, RuntimeTypeFacts.Instance);
            return plan.Exists ? Build(value, plan, ctx, null) : null;
        }

        /// <param name="value">The value.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="ctx">The context, for plans that take it.</param>
        /// <param name="error">What a failed <see cref="PlanKind.UnionDispatch"/> or <see cref="PlanKind.ArgumentWarning"/> does, or <c>null</c> for the plain <c>TypeError</c>.</param>
        public static Expression Build(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, ConversionError? error = null)
        {
            switch (plan.Kind)
            {
                case PlanKind.Identity:
                    return value;

                case PlanKind.NumericIL:
                case PlanKind.ReferenceCast:
                    return value.Type == plan.To ? value : Expression.Convert(value, plan.To);

                case PlanKind.Call:
                    return Call(plan, value, ctx, null);

                case PlanKind.Sequence:
                    foreach (var step in plan.Steps)
                    {
                        value = Build(value, step, ctx, error);
                    }
                    return value;

                case PlanKind.NullCheck:
                    return NullCheck(value, plan, ctx, error);

                case PlanKind.TypeCheck:
                    return TypeCheck(value, plan, ctx, error);

                case PlanKind.UnionDispatch:
                    return Union(value, plan, ctx, error);

                case PlanKind.ArgumentWarning:
                    return ArgumentWarning(value, plan, ctx, error!);

                case PlanKind.ThrowingCall:
                    return Expression.Call(plan.Method!, new[] { ConvertExpression.BindToValue(value), ctx }.Concat(Declaration(error!.Parameter!)));

                default:
                    throw new ArgumentException($"Conversion from '{plan.From}' to '{plan.To}' does not exist.");
            }
        }

        static Expression Call(ConversionPlan<Type, MethodInfo> plan, Expression value, Expression ctx, ParameterExpression? result)
        {
            var method = plan.Method!;
            var ps = method.GetParameters();
            var args = new List<Expression>(3);

            var arg0 = ps[0].ParameterType;
            args.Add(value.Type == arg0 ? value : Expression.Convert(value, arg0));
            if (plan.TakesContext) args.Add(ctx);
            if (result != null) args.Add(result);

            return Expression.Call(method, args);
        }

        static Expression NullCheck(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, ConversionError? error)
        {
            var tmp = Expression.Variable(value.Type, "value");
            var inner = Build(tmp, plan.Steps[0], ctx, error);

            Expression isnull = value.Type == typeof(PhpValue)
                ? Expression.Property(tmp, nameof(PhpValue.IsNull))
                : value.Type == typeof(PhpAlias)
                    ? Expression.Property(Expression.Property(tmp, nameof(PhpAlias.Value)), nameof(PhpValue.IsNull))
                    : Expression.ReferenceEqual(tmp, Expression.Constant(null, value.Type));

            // PhpValue -> PhpValue keeps the null value itself
            Expression ifnull = plan.To == value.Type ? tmp : Expression.Default(plan.To);

            return Expression.Block(plan.To, new[] { tmp },
                Expression.Assign(tmp, value),
                Expression.Condition(isnull, ifnull, inner, plan.To));
        }

        /// <summary>(value.TypeCode == A || value.TypeCode == B ...) ? value : plan(value)</summary>
        static Expression TypeCheck(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, ConversionError? error)
        {
            var tmp = Expression.Variable(typeof(PhpValue), "value");
            var typecode = Expression.Property(tmp, nameof(PhpValue.TypeCode));

            Expression? pass = null;
            foreach (var kind in plan.PassKinds)
            {
                foreach (var name in ConversionResolver<Type, MethodInfo>.TypeCodeNames(kind))
                {
                    var test = Expression.Equal(typecode, Expression.Constant(Enum.Parse<PhpTypeCode>(name)));
                    pass = pass == null ? test : Expression.OrElse(pass, test);
                }
            }

            return Expression.Block(typeof(PhpValue), new[] { tmp },
                Expression.Assign(tmp, value),
                Expression.Condition(pass!, tmp, Build(tmp, plan.Steps[0], ctx, error), typeof(PhpValue)));
        }

        /// <summary>
        /// if (TryX(v, [ctx,] out tmp)) return back(tmp); ... throw DeclaredTypeError((PhpValue)v, message);
        /// A single <c>Try*</c> step (<see cref="ConversionResolver{TType, TMethod}.WithTypeError"/>) may convert from and to any type.
        /// </summary>
        static Expression Union(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, ConversionError? error)
        {
            var v = Expression.Variable(plan.From, "value");
            var end = Expression.Label(plan.To, "end");
            var vars = new List<ParameterExpression> { v };
            var body = new List<Expression> { Expression.Assign(v, value.Type == plan.From ? value : Expression.Convert(value, plan.From)) };

            foreach (var step in plan.Steps)
            {
                var tmp = Expression.Variable(step.To, "member");
                vars.Add(tmp);

                // if (TryX(v, [ctx,] out tmp)) return back(tmp);
                body.Add(Expression.IfThen(
                    Call(step, v, ctx, tmp),
                    Expression.Return(end, Build(tmp, step.Steps[0], ctx))));
            }

            body.Add(Expression.Throw(TypeError(plan, ConvertExpression.BindToValue(v), error)));
            body.Add(Expression.Label(end, Expression.Default(plan.To)));

            return Expression.Block(plan.To, vars, body);
        }

        /// <summary>
        /// DeclaredTypeError((PhpValue)v, message);
        /// A typed property: Conversions.PropertyTypeError((PhpValue)v, property).
        /// PHP 7, an argument of a library routine: Conversions.ArgumentTypeError_Php7((PhpValue)v, argument, "routine", typeof(T)).
        /// </summary>
        static Expression TypeError(ConversionPlan<Type, MethodInfo> plan, Expression value, ConversionError? error) =>
            error?.Parameter != null ? Expression.Call(plan.Method!, new[] { value }.Concat(Declaration(error.Parameter)))
            : error?.Property != null ? Expression.Call(s_propertyTypeError, value, Expression.Constant(error.Property, typeof(MemberInfo)))
            : error?.Site is TypeErrorSite site
                ? Expression.Call(s_argumentTypeError, value, error.Argument!, Expression.Constant(site.Routine), Expression.Constant(plan.To.TypeHandle))
                : Expression.Call(plan.Method!, value, Expression.Constant(TypeErrorMessages.Plain(plan.TypeName!)));

        /// <summary>The routine, its declaring type and the position of <paramref name="p"/>, from which the runtime words the <c>TypeError</c> (<see cref="PlanKind.ThrowingCall"/>).</summary>
        static Expression[] Declaration(ParameterInfo p) => new Expression[]
        {
            Expression.Constant(((MethodBase)p.Member).MethodHandle), Expression.Constant(p.Member.DeclaringType!.TypeHandle), Expression.Constant(p.Position),
        };

        static readonly MethodInfo s_argumentTypeError = typeof(Conversions).GetMethod(nameof(Conversions.ArgumentTypeError_Php7))!;

        static readonly MethodInfo s_propertyTypeError = typeof(Conversions).GetMethod(nameof(Conversions.PropertyTypeError), BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>Template: TryXOrWarn((PhpValue)value, ctx, argument, "routine", out result) ? result : goto warning</summary>
        static Expression ArgumentWarning(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, ConversionError error)
        {
            var result = Expression.Variable(plan.To, "result");
            var call = Expression.Call(plan.Method!, ConvertExpression.BindToValue(value), ctx, error.Argument!, Expression.Constant(error.Site!.Value.Routine), result);

            return Expression.Block(plan.To, new[] { result },
                Expression.Condition(call, result, Expression.Goto(error.WarningLabel!, plan.To)));
        }

        /// <summary>
        /// What a failed conversion of an argument does (the compiler's <c>CodeGenerator.ConversionError</c>): throws <c>TypeError</c> worded from the declaration of <see cref="Parameter"/>;
        /// for an argument of a library routine at PHP 7 (<see cref="TypeErrorSite.IsLibraryArgument_Php7"/>) the runtime words it from the routine and the argument number,
        /// and a <see cref="PlanKind.ArgumentWarning"/> jumps to <see cref="WarningLabel"/> instead.
        /// </summary>
        internal sealed class ConversionError
        {
            /// <summary>The parameter of a user routine, or <c>null</c>.</summary>
            public ParameterInfo? Parameter { get; private set; }

            /// <summary>The field or the property of a typed property a value is stored to, or <c>null</c>.</summary>
            public MemberInfo? Property { get; private set; }

            /// <summary>At PHP 7, an argument of a library routine; otherwise <c>null</c>.</summary>
            public TypeErrorSite? Site { get; private set; }

            /// <summary>The number of the argument of <see cref="Site"/>.</summary>
            public Expression? Argument { get; private set; }

            /// <summary>The routine is not called, the call gives <c>NULL</c>; or <c>null</c> (<c>TypeError</c>).</summary>
            public LabelTarget? WarningLabel { get; private set; }

            /// <summary>The error of an argument passed to the parameter <paramref name="p"/> of a user routine.</summary>
            public static ConversionError ForDeclaration(ParameterInfo p) => new ConversionError { Parameter = p };

            /// <summary>The error of a value stored to the typed property <paramref name="property"/>, worded from its <see cref="PhpDeclaredTypeAttribute"/>.</summary>
            public static ConversionError ForProperty(MemberInfo property) => new ConversionError { Property = property };

            /// <summary>The error of an argument of a library routine at <paramref name="site"/>, or <c>null</c> if there is no site.</summary>
            /// <param name="argument">The argument number if it is known only at run time, otherwise <c>null</c>.</param>
            /// <param name="warning">PHP 7: the label of a conversion that raises the warning instead of the call, or <c>null</c>.</param>
            public static ConversionError? For(TypeErrorSite? site, Expression? argument, LabelTarget? warning) =>
                site != null ? new ConversionError { Site = site, Argument = argument ?? Expression.Constant(site.Value.Argument), WarningLabel = warning } : null;
        }
    }
}
