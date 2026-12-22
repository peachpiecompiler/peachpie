#nullable enable

using System;
using System.Collections.Generic;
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
        /// <param name="typeErrorMessage">Message of the <c>TypeError</c> a <see cref="PlanKind.UnionDispatch"/> throws, or <c>null</c> for the plain one.</param>
        public static Expression Build(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, string? typeErrorMessage = null)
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
                        value = Build(value, step, ctx, typeErrorMessage);
                    }
                    return value;

                case PlanKind.NullCheck:
                    return NullCheck(value, plan, ctx, typeErrorMessage);

                case PlanKind.TypeCheck:
                    return TypeCheck(value, plan, ctx, typeErrorMessage);

                case PlanKind.UnionDispatch:
                    return Union(value, plan, ctx, typeErrorMessage);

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

        static Expression NullCheck(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, string? typeErrorMessage)
        {
            var tmp = Expression.Variable(value.Type, "value");
            var inner = Build(tmp, plan.Steps[0], ctx, typeErrorMessage);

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
        static Expression TypeCheck(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, string? typeErrorMessage)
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
                Expression.Condition(pass!, tmp, Build(tmp, plan.Steps[0], ctx, typeErrorMessage), typeof(PhpValue)));
        }

        /// <summary>
        /// if (TryX(v, [ctx,] out tmp)) return back(tmp); ... throw DeclaredTypeError((PhpValue)v, message);
        /// A single <c>Try*</c> step (<see cref="ConversionResolver{TType, TMethod}.WithTypeError"/>) may convert from and to any type.
        /// </summary>
        static Expression Union(Expression value, ConversionPlan<Type, MethodInfo> plan, Expression ctx, string? typeErrorMessage)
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

            var message = typeErrorMessage ?? TypeErrorMessages.Plain(plan.TypeName!);
            body.Add(Expression.Throw(Expression.Call(plan.Method!, ConvertExpression.BindToValue(v), Expression.Constant(message))));
            body.Add(Expression.Label(end, Expression.Default(plan.To)));

            return Expression.Block(plan.To, vars, body);
        }
    }
}
