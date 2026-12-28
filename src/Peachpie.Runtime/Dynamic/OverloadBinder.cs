using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Linq.Expressions;
using System.Reflection;
using System.Diagnostics;
using Pchp.Core.Reflection;
using Pchp.CodeAnalysis.Semantics;

namespace Pchp.Core.Dynamic
{
    /// <summary>
    /// Helper class for method overload resolution and binding to an <see cref="Expression"/>.
    /// </summary>
    [DebuggerNonUserCode]
    internal static class OverloadBinder
    {
        #region Helpers

        /// <summary>
        /// Gets count of implicit parameters.
        /// Such parameters are passed by runtime automatically and not read from given arguments.
        /// </summary>
        static int ImplicitParametersCount(ParameterInfo[] ps)
        {
            return ps.TakeWhile(BinderHelpers.IsImplicitParameter).Count();
        }

        static int MandatoryParametersCount(ParameterInfo[] ps, int from)
        {
            // gets count of parameters that are mandatory (last parameter that does not have a default value(is not optional))

            int lastmandatory = -1;

            for (int i = from; i < ps.Length; i++)
            {
                if (BinderHelpers.IsMandatoryParameter(ps[i]))
                {
                    lastmandatory = i;
                }
            }

            return lastmandatory - from + 1;
        }

        static Expression BinaryOr<T>(IList<Expression> ops, Func<T, T, T> combine, MethodInfo or_method)
        {
            var const_ops = new List<Expression>();
            var expr_ops = new List<Expression>();

            Debug.Assert(ops.All(c => c.Type == typeof(T)));

            foreach (var op in ops)
            {
                ((op.NodeType == ExpressionType.Constant) ? const_ops : expr_ops).Add(op);
            }

            Expression expr1 = null;
            Expression expr2 = null;

            // combine constants
            if (const_ops.Count != 0)
            {
                T const_value = default(T);
                for (int i = 0; i < const_ops.Count; i++)
                {
                    const_value = combine(const_value, (T)((ConstantExpression)const_ops[i]).Value);
                }

                expr1 = !object.Equals(const_value, default(T)) ? Expression.Constant(const_value) : null;
            }

            // combine expressions
            if (expr_ops.Count != 0)
            {
                expr2 = expr_ops[0];

                for (int i = 1; i < expr_ops.Count; i++)
                {
                    expr2 = Expression.Or(expr2, expr_ops[i], or_method);
                }
            }

            //
            if (expr1 == null && expr2 == null)
                return Expression.Constant(default(T));

            if (expr1 == null)
                return expr2;

            if (expr2 == null)
                return expr1;

            return Expression.Or(expr1, expr2, or_method);
        }

        static Expression CombineCosts(IList<Expression> ops) => BinaryOr<ConversionCost>(ops, CostOf.Or, Cache.Operators.Or_ConversionCost_ConversionCost);

        /// <summary>
        /// Gets array of parameters indexes that have different type in provided methods.
        /// Implicitly declared parameters are skipped, indexes start with first PHP parameter.
        /// </summary>
        /// <remarks>
        /// This optimizes costof() operation for method overloads which have usually same leading parameters.</remarks>
        static BitArray DifferentArgumentTypeIndexes(MethodBase[] methods)
        {
            int maxlength = 0;

            // collect methods parameters
            var mps = new ParameterInfo[methods.Length][];
            for (int i = 0; i < methods.Length; i++)
            {
                var ps = methods[i].GetParameters();
                var skip = ImplicitParametersCount(ps);

                if (skip != 0)
                {
                    var newps = new ParameterInfo[ps.Length - skip];
                    Array.Copy(ps, skip, newps, 0, newps.Length);
                    ps = newps;
                }

                mps[i] = ps;
                maxlength = Math.Max(maxlength, ps.Length);
            }

            var result = new BitArray(maxlength);

            for (int i = 0; i < maxlength; i++)
            {
                // parameter {i}
                Type pt = null;

                for (int mi = 0; mi < mps.Length; mi++)
                {
                    var ps = mps[mi];
                    if (i < ps.Length)
                    {
                        if (pt == null)
                        {
                            pt = ps[i].ParameterType;
                        }
                        else if (pt != ps[i].ParameterType)
                        {
                            // not matching type
                            result[i] = true;
                            break;
                        }
                    }
                    else
                    {
                        result[i] = true;
                        break;
                    }
                }
            }

            //
            return result;
        }

        #endregion

        #region ArgumentsBinder

        /// <summary>
        /// Helper object managing access to arguments.
        /// Different for arguments passed as an array of values and arguments passed through callsite binder, where their count and types are known.
        /// </summary>
        public abstract class ArgumentsBinder
        {
            #region <TmpVarKey, TmpVarValue>

            /// <summary>
            /// Describes what is computed.
            /// </summary>
            [DebuggerDisplay("{VariableName,nq}")]
            class TmpVarKey : IEquatable<TmpVarKey>
            {
                /// <summary>
                /// Order in which values are initialized.
                /// </summary>
                public int Priority;

                /// <summary>
                /// Index of argument we check for. Index from <c>0</c>.
                /// </summary>
                public int ArgIndex;

                /// <summary>
                /// Optional target type in case of conversion or cost operation.
                /// </summary>
                public Type TargetTypeOpt;

                /// <summary>
                /// Textual prefix used for compare different keys and to create variable name.
                /// </summary>
                public string Prefix;

                public virtual string VariableName => $"{Prefix}{ArgIndex}" + ((TargetTypeOpt != null) ? $"_To_{TargetTypeOpt.Name}" : null);

                #region IEquatable

                public bool Equals(TmpVarKey other) => other.ArgIndex == ArgIndex && other.GetType() == GetType() && Prefix == other.Prefix && TargetTypeOpt == other.TargetTypeOpt;

                public override int GetHashCode() => ArgIndex ^ Prefix.GetHashCode() ^ ((TargetTypeOpt != null) ? TargetTypeOpt.GetHashCode() : 0);

                public override bool Equals(object obj) => obj is TmpVarKey && Equals((TmpVarKey)obj);

                #endregion
            }

            /// <summary>
            /// Bound expression to corresponding <see cref="TmpVarKey"/>.
            /// </summary>
            class TmpVarValue
            {
                /// <summary>
                /// The expression to use. Can be constant or variable.
                /// </summary>
                public Expression Expression;

                /// <summary>
                /// In case of variable, this is its initializer (actual expression).
                /// </summary>
                public Expression TrueInitializer;

                /// <summary>
                /// Initializer in case argument is not provided.
                /// </summary>
                public Expression FalseInitializer;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Context expression. Cannot be <c>null</c>.
            /// </summary>
            readonly protected Expression _ctx;

            /// <summary>
            /// Block of code that initializes temporary variables created by subsequent calls to binding methods.
            /// </summary>
            readonly protected List<Expression> _lazyInitBlock = new List<Expression>();

            /// <summary>
            /// Temporary variables created by binding operations.
            /// Each variable is bound to an argument index - the argument is provided or not.
            /// </summary>
            readonly Dictionary<TmpVarKey, TmpVarValue> _tmpvars = new Dictionary<TmpVarKey, TmpVarValue>();

            bool _created = false;

            #endregion

            protected ArgumentsBinder(Expression ctx)
            {
                Debug.Assert(ctx != null);
                _ctx = ctx;
            }

            /// <summary>
            /// Packed <see cref="Pchp.CodeAnalysis.Semantics.ConversionCallSite"/> of the call site; <c>0</c> for calls made by the runtime itself.
            /// </summary>
            public int CallSite { get; set; }

            /// <summary>
            /// PHP 7: a failed conversion of an argument that raises the warning instead of the call jumps there (<see cref="ConvertExpression.BindArgument"/>);
            /// the bound call gives <c>NULL</c> then (<see cref="WithArgumentWarningLabel"/>).
            /// </summary>
            public LabelTarget ArgumentWarning { get; } = Expression.Label("argument_warning");

            #region ArgumentsBinder Methods

            /// <summary>
            /// Gets expression (dynamic or constant) representing arguments count.
            /// </summary>
            public abstract Expression BindArgsCount();

            /// <summary>
            /// Gets argument at index bound to given parameter.
            /// The expression can be constant in case of default argument value.
            /// </summary>
            public abstract Expression BindArgument(int srcarg, ParameterInfo targetparam = null);

            /// <summary>
            /// Assigns value to <paramref name="targetarg"/>
            /// </summary>
            /// <param name="targetarg">Target argument index.</param>
            /// <param name="expression">Expression to be assigned to the argument.</param>
            /// <returns>The bound assign expression.</returns>
            public abstract Expression BindWriteBack(int targetarg, Expression expression);

            /// <summary>
            /// Bind arguments to array of parameters.
            /// Can return expression with element_type[] or ReadOnlySpan&lt;element_type&gt;
            /// </summary>
            /// <param name="targetparam">The params parameter; its elements are converted as arguments if <see cref="ConvertsParamsElements"/>.</param>
            public abstract Expression BindParamsArray(int fromarg, Type element_type, ParameterInfo targetparam = null);

            /// <summary>
            /// The params parameter of a library routine (<c>params PhpArray[]</c> of <c>array_merge</c>, <c>array_map</c>, ...): its elements are the routine's arguments
            /// and are converted as arguments are (<see cref="ConvertExpression.BindParamsElement"/>), as the compiler does (<c>CodeGenerator.ConvertsParamsElements</c>).
            /// Elements of type <c>PhpValue</c> and <c>PhpAlias</c> need no conversion; params of user routines and of other .NET methods keep their binding.
            /// </summary>
            protected static bool ConvertsParamsElements(ParameterInfo p, Type element_type) =>
                p != null && p.Member is MethodBase method && !method.IsUserRoutine() && IsLibraryType(method.DeclaringType) &&
                element_type != typeof(PhpValue) && element_type != typeof(PhpAlias) && !element_type.IsByRef;

            /// <summary>A type of the runtime or of a PHP extension library, as the compiler's <c>CodeGenerator.DetermineClrSemantic</c> decides.</summary>
            static bool IsLibraryType(Type type) =>
                type != null && (type.Assembly == typeof(Context).Assembly || ReflectionUtils.IsInExtensionLibrary(type));

            /// <summary>
            /// Gets expression representing cost of argument binding operation.
            /// The expression can be constant.
            /// </summary>
            public virtual Expression BindCostOf(int srcarg, Type ptype, bool ismandatory, bool ignorecost)
            {
                var key = new TmpVarKey() { Priority = 100, ArgIndex = srcarg, TargetTypeOpt = ptype, Prefix = "costOf" + (ismandatory ? "" : "Opt") };

                // lookup cache
                if (!_tmpvars.TryGetValue(key, out var value))
                {
                    // bind cost expression
                    value = new TmpVarValue();

                    var expr_cost = ignorecost ? Expression.Constant(ConversionCost.Pass) : ConvertExpression.BindCost(BindArgument(srcarg), ptype);
                    if (expr_cost is ConstantExpression && BindArgsCount() is ConstantExpression)
                    {
                        value.Expression = expr_cost;
                    }
                    else
                    {
                        value.TrueInitializer = expr_cost;
                        value.FalseInitializer = Expression.Constant(ismandatory ? ConversionCost.MissingArgs : ConversionCost.DefaultValue);
                        value.Expression = Expression.Variable(typeof(ConversionCost), key.VariableName);
                    }

                    _tmpvars[key] = value;
                }

                //
                return value.Expression;
            }

            /// <summary>
            /// Gets expression resulting in <see cref="ConversionCost.Pass"/> or <see cref="ConversionCost.TooManyArgs"/> based on actual arguments count.
            /// </summary>
            public virtual Expression BindCostOfTooManyArgs(int expectedargs)
            {
                var key = new TmpVarKey() { Priority = 100, ArgIndex = expectedargs, Prefix = "istoomany" };

                // lookup cache
                if (!_tmpvars.TryGetValue(key, out var value))
                {
                    // bind cost expression
                    value = new TmpVarValue();

                    var expr_argc = BindArgsCount();
                    if ((expr_argc as ConstantExpression)?.Value is int argc)
                    {
                        value.Expression = Expression.Constant((argc > expectedargs) ? ConversionCost.TooManyArgs : ConversionCost.Pass);
                    }
                    else
                    {
                        // istoomanyX = TooManyArgs;  in case we endup in this condition
                        value.TrueInitializer = Expression.Constant(ConversionCost.TooManyArgs);
                        value.FalseInitializer = Expression.Constant(ConversionCost.Pass);
                        value.Expression = Expression.Variable(typeof(ConversionCost), key.VariableName);
                    }

                    _tmpvars[key] = value;
                }

                //
                return value.Expression;
            }

            /// <summary>
            /// After all bindings, creates an expression that initializes the call.
            /// </summary>
            public virtual Expression CreatePreamble(List<ParameterExpression> variables)
            {
                Debug.Assert(!_created);
                _created = true;

                // create arg variables
                var expr_argc = BindArgsCount();
                int? argc_opt = (expr_argc is ConstantExpression) ? (int?)((ConstantExpression)expr_argc).Value : null;

                foreach (var cg in _tmpvars.Where(x => x.Value.TrueInitializer != null).GroupBy(x => x.Key.ArgIndex).OrderBy(x => x.Key))
                {
                    var value_true = new List<Expression>();
                    var value_false = new List<Expression>();

                    // IF (argc > INDEX) cost1 = ..
                    // ELSE cost1 = Missing

                    foreach (var c in cg.OrderBy(x => x.Key.Priority))
                    {
                        // define variable
                        Debug.Assert(c.Value.Expression is ParameterExpression);
                        variables.Add((ParameterExpression)c.Value.Expression);

                        // initializer expression
                        value_true.Add(Expression.Assign(c.Value.Expression, c.Value.TrueInitializer));
                        value_false.Add(Expression.Assign(c.Value.Expression, c.Value.FalseInitializer));
                    }

                    if (argc_opt.HasValue)
                    {
                        // we know in compile time whether the argument is missing or we can safely compute the cost
                        _lazyInitBlock.AddRange((argc_opt.Value > cg.Key) ? value_true : value_false);
                    }
                    else
                    {
                        // check in compile time whether the argument is missing
                        _lazyInitBlock.Add(Expression.IfThenElse(Expression.GreaterThan(expr_argc, Expression.Constant(cg.Key)), // argc > INDEX
                            Expression.Block(value_true),
                            Expression.Block(value_false)));
                    }
                }

                //
                return (_lazyInitBlock.Count != 0) ? (Expression)Expression.Block(_lazyInitBlock) : Expression.Empty();
            }

            /// <summary>
            /// Creates expression representing value from [DefaultValueAttribute]
            /// </summary>
            protected Expression BindDefaultValue(Type containingType, DefaultValueAttribute/*!*/attr)
            {
                Debug.Assert(attr != null);

                //if (ReflectionUtils.IsTraitType(containingType) && !containingType.IsConstructedGenericType)
                //{
                //    // UNREACHABLE

                //    // construct something! T<object>
                //    // NOTE: "self::class" will refer to "System.Object"
                //    containingType = containingType.MakeGenericType(typeof(object));
                //}

                var field = Expression.Field(null, attr.ExplicitType ?? containingType, attr.FieldName);
                if (field.Type == typeof(Func<Context, PhpValue>))
                {
                    // we can call the stub directly:
                    // var func = Expression.Call(null, attr.ExplicitType ?? containingType, attr.FieldName + "Func", _ctx);

                    // return {field}(ctx)
                    return Expression.Call(field, field.Type.GetMethod("Invoke"), _ctx);
                }
                else
                {
                    return field;
                }
            }

            #endregion

            #region ArgsArrayBinder

            internal sealed class ArgsSpanBinder : ArgumentsBinder
            {
                /// <summary>
                /// Expression representing array of input arguments.
                /// </summary>
                readonly Expression _argsarray;

                /// <summary>
                /// Lazily initialized variable with arguments count.
                /// </summary>
                ParameterExpression _lazyArgc = null;

                public ArgsSpanBinder(Expression ctx, Expression argsarray)
                    : base(ctx)
                {
                    if (argsarray == null) throw new ArgumentNullException();
                    if (argsarray.Type != typeof(ReadOnlySpan<PhpValue>)) throw new ArgumentException();

                    _argsarray = argsarray;
                }

                public Type ElementType => _argsarray.Type.GenericTypeArguments[0];

                public override Expression BindArgsCount()
                {
                    if (_lazyArgc == null)
                    {
                        _lazyArgc = Expression.Variable(typeof(int), "argc");

                        // argc = argv.Length;
                        var length = Expression.Property(_argsarray, Cache.Properties.ReadOnlySpanPhpValue_Length);
                        _lazyInitBlock.Add(Expression.Assign(_lazyArgc, length));
                    }

                    return _lazyArgc;
                }

                public override Expression BindArgument(int srcarg, ParameterInfo targetparam = null)
                {
                    Debug.Assert(srcarg >= 0);

                    // cache the argument value

                    var key = new TmpVarKey() { Priority = 0 /*first*/, ArgIndex = srcarg, Prefix = "arg" };
                    if (!_tmpvars.TryGetValue(key, out var value))
                    {
                        value = new TmpVarValue();

                        value.TrueInitializer = Expression.Call(Cache.Operators.GetItem_ReadOnlySpanPhpValue_Int, _argsarray, Expression.Constant(srcarg));
                        value.FalseInitializer = ConvertExpression.BindDefault(Cache.Types.PhpValue); // ~ default(_argsarray.Type.GetElementType())
                        value.Expression = Expression.Variable(Cache.Types.PhpValue, "arg_" + srcarg);

                        //
                        _tmpvars[key] = value;
                    }

                    if (targetparam != null)
                    {
                        DefaultValueAttribute defaultValueAttr = null;

                        // create specialized variable with default value
                        if (targetparam.HasDefaultValue || (defaultValueAttr = targetparam.GetCustomAttribute<DefaultValueAttribute>()) != null)
                        {
                            Debug.Assert(!targetparam.ParameterType.IsByRef);   // parameter with a default value cannot be byref (at least we don't expect it)

                            // the default value expression
                            var defaultValueExpr = defaultValueAttr != null
                                ? BindDefaultValue(targetparam.Member.DeclaringType, defaultValueAttr)
                                : Expression.Constant(targetparam.DefaultValue);

                            var expression = (targetparam.ParameterType == typeof(object) && BinderHelpers.DetermineClrSemantic(targetparam))
                                ? ConvertExpression.Bind_ToClr(value.Expression, _ctx) // (object)expression
                                : ConvertExpression.BindArgument(value.Expression, targetparam, targetparam.ParameterType, CallSite, _ctx, ArgumentWarning);

                            // converted in the call's argument list, in the order of the parameters as PHP does, and only for the overload that is called (#1292);
                            // the default value is evaluated only when the argument is not passed
                            // Template: argc > srcarg ? CONVERT(arg_srcarg) : DEFAULT
                            return Expression.Condition(
                                Expression.GreaterThan(BindArgsCount(), Expression.Constant(srcarg)),
                                expression,
                                ConvertExpression.BindArgument(defaultValueExpr, targetparam, expression.Type, CallSite, _ctx), // ~ default(targetparam)
                                expression.Type);
                        }
                    }

                    if (targetparam == null)
                    {
                        return value.Expression;
                    }
                    else
                    {
                        var ptype = targetparam.ParameterType;

                        // TODO: ptype.IsByRef -> implement write-back after the invocation
                        if (ptype.IsByRef)
                        {
                            ptype = ptype.GetElementType(); // LINQ will create a local variable for it implicitly
                        }

                        return (ptype == typeof(object) && BinderHelpers.DetermineClrSemantic(targetparam))
                            ? ConvertExpression.Bind_ToClr(value.Expression, _ctx) // (object)expression // CLR semantic
                            : ConvertExpression.BindArgument(value.Expression, targetparam, ptype, CallSite, _ctx, ArgumentWarning); // regular PHP conversion
                    }
                }

                public override Expression BindWriteBack(int targetarg, Expression expression)
                {
                    // the span is read-only: only an argument passed by reference (an alias) can be written back

                    // Template:
                    // if (argc > targetarg && (arg = argv[targetarg]).IsAlias) arg.Alias.Value = (PhpValue)expression;
                    var arg = Expression.Variable(Cache.Types.PhpValue, "writeback_" + targetarg);

                    return Expression.Block(
                        new[] { arg },
                        Expression.IfThen(
                            Expression.AndAlso(
                                Expression.GreaterThan(BindArgsCount(), Expression.Constant(targetarg)),
                                Expression.Property(
                                    Expression.Assign(arg, Expression.Call(Cache.Operators.GetItem_ReadOnlySpanPhpValue_Int, _argsarray, Expression.Constant(targetarg))),
                                    nameof(PhpValue.IsAlias))),
                            Expression.Assign(
                                Expression.Property(Expression.Property(arg, nameof(PhpValue.Alias)), Cache.PhpAlias.Value),
                                ConvertExpression.BindToValue(expression))));
                }

                public override Expression BindParamsArray(int fromarg, Type element_type, ParameterInfo targetparam = null)
                {
                    var array_element_type = this.ElementType; // PhpValue always
                    if (array_element_type != element_type)
                    {
                        if (ConvertsParamsElements(targetparam, element_type))
                        {
                            return BindConvertedParamsArray(fromarg, element_type, targetparam);
                        }

                        throw new NotImplementedException();
                    }

                    if (fromarg == 0)
                    {
                        return _argsarray;
                    }

                    return Expression.Call(
                        _argsarray,
                        Cache.Operators.ReadOnlySpanPhpValue_Slice_Int,
                        Cache.Expressions.Create(fromarg)
                    );
                }

                /// <summary>
                /// Template:
                /// <code>
                /// n = argc - fromarg; arr = new T[n &gt; 0 ? n : 0];
                /// for (i = 0; i &lt; n; i++) arr[i] = CONVERT(argv[fromarg + i]);   // in order; the first failure throws (or raises the PHP 7 warning)
                /// arr
                /// </code>
                /// </summary>
                Expression BindConvertedParamsArray(int fromarg, Type element_type, ParameterInfo targetparam)
                {
                    var n = Expression.Variable(typeof(int), "params_n");
                    var i = Expression.Variable(typeof(int), "params_i");
                    var arr = Expression.Variable(element_type.MakeArrayType(), "params");
                    var brk = Expression.Label("params_end");

                    var value = Expression.Call(Cache.Operators.GetItem_ReadOnlySpanPhpValue_Int, _argsarray, Expression.Add(i, Expression.Constant(fromarg)));
                    var element = ConvertExpression.BindParamsElement(value, targetparam, element_type, CallSite, _ctx, ArgumentWarning, 0, indexExpr: i);

                    return Expression.Block(
                        new[] { n, i, arr },
                        Expression.Assign(n, Expression.Subtract(BindArgsCount(), Expression.Constant(fromarg))),
                        Expression.Assign(arr, Expression.NewArrayBounds(element_type, Expression.Condition(Expression.GreaterThan(n, Expression.Constant(0)), n, Expression.Constant(0)))),
                        Expression.Assign(i, Expression.Constant(0)),
                        Expression.Loop(
                            Expression.IfThenElse(
                                Expression.LessThan(i, n),
                                Expression.Block(
                                    Expression.Assign(Expression.ArrayAccess(arr, i), element),
                                    Expression.PreIncrementAssign(i)),
                                Expression.Break(brk)),
                            brk),
                        arr);
                }

                public override Expression CreatePreamble(List<ParameterExpression> variables)
                {
                    var body = base.CreatePreamble(variables);

                    if (_lazyArgc != null)
                    {
                        variables.Add(_lazyArgc);
                    }

                    return body;
                }
            }

            #endregion

            #region ArgsBinder

            internal sealed class ArgsBinder : ArgumentsBinder
            {
                /// <summary>
                /// List of given call arguments.
                /// May contain a runtime chain following an argument (argument of a value type implementing <see cref="IRuntimeChain"/>).
                /// </summary>
                readonly Expression[] _args;

                /// <summary>
                /// Class context for visibility checks.
                /// </summary>
                readonly Type _classContext;

                /// <summary>
                /// Lazily initialized variable with arguments count.
                /// </summary>
                ConstantExpression _lazyArgc = null;

                public ArgsBinder(Expression ctx, Expression[] args, Type classContext)
                    : base(ctx)
                {
                    _args = args;
                    _classContext = classContext;
                }

                public override Expression BindArgsCount()
                {
                    if (_lazyArgc == null)
                    {
                        int count = 0;
                        foreach (var x in _args)
                        {
                            if (!BinderHelpers.IsRuntimeChain(x.Type))
                            {
                                count++;
                            }
                        }

                        //
                        _lazyArgc = Expression.Constant(count, typeof(int));
                    }

                    return _lazyArgc;
                }

                int MapToArgsIndex(int srcarg)
                {
                    var args = _args;
                    if (srcarg > 0 && srcarg < args.Length) // [0] is never IRuntimeChain
                    {
                        // skip RuntimeChain's
                        for (int i = 1; i <= srcarg && i < args.Length; i++)
                        {
                            if (BinderHelpers.IsRuntimeChain(args[i].Type))
                            {
                                ++srcarg;
                            }
                        }
                    }

                    return srcarg;
                }

                bool TryBindArgument(int srcarg, Type targetType, out Expression arg, out Expression expr, bool isClrSemantic, ParameterInfo targetparam = null)
                {
                    var args = _args;
                    if (srcarg >= 0 && srcarg < args.Length)
                    {
                        // skip RuntimeChain's
                        srcarg = MapToArgsIndex(srcarg);

                        //
                        if (srcarg < args.Length)
                        {
                            arg = args[srcarg];

                            // apply the runtime chain:
                            if (srcarg + 1 < args.Length)
                            {
                                BinderHelpers.TryAppendRuntimeChain(ref arg, args[srcarg + 1], _ctx, _classContext, targetType == typeof(PhpAlias));
                            }

                            //
                            if (targetType != null)
                            {
                                expr = (targetType == typeof(object) && isClrSemantic)
                                    ? ConvertExpression.Bind_ToClr(arg, _ctx) // (object)expression
                                    : targetparam != null
                                        ? ConvertExpression.BindArgument(arg, targetparam, targetType.IsByRef ? targetType.GetElementType() : targetType, CallSite, _ctx, ArgumentWarning)
                                        : ConvertExpression.Bind(arg, targetType, _ctx);
                            }
                            else
                            {
                                expr = arg;
                            }

                            //
                            return true;
                        }
                    }

                    // not provided
                    expr = null;
                    arg = null;
                    return false;
                }

                public override Expression BindArgument(int srcarg, ParameterInfo targetparam = null)
                {
                    Debug.Assert(srcarg >= 0);

                    // default value
                    Expression defaultExpr = null;
                    if (targetparam != null)
                    {
                        if (targetparam.HasDefaultValue)
                        {
                            defaultExpr = ConvertExpression.BindArgument(Expression.Constant(targetparam.DefaultValue), targetparam, targetparam.ParameterType, CallSite, _ctx);
                        }
                        else
                        {
                            var defaultValueAttr = targetparam.GetCustomAttribute<DefaultValueAttribute>();
                            if (defaultValueAttr != null)
                            {
                                defaultExpr = ConvertExpression.BindArgument(BindDefaultValue(targetparam.Member.DeclaringType, defaultValueAttr), targetparam, targetparam.ParameterType, CallSite, _ctx);
                            }
                        }
                    }

                    //
                    if (TryBindArgument(srcarg, targetparam?.ParameterType, out var arg, out var expr, isClrSemantic: BinderHelpers.DetermineClrSemantic(targetparam), targetparam))
                    {
                        // handle default value
                        if (defaultExpr != null)
                        {
                            // not when passing parameter by reference!
                            var isByRef = expr.Type == Cache.Types.PhpAlias[0] || (targetparam != null && targetparam.ParameterType.IsByRef);
                            if (isByRef == false)
                            {
                                // Template: (expr != null) ? expr : <default>
                                expr = Expression.Condition(BinderHelpers.IsNullExpression(arg), defaultExpr, expr);
                            }
                        }

                        return expr;
                    }
                    else
                    {
                        if (targetparam != null)
                        {
                            if (defaultExpr != null)
                            {
                                return defaultExpr;
                            }

                            //
                            return ConvertExpression.BindDefault(targetparam.ParameterType);
                        }

                        return Expression.Constant(null, typeof(object));
                    }
                }

                public override Expression BindWriteBack(int targetarg, Expression expression)
                {
                    var argi = MapToArgsIndex(targetarg);
                    if (argi < 0 || argi >= _args.Length)
                    {
                        // argument not provided,
                        // nothing to write back
                        return Expression.Empty();
                    }

                    var arg = _args[argi];
                    if (argi + 1 < _args.Length && BinderHelpers.TryAppendRuntimeChain(ref arg, _args[argi + 1], _ctx, _classContext, asalias: true))
                    {
                        // IRuntimeChain
                        // {arg} : PhpAlias
                        Debug.Assert(arg.Type == Cache.Types.PhpAlias[0]);
                    }

                    return BinderHelpers.BindAssign(arg, expression, _ctx);
                }

                public override Expression BindParamsArray(int fromarg, Type element_type, ParameterInfo targetparam = null)
                {
                    var count = _args.Length - fromarg;

                    if (count <= 0)
                    {
                        // empty array:

                        // return static singleton with empty array
                        // Template: Array.Empty<element_type>()
                        return BinderHelpers.EmptyArray(element_type);
                    }

                    var values = new List<Expression>(count);
                    var converts = ConvertsParamsElements(targetparam, element_type);
                    int srcarg = fromarg;
                    while (TryBindArgument(srcarg++, converts ? null : element_type, out var arg, out var expr, isClrSemantic: false))
                    {
                        values.Add(converts
                            ? ConvertExpression.BindParamsElement(expr, targetparam, element_type, CallSite, _ctx, ArgumentWarning, values.Count) // as an argument (expr is the argument with its runtime chain)
                            : expr);
                    }

                    return Expression.NewArrayInit(element_type, values);
                }

                public override Expression BindCostOf(int srcarg, Type ptype, bool ismandatory, bool ignorecost)
                {
                    if (MapToArgsIndex(srcarg) < _args.Length)
                    {
                        return base.BindCostOf(srcarg, ptype, ismandatory, ignorecost);
                    }
                    else
                    {
                        return Expression.Constant(ismandatory ? ConversionCost.MissingArgs : ConversionCost.DefaultValue);
                    }
                }
            }

            #endregion
        }

        #endregion

        /// <summary>
        /// Creates expression that computes cost of the method call with given arguments.
        /// </summary>
        /// <param name="method">Method to calculate the cost.</param>
        /// <param name="args">Arguments provider.</param>
        /// <param name="costofargs">Indexes of parameters which costof() have to be calculated.</param>
        /// <param name="minCost">Gets minimal compile-time cost of conversion.</param>
        /// <returns>Expression getting cost of conversion.</returns>
        static Expression BindCostOf(MethodBase method, ArgumentsBinder args, BitArray costofargs, out ConversionCost minCost)
        {
            if (method == null || args == null)
                throw new ArgumentNullException();

            var ps = method.GetParameters();

            minCost = ConversionCost.Pass;

            // method( {implicit}, {mandatory}, {optional+params} )

            var nimplicit = ImplicitParametersCount(ps);
            var nmandatory = MandatoryParametersCount(ps, nimplicit);
            var noptional = ps.Length - nimplicit - nmandatory;

            /*
             * var result = ConversionCost.Pass; // == 0
             * 
             * result = CostOf(argv[0], T1) | CostOf(argv[1], T2) | ... CostOf(argv[nmandatory - 1], TN)    // ! BinaryOrCosts(...)
             * result |= (argc > expectedargs) ? TooManyArgs : Pass;
             * IF (noptional > 0) { ... }
             * 
             * return result;
             */

            var expr_argc = args.BindArgsCount();
            int? argc_opt = (expr_argc is ConstantExpression) ? (int?)((ConstantExpression)expr_argc).Value : null;

            // parameters cost
            var block_cost = new List<Expression>();
            var expr_costs = new List<Expression>();
            bool hasparams = false;
            for (int im = 0; im < nmandatory + noptional; im++)
            {
                var p = ps[nimplicit + im];
                if (noptional != 0 && p.Position == ps.Length - 1 && p.IsParamsParameter(out var element_type))
                {
                    hasparams = true;

                    // for (int o = io + nmandatory; o < argc; o++) result |= CostOf(argv[o], p.ElementType)
                    if (argc_opt.HasValue)
                    {
                        if (im < argc_opt.Value)
                        {
                            // remmeber this overload has some overhead:
                            expr_costs.Add(Expression.Constant(ConversionCost.PassCostly));

                            // cost of remaining arguments:
                            for (; im < argc_opt.Value; im++)
                            {
                                expr_costs.Add(args.BindCostOf(im, element_type, false, false));
                            }
                        }
                    }
                    else
                    {
                        // (argc >= nmandatory + noptional) ? (PassCostly | DefaultValue) : Pass
                        // NOTE: DefaultValue is greater than Warning, least prefered overload

                        var cost = Expression.Condition(
                            test: Expression.GreaterThanOrEqual(expr_argc, Expression.Constant(nmandatory + noptional)),
                            ifTrue: Expression.Constant(ConversionCost.DefaultValue | ConversionCost.PassCostly),
                            ifFalse: Expression.Constant(ConversionCost.Pass));

                        expr_costs.Add(cost);
                    }

                    break;
                }

                //
                expr_costs.Add(args.BindCostOf(im, p.ParameterType, im < nmandatory, costofargs[im] == false));
            }

            if (hasparams == false)
            {
                // (argc > expectedargs) ? TooManyArgs : Pass
                expr_costs.Add(args.BindCostOfTooManyArgs(nmandatory + noptional));
            }

            // collect known costs
            foreach (var cc in expr_costs.OfType<ConstantExpression>().Select(x => (ConversionCost)x.Value))
            {
                minCost |= cc;
            }

            //
            return CombineCosts(expr_costs);
        }

        public static Expression BindOverloadCall(Type treturn, Expression target, MethodBase[] methods, Expression ctx, Expression argsarray, bool isStaticCallSyntax, object lateStaticType = null, int callsite = 0)
        {
            Expression Bind(int site)
            {
                var candidates = methods;
                for (; ; )
                {
                    var args = new ArgumentsBinder.ArgsSpanBinder(ctx, argsarray) { CallSite = site };
                    var result = BindOverloadCall(treturn, target, ref candidates, ctx, args, isStaticCallSyntax, lateStaticType);
                    if (result != null)
                    {
                        return WithArgumentWarningLabel(result, args.ArgumentWarning, ctx);
                    }
                }
            }

            var call = Bind(callsite);

            if (callsite == 0 && methods.Length != 0 && methods.All(m => !m.IsUserRoutine()))
            {
                // a library routine or constructor called by the runtime (a callback, call_user_func, $f() or new $c() in a coercive file, reflection):
                // the calling module is not known, the language level of the Context decides (Jakub: modules are usually compiled at the same level)
                var php7 = Bind(ConversionCallSite.Pack(ConversionMode.Coerce, s_php7));
                if (ConvertExpression.HasPhp7Conversion(php7) || methods.Any(HasPhp7ConstructorArgument))
                {
                    // Template: ctx.ArgumentErrorsWarn() ? CALL_7 : CALL
                    call = Expression.Condition(Expression.Call(s_argumentErrorsWarn, ctx), php7, call, call.Type);
                }
            }

            return call;
        }

        public static Expression BindOverloadCall(Type treturn, Expression target, MethodBase[] methods, Expression ctx, Expression[] args, bool isStaticCallSyntax, object lateStaticType = null, Type classContext = null, int callsite = 0)
        {
            for (; ; )
            {
                var binder = new ArgumentsBinder.ArgsBinder(ctx, args, classContext) { CallSite = callsite };
                var result = BindOverloadCall(treturn, target, ref methods, ctx, binder, isStaticCallSyntax, lateStaticType);
                if (result != null)
                {
                    return WithArgumentWarningLabel(result, binder.ArgumentWarning, ctx);
                }
            }
        }

        static readonly Version s_php7 = new Version(7, 4);

        /// <summary>A library constructor with a parameter PHP 7 checks: its <c>TypeError</c> has the PHP 7 text (constructors throw, no warning).</summary>
        static bool HasPhp7ConstructorArgument(MethodBase m) =>
            m is ConstructorInfo && m.GetParameters().Any(p => ConvertExpression.ArgumentTypeErrorSite(m, p, p.ParameterType, s_php7)?.IsLibraryArgument_Php7 == true);

        static readonly MethodInfo s_argumentErrorsWarn = typeof(LanguageLevelExtensions).GetMethod(nameof(LanguageLevelExtensions.ArgumentErrorsWarn), BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(Context) }, null);

        /// <summary>
        /// PHP 7: a library routine whose argument does not convert is not called; the conversion raised the warning and jumped to <paramref name="warning"/>.
        /// Template: { result = CALL; goto end; warning: result = NULL; end: result }
        /// (the result in a variable: a label with a value of a reference type gives an invalid program in a call site's rule).
        /// </summary>
        static Expression WithArgumentWarningLabel(Expression call, LabelTarget warning, Expression ctx)
        {
            if (!ConvertExpression.JumpsTo(call, warning))
            {
                return call;
            }

            var end = Expression.Label("end");
            if (call.Type == typeof(void))
            {
                return Expression.Block(call, Expression.Goto(end), Expression.Label(warning), Expression.Label(end));
            }

            var result = Expression.Variable(call.Type, "result");
            return Expression.Block(call.Type, new[] { result },
                Expression.Assign(result, call),
                Expression.Goto(end),
                Expression.Label(warning),
                Expression.Assign(result, ConvertExpression.Bind(Expression.Constant(PhpValue.Null), call.Type, ctx)),
                Expression.Label(end),
                result);
        }

        #region MethodCostInfo

        /// <summary>
        /// Helper struct containing result of method cost.
        /// </summary>
        struct MethodCostInfo
        {
            /// <summary>
            /// Expression determining the cost of method call.
            /// </summary>
            public Expression CostExpr;

            /// <summary>
            /// Method.
            /// </summary>
            public MethodBase Method;

            /// <summary>
            /// Optional. Resolved cost.
            /// </summary>
            public ConversionCost? ResolvedCost => (CostExpr is ConstantExpression) ? (ConversionCost?)(ConversionCost)((ConstantExpression)CostExpr).Value : null;

            /// <summary>
            /// Minimal cost known in compile time.
            /// </summary>
            public ConversionCost MinimalCost;

            ///// <summary>
            ///// Parameters count.
            ///// </summary>
            //public int ParametersCount => Method.GetParameters().Length;
        }

        /// <summary>
        /// Helper comparer providing cheaper and shorter methods first.
        /// Handles case when two methods are candidates with the same cost (the first one gets called).
        /// </summary>
        sealed class MethodCostInfoComparer : IComparer<MethodCostInfo>
        {
            int IComparer<MethodCostInfo>.Compare(MethodCostInfo x, MethodCostInfo y)
            {
                var xps = x.Method.GetParameters();
                var yps = y.Method.GetParameters();

                // shorter signature first:
                if (xps.Length != yps.Length)
                {
                    return xps.Length - yps.Length;
                }

                if (xps.Length != 0)
                {
                    // less cost first:
                    if (x.MinimalCost < y.MinimalCost) return -1;
                    if (x.MinimalCost > y.MinimalCost) return +1;
                }

                return 0;
            }
        }

        #endregion

        /// <summary>
        /// Creates expression with overload resolution.
        /// </summary>
        /// <param name="treturn">Expected return type.</param>
        /// <param name="target">Target instance in case of instance methods.</param>
        /// <param name="methods">List of methods to resolve overload.</param>
        /// <param name="ctx">Expression of current runtime context.</param>
        /// <param name="args">Provides arguments.</param>
        /// <param name="isStaticCallSyntax">Whether the call is in form of a static method call (TYPE::METHOD()).</param>
        /// <param name="lateStaticType">Optional type used to statically invoke the method (late static type).</param>
        /// <returns>Expression representing overload call with resolution or <c>null</c> in case binding should be restarted with updated array of <paramref name="methods"/>.</returns>
        static Expression BindOverloadCall(Type treturn, Expression target, ref MethodBase[] methods, Expression ctx, ArgumentsBinder args, bool isStaticCallSyntax, object lateStaticType = null)
        {
            if (methods == null || args == null)
                throw new ArgumentNullException();

            // overload resolution

            /*
             * cost1 = CostOf(m1)
             * cost2 = CostOf(m2)
             * ...
             * best = Min(cost1, .., costN)
             * if (cost1 == best) m1( ... )
             * ...
             * default(T) // unreachable
             */

            var locals = new List<ParameterExpression>();
            var body = new List<Expression>();

            Expression invoke = Expression.Default(treturn);

            //
            if (methods.Length == 0)
            {
                throw new ArgumentException("No method matches the provided parameters.");    // no method to call
                // invoke = ERR
            }
            if (methods.Length == 1)
            {
                // just this piece of code is enough:
                invoke = ConvertExpression.Bind(BindCastToFalse(BinderHelpers.BindToCall(target, methods[0], ctx, args, isStaticCallSyntax, lateStaticType), DoCastToFalse(methods[0], treturn)), treturn, ctx);
            }
            else
            {
                var list = new List<MethodCostInfo>();

                // collect arguments, that have same type across all provided methods => we don't have to check costof()
                var makeCostOf = DifferentArgumentTypeIndexes(methods); // parameters which costof() have to be calculated and compared to others

                // costX = CostOf(mX)
                foreach (var m in methods)
                {
                    var expr_cost = BindCostOf(m, args, makeCostOf, out var mincost); // cost expression + minimal cost resolved in compile time
                    if (mincost >= ConversionCost.NoConversion)
                        continue;   // we don't have to try this overload

                    var cost_var = Expression.Variable(typeof(ConversionCost), "cost" + list.Count);
                    var const_cost = expr_cost as ConstantExpression;

                    if (const_cost == null)
                    {
                        body.Add(Expression.Assign(cost_var, expr_cost));   // costX = CostOf(m)
                    }

                    list.Add(new MethodCostInfo()
                    {
                        Method = m,
                        CostExpr = (Expression)const_cost ?? cost_var,
                        MinimalCost = mincost,
                    });
                }

                if (list.Count != 0)
                {
                    var minresolved = ConversionCost.Error;
                    foreach (var c in list.Where(c => c.ResolvedCost.HasValue))
                    {
                        minresolved = CostOf.Min(minresolved, c.ResolvedCost.Value);
                    }

                    if (list.All(c => c.ResolvedCost.HasValue))
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            if (list[i].ResolvedCost.Value == minresolved)
                            {
                                list = new List<MethodCostInfo>() { list[i] };
                                break;
                            }
                        }
                    }
                    else
                    {
                        // if minimal cost is greater than some resolved cost, we can reduce it
                        if (minresolved < ConversionCost.Error)
                        {
                            for (int i = list.Count - 1; i >= 0; i--)
                            {
                                if (list[i].MinimalCost > minresolved)
                                {
                                    list.RemoveAt(i);
                                }
                            }
                        }
                    }
                }

                if (list.Count < methods.Length)
                {
                    // restart binding with reduced list
                    methods = list.Select(l => l.Method).ToArray();
                    return null;
                }

                Debug.Assert(list.Count != 0);

                // declare costI local variables
                locals.AddRange(list.Select(l => l.CostExpr).OfType<ParameterExpression>());

                // best = Min( cost1, .., costN )
                var expr_best = Expression.Variable(typeof(ConversionCost), "best");
                var min_cost_cost = typeof(CostOf).GetMethod("Min", typeof(ConversionCost), typeof(ConversionCost));
                Expression minexpr = list[0].CostExpr;
                for (int i = 1; i < list.Count; i++)
                {
                    minexpr = Expression.Call(min_cost_cost, list[i].CostExpr, minexpr);
                }
                body.Add(Expression.Assign(expr_best, minexpr));
                locals.Add(expr_best);

                // order methods (most probable call first, less args first)
                // handles case of two candidates with the same cost:
                list.Sort(new MethodCostInfoComparer());

                // switch over method costs
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    // (best == costI) mI(...) : ...

                    var m = list[i].Method;
                    var mcall = ConvertExpression.Bind(BindCastToFalse(BinderHelpers.BindToCall(target, m, ctx, args, isStaticCallSyntax, lateStaticType), DoCastToFalse(m, treturn)), treturn, ctx);
                    invoke = Expression.Condition(Expression.Equal(expr_best, list[i].CostExpr), mcall, invoke);
                }
            }

            //
            body.Insert(0, args.CreatePreamble(locals));

            //
            body.Add(invoke);

            // return Block { ... ; invoke; }
            return Expression.Block(treturn, locals, body);
        }

        /// <summary>
        /// In case the method has [return: CastToFalse],
        /// the return value -1 or null is converted to false.
        /// </summary>
        static Expression BindCastToFalse(Expression expr, bool hasCastToFalse)
        {
            if (hasCastToFalse)
            {
                var x = Expression.Variable(expr.Type);
                var assign = Expression.Assign(x, expr);    // x = <expr>

                Expression test;
                Expression value = x;

                if (expr.Type == typeof(int) || expr.Type == typeof(long))
                {
                    // Template: test = x >= 0
                    test = Expression.GreaterThanOrEqual(x, Cache.Expressions.Create(0));
                }
                else if (expr.Type == typeof(double))
                {
                    // Template: test = x >= 0.0
                    test = Expression.GreaterThanOrEqual(x, Expression.Constant(0.0));
                }
                else if (expr.Type == typeof(PhpString))
                {
                    // Template: test = !x.IsDefault
                    test = Expression.Not(Expression.Property(x, Cache.PhpString.IsDefault));
                }
                else if (expr.Type.IsValueType == false)  // reference type
                {
                    // Template: test = x != null
                    test = Expression.ReferenceNotEqual(x, Expression.Constant(null, x.Type));
                }
                else if (expr.Type.IsNullable_T(out _))
                {
                    // Template:
                    // test = x.HasValue
                    // value = x.GetValueOrDefault

                    test = Expression.Property(x, "HasValue"); // nameof(Nullable<>.HasValue)
                    value = Expression.Call(x, x.Type.GetMethod("GetValueOrDefault", Array.Empty<Type>()));
                }
                else
                {
                    Debug.Fail($"[CastToFalse] for an unexpected type '{expr.Type}'.");
                    return expr;
                }

                // Template: x = <expr>; test ? (PhpValue)value : PhpValue.False
                // the call is a statement of its own: a member access on a value type (x.IsDefault) cannot contain the call,
                // the argument conversions may jump out of the call (OverloadBinder.WithArgumentWarningLabel)
                expr = Expression.Condition(
                    test,
                    ConvertExpression.BindToValue(value),
                    Expression.Field(null, Cache.Properties.PhpValue_False));

                //
                return Expression.Block(
                    expr.Type,
                    new[] { x },
                    new[] { assign, expr });
            }
            //else if (expr.Type.IsNullable_T(out var t)) // Nullable -> Value | False
            //{
            //    // Template:
            //    //   tmp = expr
            //    //   tmp.HasValue ? tmp.GetValueOrDefault() : FALSE

            //    var tmp = Expression.Variable(expr.Type);
            //    var assign = Expression.Assign(tmp, expr);    // tmp = <expr>
            //    var test = Expression.Property(assign, "HasValue");

            //    expr = Expression.Condition(
            //        test,
            //        ifTrue: ConvertExpression.BindToValue(Expression.Call(tmp, expr.Type.GetMethod("GetValueOrDefault", Array.Empty<Type>()))),
            //        ifFalse: Expression.Property(null, Cache.Properties.PhpValue_False));

            //    //
            //    return Expression.Block(
            //        expr.Type,
            //        new[] { tmp },
            //        new[] { expr });
            //}

            return expr;
        }

        static bool DoCastToFalse(MethodBase m, Type returntype)
        {
            return returntype != typeof(void) && m is MethodInfo && ((MethodInfo)m).ReturnTypeCustomAttributes.IsDefined(typeof(CastToFalse), false);
        }
    }
}
