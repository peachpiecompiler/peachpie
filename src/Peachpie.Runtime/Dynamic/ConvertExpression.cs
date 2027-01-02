using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core.Reflection;

namespace Pchp.Core.Dynamic
{
    /// <summary>
    /// Helper methods for converting expressions (implicit conversions).
    /// </summary>
    internal static class ConvertExpression
    {
        #region Bind

        /// <summary>
        /// Creates expression that converts <paramref name="arg"/> to <paramref name="target"/> type.
        /// </summary>
        /// <param name="arg">Source expression to be converted.</param>
        /// <param name="target">Target type.</param>
        /// <param name="ctx">Expression with current context.</param>
        /// <returns>Expression converting <paramref name="arg"/> to <paramref name="target"/> type.</returns>
        public static Expression Bind(Expression arg, Type target, Expression ctx)
            => Bind(arg, new TargetType<Type>(target, allowsNull: true), ConversionMode.Cast, null, ctx);

        /// <summary>
        /// Creates expression that converts an argument to the type of the parameter <paramref name="p"/>:
        /// strict if the call site is in a file with <c>strict_types=1</c>, otherwise in the mode of the callee
        /// (user routines coercive, library routines coercive with <c>null</c> to scalars allowed).
        /// </summary>
        /// <param name="arg">The argument.</param>
        /// <param name="p">The parameter.</param>
        /// <param name="ptype">The parameter type (the element type of a by-ref parameter).</param>
        /// <param name="callsite">Packed <see cref="ConversionCallSite"/> of the call site, <c>0</c> if the call does not come from compiled code.</param>
        /// <param name="ctx">Expression with current context.</param>
        /// <param name="warning">PHP 7: a failed conversion that raises the warning instead of the call jumps there (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>).</param>
        public static Expression BindArgument(Expression arg, ParameterInfo p, Type ptype, int callsite, Expression ctx, LabelTarget warning = null)
        {
            if (p?.Member is MethodBase method && !(IsNullConstant(arg) && arg.Type == typeof(object)))  // (object)null: a default value of null keeps the CLR rules
            {
                // a caller with strict_types: strict for all routines; otherwise the mode of the callee
                var mode = ConversionCallSite.ModeOf(callsite) == ConversionMode.Strict ? ConversionMode.Strict
                    : method.IsUserRoutine() || ptype == typeof(object) ? ConversionMode.Coerce : ConversionMode.CoerceInternal;

                // the calling module's language version; calls made by the runtime itself use the callee's module version
                var language = callsite != 0 ? ConversionCallSite.LanguageOf(callsite) : LanguageVersionOf(method.DeclaringType);

                var target = new TargetType<Type>(ptype, allowsNull: p.IsNullable());

                // a strict caller checks the declared PHP type of a PhpValue parameter (?int, string|int), as a direct call does
                if (mode == ConversionMode.Strict && ptype == typeof(PhpValue) && DeclaredTarget(p) is TargetType<Type> declared)
                {
                    target = declared;
                }

                // a user routine: TypeError worded from its metadata; PHP 7, a library routine: the warning instead of the call, not TypeError (constructors throw it)
                var site = ArgumentTypeErrorSite(method, p, ptype, language);
                var warns = site.HasValue && site.Value.RaisesArgumentWarning_Php7(mode) && !(method is ConstructorInfo);
                var error = method.IsUserRoutine() && p.Member == method
                    ? ConversionPlanExpression.ConversionError.ForDeclaration(p)
                    : ConversionPlanExpression.ConversionError.For(site, null, warns ? warning : null);

                return Bind(arg, target, mode, language, ctx, error);
            }

            return Bind(arg, ptype, ctx);
        }

        /// <summary>
        /// An element of the params array <paramref name="p"/> of a library routine (<c>params PhpArray[]</c> of <c>array_merge</c>, <c>array_map</c>, ...):
        /// converted as an argument is (the compiler's <c>CodeGenerator.ConvertsParamsElements</c>), <c>null</c> passes as for the other library parameters (#1238).
        /// At PHP 7, the warning instead of the call (<see cref="TypeErrorSite.IsArrayCheck_Php7"/>).
        /// </summary>
        /// <param name="index">0-based index of the element in the params array.</param>
        /// <param name="indexExpr">The index if it is known only at run time, otherwise <c>null</c>.</param>
        internal static Expression BindParamsElement(Expression arg, ParameterInfo p, Type element, int callsite, Expression ctx, LabelTarget warning, int index, Expression indexExpr = null)
        {
            var method = (MethodBase)p.Member;
            var mode = ConversionCallSite.ModeOf(callsite) == ConversionMode.Strict ? ConversionMode.Strict : ConversionMode.CoerceInternal;
            var language = callsite != 0 ? ConversionCallSite.LanguageOf(callsite) : LanguageVersionOf(method.DeclaringType);

            var site = LanguageLevelExtensions.ArgumentErrorsWarn(language) && element == typeof(PhpArray) && IsArrayCheckRoutine_Php7(method)
                ? TypeErrorSite.ForLibraryArrayArgument_Php7(TypeErrorRoutineName(method), indexExpr != null ? TypeErrorSite.UnknownArgument : PhpParameterNumber(method, p) + index)
                : (TypeErrorSite?)null;

            // PHP 7: the warning instead of the call, in every mode; an index known only at run time gives the number
            var target = new TargetType<Type>(element, allowsNull: true);
            var number = indexExpr != null ? Expression.Add(indexExpr, Expression.Constant(PhpParameterNumber(method, p))) : null;

            return Bind(arg, target, mode, language, ctx, ConversionPlanExpression.ConversionError.For(site, number, warning));
        }

        /// <summary>
        /// Creates expression that converts a value stored to the property <paramref name="member"/> to its <see cref="StoreTarget"/>, as a direct store does
        /// (the compiler's <c>CodeGenerator.EmitConvertToStoreTarget</c>): in the mode of the file of the assignment, as an argument to a user routine;
        /// a union fails with the <c>TypeError</c> of the property. The value of an untyped property is returned as it is.
        /// </summary>
        /// <param name="callsite">Packed <see cref="ConversionCallSite"/> of the store; <c>0</c> for a store by the runtime itself (reflection): coercive, the language version of the property's module.</param>
        internal static Expression BindStore(Expression value, MemberInfo member, int callsite, Expression ctx)
        {
            if (!(StoreTarget(member) is TargetType<Type> target))
            {
                return value;
            }

            var mode = ConversionCallSite.ModeOf(callsite) == ConversionMode.Strict ? ConversionMode.Strict : ConversionMode.Coerce;
            var language = callsite != 0 ? ConversionCallSite.LanguageOf(callsite) : LanguageVersionOf(member.DeclaringType);
            var error = target.Members.Length != 0 ? ConversionPlanExpression.ConversionError.ForProperty(member) : null;

            return Bind(value, target, mode, language, ctx, error);
        }

        /// <summary>
        /// The target of a value stored to a field or a property (the compiler's <c>CodeGenerator.GetFieldTarget</c>): the declared PHP type of a typed PHP property
        /// (<see cref="PhpDeclaredTypeAttribute"/>), the CLR type of a field or a property of a .NET class; <c>null</c> for an untyped property (stored as it is).
        /// </summary>
        internal static TargetType<Type>? StoreTarget(MemberInfo member)
        {
            var type = member is FieldInfo f ? f.FieldType : member is PropertyInfo p ? p.PropertyType : null;

            return type == typeof(PhpValue) ? DeclaredTarget(member.GetCustomAttribute<PhpDeclaredTypeAttribute>(inherit: false)?.TypeName)
                : type != null ? new TargetType<Type>(type, allowsNull: true)
                : (TargetType<Type>?)null;
        }

        /// <summary>
        /// A library routine whose last parameter is <c>params PhpArray[]</c>: PHP 7 checks its array arguments in the body (<see cref="TypeErrorSite.IsArrayCheck_Php7"/>),
        /// as the compiler decides it (<c>CodeGenerator.IsArrayCheckRoutine_Php7</c>).
        /// </summary>
        static bool IsArrayCheckRoutine_Php7(MethodBase method)
        {
            var ps = method.GetParameters();
            return ps.Length != 0 && ps[ps.Length - 1].ParameterType == typeof(PhpArray[]) && ps[ps.Length - 1].IsDefined(typeof(ParamArrayAttribute), false);
        }

        /// <summary>Whether the expression jumps to <paramref name="label"/> (<see cref="BindArgument"/> with a warning label).</summary>
        internal static bool JumpsTo(Expression expr, LabelTarget label) =>
            ExpressionFinder.Find(expr, node => node is GotoExpression jump && jump.Target == label);

        /// <summary>Whether the expression calls a method limited to PHP 7 (<c>[PhpLanguageVersion]</c> up to 7.x), as the PHP 7 argument warnings are.</summary>
        internal static bool HasPhp7Conversion(Expression expr) =>
            ExpressionFinder.Find(expr, node => node is MethodCallExpression call && call.Method.GetCustomAttribute<PhpLanguageVersionAttribute>()?.Max is Version max && LanguageLevelExtensions.ArgumentErrorsWarn(max));

        sealed class ExpressionFinder : ExpressionVisitor
        {
            readonly Func<Expression, bool> _match;
            bool _found;

            ExpressionFinder(Func<Expression, bool> match) { _match = match; }

            /// <summary>Whether <paramref name="expr"/> contains a node that matches.</summary>
            public static bool Find(Expression expr, Func<Expression, bool> match)
            {
                var finder = new ExpressionFinder(match);
                finder.Visit(expr);
                return finder._found;
            }

            public override Expression Visit(Expression node)
            {
                if (_found || node == null)
                {
                    return node;
                }

                _found = _match(node);
                return _found ? node : base.Visit(node);
            }
        }

        /// <summary>
        /// At PHP 7, the argument of a library routine as PHP 7 names it (<c>f() expects parameter 1 to be int, string given</c>), as the compiler names it
        /// (<c>CodeGenerator.GetLibraryArgumentTypeErrorSite_Php7</c>); otherwise <c>null</c>.
        /// </summary>
        internal static TypeErrorSite? ArgumentTypeErrorSite(MethodBase method, ParameterInfo p, Type ptype, Version language)
        {
            if (p.Member == method && !method.IsUserRoutine() && LanguageLevelExtensions.ArgumentErrorsWarn(language) &&
                !p.ParameterType.IsByRef && !p.IsDefined(typeof(ParamArrayAttribute), false) && IsCheckedLibraryKind(RuntimeTypeFacts.Instance.Classify(ptype)))
            {
                return ptype == typeof(PhpArray) && IsArrayCheckRoutine_Php7(method)
                    ? TypeErrorSite.ForLibraryArrayArgument_Php7(TypeErrorRoutineName(method), PhpParameterNumber(method, p))
                    : TypeErrorSite.ForLibraryArgument_Php7(TypeErrorRoutineName(method), PhpParameterNumber(method, p), RuntimeTypeFacts.Instance.PhpTypeName(ptype));
            }

            return null;
        }

        /// <summary>
        /// The <c>TypeError</c> message of the parameter at <paramref name="position"/> of a user routine, or of its return value (<see cref="TypeErrorMessages.ReturnValue"/>),
        /// with <c>{0}</c> for the value's name: <c>f(): Argument #1 ($x) must be of type int, {0} given</c>.
        /// </summary>
        internal static string DeclaredTypeErrorMessage(MethodBase method, int position)
        {
            var routine = TypeErrorRoutineName(method);
            var isReturn = position == TypeErrorMessages.ReturnValue;
            var p = isReturn ? ((MethodInfo)method).ReturnParameter : method.GetParameters()[position];
            var site = isReturn ? TypeErrorSite.ForReturn(routine) : TypeErrorSite.ForArgument(routine, PhpParameterNumber(method, p), p.Name);

            return TypeErrorMessages.For(site, DeclaredTypeName(p));
        }

        /// <summary>The declared PHP type of a parameter or return value as PHP prints it: its <see cref="PhpDeclaredTypeAttribute"/>, or the name of its CLR type.</summary>
        static string DeclaredTypeName(ParameterInfo p) =>
            p.GetCustomAttribute<PhpDeclaredTypeAttribute>(inherit: false)?.TypeName ??
            ConversionResolver<Type, MethodInfo>.TypeErrorName(new TargetType<Type>(p.ParameterType, allowsNull: p.IsNullable()), RuntimeTypeFacts.Instance);

        /// <summary>Library parameters PHP 7 checks with the warning (CodeGenerator.IsCheckedLibraryParameter_Php7).</summary>
        static bool IsCheckedLibraryKind(PhpKind kind) => kind switch
        {
            PhpKind.Boolean or PhpKind.Long or PhpKind.Int32 or PhpKind.Double or PhpKind.String or PhpKind.PhpString or PhpKind.PhpArray => true,
            _ => false,
        };

        /// <summary>The number of the parameter among PHP parameters: implicit parameters (Context, &lt;this&gt;, &lt;static&gt;, &lt;closure&gt;, ...) and the variables of a closure's <c>use()</c> come first.</summary>
        static int PhpParameterNumber(MethodBase method, ParameterInfo p)
        {
            var number = 1;
            foreach (var x in method.GetParameters())
            {
                if (x.Position >= p.Position) break;
                if (!BinderHelpers.IsImplicitParameter(x) && !x.Name.StartsWith("<", StringComparison.Ordinal) && !x.IsDefined(typeof(PhpClosureUseAttribute), false)) number++;
            }

            return number;
        }

        /// <summary>The routine as PHP names it in messages: <c>f</c>, <c>A::m</c>, <c>{closure}</c>; a trait method by the class using the trait (<c>TSelf</c>).</summary>
        static string TypeErrorRoutineName(MethodBase method)
        {
            var type = method.DeclaringType;
            if (type != null && type.IsGenericType && type.IsDefined(typeof(PhpTraitAttribute), false))
            {
                type = type.GetGenericArguments()[0];
            }

            var name = method is ConstructorInfo ? "__construct"
                : method.Name.StartsWith("anonymous@", StringComparison.Ordinal) ? "{closure}" // a lambda (PHP 8.4 adds the file and line, not done)
                : method.Name.Replace('.', '\\'); // namespace separator of a global function

            if (type != null && type.GetCustomAttribute<PhpTypeAttribute>(false) != null)
            {
                return type.GetPhpTypeInfo().Name + "::" + name;
            }

            return name;
        }

        /// <summary>
        /// The declared PHP type of a <see cref="PhpValue"/> parameter from its <see cref="PhpDeclaredTypeAttribute"/>,
        /// or <c>null</c> if there is none or it names a type not checked here (classes, <c>object</c>, <c>mixed</c>, ...);
        /// such parameters keep the callee's own (coercive) check.
        /// </summary>
        internal static TargetType<Type>? DeclaredTarget(ParameterInfo p) => DeclaredTarget(p.GetCustomAttribute<PhpDeclaredTypeAttribute>(inherit: false)?.TypeName);

        /// <summary>A declared PHP type (<see cref="PhpDeclaredTypeAttribute.TypeName"/>) as a target of a <see cref="PhpValue"/>, or <c>null</c> (see <see cref="DeclaredTarget(ParameterInfo)"/>).</summary>
        static TargetType<Type>? DeclaredTarget(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            var allowsNull = false;
            if (name[0] == '?')
            {
                allowsNull = true;
                name = name.Substring(1);
            }

            var members = new List<Type>(2);
            foreach (var member in name.Split('|'))
            {
                switch (member)
                {
                    case "null": allowsNull = true; break;
                    case PhpVariable.TypeNameInt: members.Add(typeof(long)); break;
                    case PhpVariable.TypeNameFloat: members.Add(typeof(double)); break;
                    case PhpVariable.TypeNameString: members.Add(typeof(string)); break;
                    case PhpVariable.TypeNameBool: members.Add(typeof(bool)); break;
                    case PhpArray.PhpTypeName: members.Add(typeof(PhpArray)); break;
                    default: return null;
                }
            }

            return members.Count != 0
                ? new TargetType<Type>(typeof(PhpValue), allowsNull, members.ToArray())
                : (TargetType<Type>?)null;
        }

        static readonly System.Collections.Concurrent.ConcurrentDictionary<Assembly, Version> s_languageVersions = new System.Collections.Concurrent.ConcurrentDictionary<Assembly, Version>();

        /// <summary>
        /// The language version the module declaring <paramref name="type"/> was compiled with, or <c>null</c> (the latest).
        /// </summary>
        internal static Version LanguageVersionOf(Type type)
        {
            if (type == null) return null;

            return s_languageVersions.GetOrAdd(type.Assembly, a => a.GetCustomAttribute<TargetPhpLanguageAttribute>()?.LanguageVersion);
        }

        /// <summary>
        /// Creates expression that converts <paramref name="arg"/> to <paramref name="target"/> in the given mode.
        /// Conversions the shared resolver decides are built from its plan, others by the CLR interop rules below.
        /// </summary>
        /// <param name="error">What a failed conversion of an argument does (<see cref="ConversionPlanExpression.ConversionError.For"/>), or <c>null</c>.</param>
        internal static Expression Bind(Expression arg, TargetType<Type> target, ConversionMode mode, Version language, Expression ctx, ConversionPlanExpression.ConversionError error = null)
        {
            // dereference
            if (arg.Type == Cache.Types.PhpAlias[0] && target.Clr != Cache.Types.PhpAlias[0])
            {
                return Bind(Expression.Property(arg, Cache.PhpAlias.Value), target, mode, language, ctx, error);
            }

            if (arg.Type == Cache.Types.IndirectLocal && target.Clr != Cache.Types.PhpAlias[0])
            {
                // Template: arg.GetValue()
                return Bind(Expression.Call(arg, Cache.IndirectLocal.GetValue), target, mode, language, ctx, error);
            }

            if ((arg.Type != target.Clr || target.Members.Length != 0) && UsesResolver(arg, target, mode))
            {
                var plan = ResolveArgument(arg.Type, target, mode, language, error);
                if (plan.Exists)
                {
                    return ConversionPlanExpression.Build(arg, plan, ctx, error);
                }
            }

            return BindClr(arg, target.Clr, ctx);
        }

        /// <summary>
        /// The plan of the shared resolver for an argument: with <c>Try*</c> conversions that throw <c>TypeError</c> if <paramref name="error"/> is given,
        /// at PHP 7 those that raise the warning instead of the call (<see cref="ConversionResolver{TType, TMethod}.ResolveArgumentWarning_Php7"/>).
        /// </summary>
        static ConversionPlan<Type, MethodInfo> ResolveArgument(Type from, TargetType<Type> target, ConversionMode mode, Version language, ConversionPlanExpression.ConversionError error)
        {
            var facts = RuntimeTypeFacts.Instance;

            if (error?.WarningLabel != null)
            {
                return ConversionResolver<Type, MethodInfo>.ResolveArgumentWarning_Php7(from, target, mode, error.Site.Value.IsArrayCheck_Php7, language, facts);
            }

            var plan = ConversionResolver<Type, MethodInfo>.Resolve(from, target, mode, language, facts);
            if (error == null || error.Property != null || mode == ConversionMode.Cast || !plan.Exists) // a property: conversions keep their own TypeError, a union fails with the property's
            {
                return plan;
            }

            return error.Parameter != null ? ConversionResolver<Type, MethodInfo>.WithDeclaredTypeError(plan, language, facts) : ConversionResolver<Type, MethodInfo>.WithTypeError(plan, language, facts);
        }

        /// <summary>
        /// The PHP cast of <see cref="PhpValue"/> to a scalar <typeparamref name="T"/> (<c>bool</c>, <c>long</c>, <c>double</c>, <c>string</c>)
        /// built from the plan of the shared resolver, or <c>null</c> for other types. Used by <see cref="PhpValueConverter.Cast{T}(PhpValue)"/>.
        /// </summary>
        internal static Func<PhpValue, T> TryCreateCast<T>()
        {
            switch (RuntimeTypeFacts.Instance.Classify(typeof(T)))
            {
                case PhpKind.Boolean:
                case PhpKind.Long:
                case PhpKind.Double:
                case PhpKind.String:
                    var plan = ConversionResolver<Type, MethodInfo>.Resolve(typeof(PhpValue), typeof(T), ConversionMode.Cast, null, RuntimeTypeFacts.Instance);
                    if (plan.Exists && !TakesContext(plan))
                    {
                        var value = Expression.Parameter(typeof(PhpValue), "value");
                        return Expression.Lambda<Func<PhpValue, T>>(ConversionPlanExpression.Build(value, plan, null), value).Compile();
                    }
                    break;
            }

            return null;

            static bool TakesContext(ConversionPlan<Type, MethodInfo> plan) => plan.TakesContext || plan.Steps.Any(TakesContext);
        }

        /// <summary>
        /// Whether the shared resolver decides this conversion; the same rule as the compiler's <c>CodeGenerator.UsesResolver</c>.
        /// </summary>
        static bool UsesResolver(Expression arg, TargetType<Type> to, ConversionMode mode)
        {
            var facts = RuntimeTypeFacts.Instance;
            var fk = facts.Classify(arg.Type);
            var tk = facts.Classify(to.Clr);

            if (fk == PhpKind.Other || tk == PhpKind.Other || fk == PhpKind.Void || tk == PhpKind.Void ||
                fk == PhpKind.Context || tk == PhpKind.Context || tk == PhpKind.PhpAlias || fk == PhpKind.PhpAlias ||
                (fk == PhpKind.Int32 && mode == ConversionMode.Cast)) // casts of CLR int values keep the CLR interop rules
            {
                return false;
            }

            if (tk == PhpKind.PhpNumber)
            {
                // int|float parameters; PhpNumber in operators stays as it is
                return mode != ConversionMode.Cast && fk != PhpKind.PhpNumber;
            }

            if (mode == ConversionMode.Cast)
            {
                // (object)null stays null for the CLR interop rules
                if (fk == PhpKind.PhpNumber || IsNullConstant(arg)) return false;

                // scalar targets; arrays and objects keep the CLR interop rules (they unwrap, a PHP cast would wrap)
                return tk switch
                {
                    PhpKind.Boolean or PhpKind.Long or PhpKind.Double or PhpKind.String or PhpKind.PhpString or PhpKind.PhpValue => true,
                    _ => false,
                };
            }

            return true;
        }

        /// <summary>
        /// Conversions of CLR interop types and the conversions the resolver does not decide.
        /// </summary>
        static Expression BindClr(Expression arg, Type target, Expression ctx)
        {
            if (arg.Type == target)
            {
                return arg;
            }

            // dereference
            if (arg.Type == Cache.Types.PhpAlias[0])
            {
                return Bind(Expression.Property(arg, Cache.PhpAlias.Value), target, ctx);
            }

            // from Nullable<T>
            if (arg.Type.IsNullable_T(out var T))
            {
                // Template: { tmp = arg; tmp.HasValue ? tmp.Value : NULL }, arg evaluated once and kept out of a member access (it may contain a try)
                var tmp = Expression.Variable(arg.Type);
                return Expression.Block(new[] { tmp },
                    Expression.Assign(tmp, arg),
                    Expression.Condition(
                        test: Expression.Property(tmp, "HasValue"),
                        ifTrue: Bind(Expression.Call(tmp, arg.Type.GetMethod("GetValueOrDefault", Array.Empty<Type>())), target, ctx),
                        ifFalse: Bind(Expression.Field(null, Cache.Properties.PhpValue_Null), target, ctx)));
            }

            // from (object)null
            if (IsNullConstant(arg) && !target.IsValueType)
            {
                if (target == Cache.Types.PhpAlias[0])
                {
                    // PhppAlias.Create(PhpValue.Null)
                    return Expression.Call(Cache.PhpAlias.Create_PhpValue, BindToValue(arg));
                }

                // (T)null
                return Expression.Constant(null, target);
            }

            // from IndirectLocal
            if (arg.Type == Cache.Types.IndirectLocal)
            {
                if (target == Cache.Types.PhpAlias[0])
                {
                    // Template: arg.EnsureAlias()
                    return Expression.Call(arg, Cache.IndirectLocal.EnsureAlias);
                }
                else
                {
                    // Template: arg.GetValue()
                    return Bind(Expression.Call(arg, Cache.IndirectLocal.GetValue), target, ctx);
                }
            }

            Debug.Assert(ctx != null, "!ctx");

            //
            if (target == typeof(long)) return BindToLong(arg);
            if (target == typeof(int) || target == typeof(uint) ||
                target == typeof(short) || target == typeof(ushort) ||
                target == typeof(byte) || target == typeof(sbyte) ||
                target == typeof(ulong)) return Expression.Convert(BindToLong(arg), target);
            if (target == typeof(double)) return BindToDouble(arg);
            if (target == typeof(float) || target == typeof(decimal)) return Expression.Convert(BindToDouble(arg), target);  // (float)double
            if (target == typeof(string)) return BindToString(arg, ctx);
            if (target == typeof(char)) return BindToChar(arg, ctx);
            if (target == typeof(bool)) return BindToBool(arg);
            if (target == typeof(PhpNumber)) return BindToNumber(arg);
            if (target == typeof(PhpValue)) return BindToValue(arg);
            if (target == typeof(void)) return BindToVoid(arg);
            if (target == typeof(object)) return BindAsObject(arg);
            //if (target == typeof(stdClass)) return BindAsStdClass(arg);
            if (target == typeof(PhpArray) ||
                target == typeof(IPhpEnumerable) ||
                target == typeof(IPhpArray) ||
                target == typeof(PhpHashtable)) return BindAsArray(arg, target);
            if (target == typeof(IntStringKey)) return BindIntStringKey(arg);
            if (target == typeof(IPhpCallable)) return BindAsCallable(arg);
            if (target == typeof(PhpString)) return BindToPhpString(arg, ctx);
            if (target == typeof(byte[])) return Expression.Call(BindToPhpString(arg, ctx), Cache.PhpString.ToBytes_Context, ctx);
            if (target == typeof(PhpAlias))
            {
                //Debug.Assert(arg.Type.IsByRef && arg.Type == typeof(PhpValue), "Variable should be PhpValue and passed by ref so things will work out!");
                if (arg.Type == typeof(PhpValue)) return Expression.Call(Cache.Operators.EnsureAlias_PhpValueRef, arg);
                return Expression.Call(Cache.PhpAlias.Create_PhpValue, BindToValue(arg));
            }

            if (target.IsByRef)
            {
                // for get value semantic
                // convert to the non-ref type
                target = target.GetElementType();
            }

            // enum
            if (target.IsEnum)
            {
                return Expression.Convert(BindToLong(arg), target);
            }

            // 
            if (target.IsValueType == false)
            {
                if (TryBindAsReferenceType(arg, target, ctx, out var expression))
                {
                    return expression;
                }
            }
            else
            {
                // IntPtr
                if (target == typeof(IntPtr))
                {
                    if (IsNullConstant(arg))
                    {
                        // IntPtr.Zero
                        return Expression.Field(null, typeof(IntPtr), "Zero");
                    }
                    else
                    {
                        // new IntPtr(long)
                        return Expression.New(typeof(IntPtr).GetCtor(Cache.Types.Long), BindToLong(arg));
                    }
                }

                // Nullable<T>
                if (target.IsNullable_T(out T))
                {
                    return BindToNullable(arg, target, T, ctx);
                }

                // DateTime
                if (target == typeof(DateTime))
                {
                    return BindToDateTime(arg, ctx);
                }

                // ReadOnlySpan<char>
                if (target == typeof(ReadOnlySpan<char>))
                {
                    // (ReadOnlySpan<char>)ToPhpString() // implicit operator
                    // TODO: string -> string.AsSpan()
                    return Expression.Convert(BindToPhpString(arg, ctx), target);
                }

                // ReadOnlySpan<PhpValue>
                if (target == typeof(ReadOnlySpan<PhpValue>))
                {
                    // TODO: PhpArray -> ReadOnlySpan<PhpValue>
                    // BindAsArray(arg, PhpArray) AsSpan
                }
            }

            // Template: PhpValueConverter.Cast<T>( PhpValue ) : T
            return Expression.Call(
                Cache.Operators.Cast_PhpValue_T.MakeGenericMethod(target),
                BindToValue(arg)
            );

            //return Expression.Block(
            //    ThrowTypeError($"{arg.Type} -> {target}"),
            //    BindDefault(target)
            //);
        }

        private static bool IsNullConstant(Expression arg)
        {
            if (arg is ConstantExpression c)
            {
                if (ReferenceEquals(c.Value, null))
                {
                    return true;
                }

                if (c.Value is PhpValue phpvalue)
                {
                    return phpvalue.IsNull;
                }
            }

            return false;
        }

        public static MethodInfo FindImplicitOperator(Type t, Type toType)
        {
            foreach (var m in t.GetRuntimeMethods())
            {
                // "public static TO op_Implicit(THIS)"
                if (m.IsPublic && m.IsStatic && m.Name == "op_Implicit" &&
                    m.ReturnParameter.ParameterType == toType)
                {
                    var ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType.IsAssignableFrom(t))
                    {
                        return m;
                    }
                }
            }

            return null;
        }

        static Expression BindToDateTime(Expression arg, Expression ctx)
        {
            var impl = FindImplicitOperator(arg.Type, typeof(DateTime));
            if (impl != null)
            {
                return Expression.Convert(arg, typeof(DateTime), impl);
            }
            else
            {
                // Convert.ToDateTime( PhpValue )
                return Expression.Call(Cache.Operators.ToDateTime_PhpValue, BindToValue(arg));
            }
        }

        static Expression PhpValueIsNullOrFalse(Expression arg)
        {
            // Template: arg.IsNull || arg.IsFalse
            Debug.Assert(arg.Type == typeof(PhpValue));
            return Expression.OrElse(
                Expression.Property(arg, Cache.Properties.PhpValue_IsNull),
                Expression.Property(arg, Cache.Properties.PhpValue_IsFalse));
        }

        static Expression BindToNullable(Expression arg, Type target, Type nullable_t, Expression ctx)
        {
            Debug.Assert(target.IsNullable_T(out var tmp_t) && nullable_t == tmp_t);

            // special cases: constants NULL -> default(Nullable<T>)
            if (IsNullConstant(arg))
            {
                return Expression.Default(target);
            }

            // Template: new Nullable<T>( (T)arg )
            Expression new_nullable;

            try
            {
                new_nullable = Expression.New(target.GetTypeInfo().DeclaredConstructors.Single(), Bind(arg, nullable_t, ctx));
            }
            catch (Exception x) when (x is NotImplementedException || x is NotSupportedException)
            {
                // conversion is not allowed
                new_nullable = Expression.Block(
                    Expression.Throw(Expression.Constant(x)),
                    Expression.Default(target));
            }

            // HasValue: !NULL && !FALSE
            Expression hasValueCheck = null;

            if (nullable_t != typeof(bool))
            {
                if (arg.Type == typeof(bool))
                {
                    // arg === FALSE
                    hasValueCheck = arg;
                }
                else if (arg.Type == typeof(PhpValue))
                {
                    // (bool)arg // implicit bool operator
                    hasValueCheck = Expression.IsFalse(PhpValueIsNullOrFalse(arg));
                }
            }

            if (!arg.Type.IsValueType)
            {
                // !NULL
                hasValueCheck = Expression.ReferenceNotEqual(arg, Expression.Constant(null, arg.Type));
            }

            // new Nullable<T>( Bind(arg, T) )
            if (hasValueCheck != null)
            {
                return Expression.Condition(
                    test: hasValueCheck,
                    ifTrue: new_nullable,
                    ifFalse: Expression.Default(target));
            }
            else
            {
                return new_nullable;
            }
        }

        private static Expression BindToLong(Expression expr)
        {
            var source = expr.Type;

            if (source == typeof(int) || source == typeof(uint) ||
                source == typeof(double) || source == typeof(float))
            {
                // (long)expr
                return Expression.Convert(expr, typeof(long));
            }

            if (source == typeof(PhpNumber)) return Expression.Call(Cache.Operators.ToLong_PhpNumber, expr);
            //TypeError//if (source == typeof(PhpArray)) return Expression.Call(expr, typeof(PhpArray).GetMethod("ToLong", Cache.Types.Empty));
            if (source == typeof(string)) return Expression.Call(Cache.Operators.ToLongOrThrow_String, expr);
            if (source == typeof(PhpString)) return Expression.Call(Cache.PhpString.ToLongOrThrow, expr);
            if (source == typeof(void)) return VoidAsConstant(expr, 0L, typeof(long));
            if (source == typeof(bool)) return Expression.Call(Cache.Operators.ToLong_Boolean, expr);
            if (source == typeof(long)) return expr;    // unreachable

            // TODO: following conversions may fail, we should report it failed and throw TypeError exception

            if (IsNullConstant(expr))
            {
                // TODO: TypeError
            }

            return Expression.Call(Cache.Operators.PhpValue_ToLongOrThrow, BindToValue(expr));
        }

        private static Expression BindToDouble(Expression expr)
        {
            var source = expr.Type;

            if (source == typeof(int) ||
                source == typeof(uint) ||
                source == typeof(long)) return Expression.Convert(expr, typeof(double));
            if (source == typeof(PhpNumber)) return Expression.Call(Cache.Operators.ToDouble_PhpNumber, expr);
            if (source == typeof(PhpArray)) return Expression.Call(Cache.Operators.ToDouble_PhpArray, expr);
            if (source == typeof(string)) return Expression.Call(Cache.Operators.ToDouble_String, expr);
            if (source == typeof(PhpString)) return Expression.Call(expr, Cache.PhpString.ToDouble);
            if (source == typeof(void)) return VoidAsConstant(expr, 0.0, typeof(double));
            if (source == typeof(double)) return expr;
            if (source == typeof(float)) return Expression.Convert(expr, typeof(double));

            if (typeof(Core.IPhpConvertible).IsAssignableFrom(source))
            {
                // IPhpConvertible.ToDouble()
                return Expression.Call(expr, nameof(IPhpConvertible.ToDouble), Array.Empty<Type>());
            }

            if (source.IsValueType)
            {
                // TODO: following conversions may fail, we should report it failed and throw an error
                if (source == typeof(PhpValue)) return Expression.Call(Cache.Operators.ToDouble_PhpValue, expr);

                throw new NotImplementedException($"{source.FullName} -> double");
            }
            else
            {
                if (IsNullConstant(expr))
                {
                    // null -> 0.0
                    return Expression.Constant(0.0);
                }

                return Expression.Call(Cache.Operators.ToDouble_Object, expr);
            }
        }

        public static Expression BindToBool(Expression expr)
        {
            var source = expr.Type;

            if (source == typeof(int)) return Expression.NotEqual(expr, Expression.Constant(0, Cache.Types.Int[0]));    // <int> != 0
            if (source == typeof(uint)) return Expression.NotEqual(expr, Expression.Constant((uint)0, typeof(uint)));    // <uint> != 0
            if (source == typeof(long)) return Expression.NotEqual(expr, Expression.Constant(0L, Cache.Types.Long[0]));    // <long> != 0
            if (source == typeof(PhpNumber)) return Expression.Call(Cache.Operators.ToBoolean_PhpNumber, expr);
            if (source == typeof(PhpArray)) return Expression.Call(Cache.Operators.ToBoolean_PhpArray, expr);
            if (source == typeof(PhpValue)) return Expression.Call(Cache.Operators.ToBoolean_PhpValue, expr);
            if (source == typeof(PhpString)) return Expression.Call(expr, Cache.PhpString.ToBoolean);
            if (source == typeof(void)) return VoidAsConstant(expr, false, typeof(bool));
            if (source == typeof(bool)) return expr;

            if (source.IsValueType)
            {
                if (source == typeof(decimal)) return Expression.NotEqual(expr, Expression.Constant(decimal.Zero));    // <decimal> != 0
            }
            else
            {
                return Expression.Call(Cache.Operators.ToBoolean_Object, expr);
            }

            throw new NotImplementedException($"{source.FullName} -> bool");
        }

        private static Expression BindToString(Expression expr, Expression ctx)
        {
            var source = expr.Type;

            if (source == typeof(int) ||
                source == typeof(uint) ||
                source == typeof(long))
                return Expression.Call(expr, Cache.Object.ToString);

            if (source == typeof(double))
                return Expression.Call(Cache.Operators.ToString_Double, expr);

            if (source == typeof(float))
                return Expression.Call(Cache.Operators.ToString_Double, Expression.Convert(expr, typeof(double)));    // ToString((double)expr)

            if (source == typeof(bool))
                return Expression.Call(Cache.Object.ToString_Bool, expr);

            if (source == typeof(string))
                return expr;

            if (source == typeof(PhpString))
                return Expression.Call(expr, Cache.PhpString.ToString_Context, ctx);

            if (source == typeof(PhpValue))
                return Expression.Call(expr, Cache.Operators.PhpValue_AsString_Context, ctx);

            if (source == typeof(void))
                return VoidAsConstant(expr, null, typeof(string));

            if (source == typeof(PhpNumber))
                return Expression.Call(expr, Cache.Operators.PhpNumber_ToString);

            if (source == typeof(object))
            {
                // NULL
                if (IsNullConstant(expr))
                {
                    // (string)null
                    return Expression.Constant(null, typeof(string));
                }

                // __toString is called by ToString below
            }

            var callToString = Expression.Call(expr, Cache.Object.ToString);
            if (expr.Type.IsValueType)
            {
                // ToString()
                return callToString;
            }
            else
            {
                var nullString = Expression.Constant(null, typeof(string));

                // ?ToString()
                return Expression.Condition(Expression.ReferenceEqual(expr, nullString), nullString, callToString);
            }
        }

        private static Expression BindToChar(Expression expr, Expression ctx)
        {
            var source = expr.Type;

            if (source == typeof(int) ||
                source == typeof(uint) ||
                source == typeof(long) ||
                source == typeof(char) ||
                source == typeof(float) ||
                source == typeof(byte) ||
                source == typeof(double))
            {
                return Expression.Convert(expr, typeof(char));
            }
            else if (source == typeof(string))
            {
                return Expression.Call(new Func<string, char>(Convert.ToChar).Method, expr);
            }
            else if (source == typeof(PhpString) || source == typeof(PhpValue) || source == typeof(PhpNumber))
            {
                // Template: Convert.ToChar( (PhpValue){expr} )
                return Expression.Call(new Func<PhpValue, char>(Convert.ToChar).Method, BindToValue(expr));
            }
            else
            {
                // default(char)
                return Expression.Constant(default(char), typeof(char));
            }
        }

        private static Expression BindToPhpString(Expression expr, Expression ctx)
        {
            var source = expr.Type;

            //
            if (source == typeof(PhpString))
                return expr;

            if (source == typeof(PhpValue))
                return Expression.Call(Cache.Operators.ToPhpString_PhpValue_Context, expr, ctx);    // Convert.ToPhpString(PhpValue, Context)

            if (source == typeof(byte[]))
                return Expression.New(Cache.PhpString.ctor_ByteArray, expr);     // new PhpString(byte[])

            // expr -> string -> PhpString
            return Expression.New(Cache.PhpString.ctor_String, BindToString(expr, ctx));        // new PhpString(string)
        }

        private static Expression BindIntStringKey(Expression expr)
        {
            var source = expr.Type;

            if (source == typeof(int)) return Expression.New(Cache.IntStringKey.ctor_Long, Expression.Convert(expr, Cache.Types.Long[0]));
            if (source == typeof(long)) return Expression.New(Cache.IntStringKey.ctor_Long, expr);
            if (source == typeof(string)) return Expression.New(Cache.IntStringKey.ctor_String, expr);

            // following conversions may throw an exception
            if (source == typeof(PhpValue)) return Expression.Call(expr, Cache.Operators.PhpValue_ToIntStringKey);

            throw new NotImplementedException(source.FullName);
        }

        private static Expression BindToNumber(Expression expr)
        {
            var source = expr.Type;

            //
            if (source == typeof(int) || source == typeof(uint))
            {
                source = typeof(long);
                expr = Expression.Convert(expr, typeof(long));
            }

            //
            if (source == typeof(long)) return Expression.Call(typeof(PhpNumber).GetMethod("Create", Cache.Types.Long), expr);
            if (source == typeof(double)) return Expression.Call(typeof(PhpNumber).GetMethod("Create", Cache.Types.Double), expr);
            if (source == typeof(float)) return Expression.Call(typeof(PhpNumber).GetMethod("Create", Cache.Types.Double), Expression.Convert(expr, typeof(double)));
            if (source == typeof(void)) return VoidAsConstant(expr, PhpNumber.Default, typeof(PhpNumber));
            if (source == typeof(PhpNumber)) return expr;
            if (source == typeof(PhpValue)) return Expression.Convert(expr, typeof(PhpNumber));
            if (source == typeof(string)) return Expression.Call(Cache.Operators.ToPhpNumber_String, expr);

            throw new NotImplementedException(source.FullName);
        }

        /// <summary>
        /// Creates <see cref="PhpValue"/> from given expression.
        /// </summary>
        /// <returns>Expression resulting in <see cref="PhpValue"/>.</returns>
        public static Expression BindToValue(Expression expr)
        {
            // known constants:
            if (expr is ConstantExpression ce)
            {
                if (IsNullConstant(expr))
                {
                    // PhpValue.Null
                    return Expression.Field(null, Cache.Properties.PhpValue_Null);
                }

                if (ce.Value is bool b)
                {
                    return Expression.Field(null, b ? Cache.Properties.PhpValue_True : Cache.Properties.PhpValue_False);
                }
            }

            //

            var source = expr.Type;

            //
            if (source == typeof(PhpValue)) return expr;
            if (source == typeof(bool)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Bool), expr);
            if (source == typeof(int)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Int), expr);
            if (source == typeof(long)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Long), expr);
            if (source == typeof(double)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Double), expr);
            if (source == typeof(float) || source == typeof(decimal)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Double), Expression.Convert(expr, typeof(double)));
            if (source == typeof(string)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.String), expr);
            if (source == typeof(PhpString)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.PhpString), expr);
            if (source == typeof(PhpNumber)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.PhpNumber), expr);
            if (source == typeof(PhpArray)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.PhpArray), expr);
            if (source == typeof(PhpAlias)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.PhpAlias), expr);   // PhpValue.Create(PhpAlias)
            if (source == typeof(IndirectLocal)) return Expression.Call(expr, Cache.IndirectLocal.GetValue);   // IndirectLocal.GetValue()

            if (source.IsValueType)
            {
                if (source == typeof(void)) return VoidAsConstant(expr, PhpValue.Null, Cache.Types.PhpValue);
                if (source == typeof(uint)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.Long), Expression.Convert(expr, typeof(long)));
                if (source == typeof(ulong)) return Expression.Call(typeof(PhpValue).GetMethod("Create", Cache.Types.UInt64), expr);
                if (source == typeof(byte) || source == typeof(sbyte) || source == typeof(short) || source == typeof(ushort)) return BindToValue(Expression.Convert(expr, typeof(int)));

                if (source.IsEnum)
                {
                    // (PhpValue)(int)enum
                    return BindToValue(Expression.Convert(expr, source.GetEnumUnderlyingType()));
                }

                // from Nullable<T>
                if (source.IsNullable_T(out var T))
                {
                    // Template: expr.HasValue ? expr.GetValueOrDefault() : NULL
                    return Expression.Condition(
                        test: Expression.Property(expr, "HasValue"),
                        ifTrue: BindToValue(Expression.Call(expr, expr.Type.GetMethod("GetValueOrDefault", Array.Empty<Type>()))),
                        ifFalse: Expression.Field(null, Cache.Properties.PhpValue_Null));
                }

                // Template: PhpValue.FromStruct<T>( expr )
                return Expression.Call(
                    typeof(PhpValue).GetMethod("FromStruct", BindingFlags.Public | BindingFlags.Static).MakeGenericMethod(source),
                    expr);
            }
            else if (
                source == typeof(IPhpArray) ||
                source == typeof(object) ||
                typeof(ICollection).IsAssignableFrom(source) || // possibly PhpArray
                source == typeof(byte[]) ||
                source == typeof(IPhpConvertible) ||
                source == typeof(IPhpEnumerable))
            {
                // convert dynamically to a PhpValue
                return Expression.Call(typeof(PhpValue).GetMethod("FromClr", Cache.Types.Object), expr);
            }
            else
            {
                // source is a class:
                return Expression.Call(typeof(PhpValue).GetMethod("FromClass", Cache.Types.Object), expr);
            }
        }

        private static Expression BindToClass(Expression expr)
        {
            var source = expr.Type;

            if (source == typeof(PhpValue)) return Expression.Call(expr, Cache.Operators.PhpValue_ToClass);
            if (source == typeof(PhpArray)) return Expression.Call(expr, Cache.Operators.PhpArray_ToClass);
            if (source == typeof(PhpNumber)) return Expression.Call(expr, Cache.Operators.PhpNumber_ToClass);

            if (!source.GetTypeInfo().IsValueType) return expr;

            throw new NotImplementedException(source.FullName);
        }

        /// <summary>
        /// Gets value indicating the type is PHP scalar for sure.
        /// Returns false if it's an object type or <see cref="PhpValue"/>.
        /// </summary>
        static bool IsScalarType(Type type, out string typeName)
        {
            typeName = null;

            if (type.IsValueType == false)
            {
                if (type.IsSubclassOf(typeof(PhpResource))) typeName = PhpResource.PhpTypeName;
                else if (type.IsSubclassOf(typeof(IPhpArray))) typeName = PhpArray.PhpTypeName;
            }
            else
            {
                if (type.IsSubclassOf(typeof(PhpString))) typeName = PhpVariable.TypeNameString;
                else if (type == typeof(int) || type == typeof(long) || type == typeof(PhpNumber)) typeName = PhpVariable.TypeNameInt;
                else if (type == typeof(float) || type == typeof(double) || type == typeof(decimal)) typeName = PhpVariable.TypeNameFloat;
                else if (type == typeof(bool)) typeName = PhpVariable.TypeNameBool;
            }

            return typeName != null;
        }

        static Expression BindAsObject(Expression expr)
        {
            if (IsNullConstant(expr))
            {
                return Expression.Constant(null, typeof(object));
            }

            var source = expr.Type;

            if (IsScalarType(source, out var scalarTypeName))
            {
                // quickly check classes that are not considered as `object` in PHP
                return VoidAsConstant(
                    ThrowTypeError(string.Format(Resources.ErrResources.scalar_used_as_object, scalarTypeName)),
                    null,
                    typeof(object));
            }

            if (source.IsValueType == false)
            {
                // reference type which is not scalar
                return expr;
            }

            // anything else,
            // incl. PhpValue:

            // StrictConvert.ToObject( PhpValue )
            return Expression.Call(Cache.Operators.PhpValue_AsObjectOrThrow, BindToValue(expr));
        }

        /// <summary>
        /// Specialized conversion to a referenced type.
        /// </summary>
        static bool TryBindAsReferenceType(Expression expr, Type target, Expression ctx, out Expression expression)
        {
            Debug.Assert(expr.Type != typeof(PhpAlias));

            if (IsNullConstant(expr))
            {
                expression = Expression.Constant(null, typeof(object));
                return true;
            }

            // to System.Delegate,
            // before dereferencing below
            if (target.IsSubclassOf(typeof(Delegate)))
            {
                // Template: PhpCallableToDelegate<target>.Get( BindAsCallable(expr), Context )
                var callable = BindAsCallable(expr);
                expression = Expression.Call(
                    typeof(PhpCallableToDelegate<>).MakeGenericType(target).GetMethod("Get"),
                    callable, ctx);
                return true;
            }

            //// from PhpValue:
            //if (expr.Type == typeof(PhpValue))
            //{
            //    expr = Expression.Call(expr, Cache.Operators.PhpValue_GetValue);    // dereference
            //    expr = Expression.Property(expr, Cache.Properties.PhpValue_Object); // PhpValue.Object
            //}

            //// to System.Array:
            //if (target.IsArray)
            //{
            //    // Template: expr.ToArray().GetValues()
            //}

            //// just cast:
            //return Expression.Convert(expr, target);

            //
            expression = null;
            return false;
        }

        private static Expression BindAsArray(Expression expr, Type target)
        {
            var source = expr.Type;

            if (source == typeof(PhpArray) || source.IsSubclassOf(target)) return expr;
            if (source == typeof(PhpValue)) return Expression.Call(Cache.Operators.PhpValue_ToArrayOrThrow, expr);
            if (IsNullConstant(expr)) return Expression.Constant(null, typeof(PhpArray));

            throw new NotImplementedException(source.FullName);
        }

        private static Expression BindAsCallable(Expression expr)
        {
            var source = expr.Type;

            if (typeof(IPhpCallable).IsAssignableFrom(source)) return expr;

            return Expression.Call(BindToValue(expr), Cache.Operators.PhpValue_AsCallable_RuntimeTypeHandle_Object, Expression.Default(typeof(RuntimeTypeHandle)), Expression.Default(typeof(object)));    // TODO: call context instead of default()
        }

        private static Expression BindToVoid(Expression expr)
        {
            var source = expr.Type;

            if (source != typeof(void))
            {
                return Expression.Block(typeof(void), expr);
            }
            else
            {
                return expr;
            }
        }

        internal static Expression VoidAsConstant(Expression expr, object value, Type type)
        {
            Debug.Assert(expr.Type == typeof(void));

            // block{ expr; return constant; }

            var constant = Expression.Constant(value, type);

            return Expression.Block(expr, constant);
        }

        public static Expression Bind_ToClr(Expression expr, Expression ctx)
        {
            // see PhpValue.ToClr() semantic

            if (expr.Type == Cache.Types.PhpAlias[0])
            {
                return Bind_ToClr(Expression.Property(expr, Cache.PhpAlias.Value), ctx);
            }

            if (expr.Type == Cache.Types.IndirectLocal)
            {
                // from IndirectLocal
                return Bind_ToClr(Expression.Call(expr, Cache.IndirectLocal.GetValue), ctx);
            }

            if (expr.Type == Cache.Types.PhpString[0])
            {
                return Expression.Call(expr, Cache.PhpString.ToString_Context, ctx);
            }

            if (expr.Type == Cache.Types.PhpValue)
            {
                return Expression.Call(expr, Cache.Operators.PhpValue_ToClr);
            }

            return Expression.Convert(expr, Cache.Types.Object[0]);
        }

        /// <summary>
        /// Expression: throw new TypeError(message);
        /// </summary>
        internal static Expression ThrowTypeError(string message)
        {
            // throw PhpException.TypeError(message)
            return Expression.Throw(
                Expression.Call(Cache.Exceptions.TypeErrorException_String, Expression.Constant(message)));
        }

        #endregion

        #region BindDefault

        public static Expression BindDefault(Type t)
        {
            if (t == typeof(PhpValue)) return Expression.Field(null, Cache.Properties.PhpValue_Null);
            if (t == typeof(PhpNumber)) return Expression.Field(null, Cache.Properties.PhpNumber_Default);

            return Expression.Default(t);
        }

        #endregion

        #region BindCost

        /// <summary>
        /// Creates expression that calculates cost of conversion from <paramref name="arg"/> to type <paramref name="target"/>.
        /// In some cases, returned expression is a constant and can be used in compile time.
        /// </summary>
        /// <param name="arg">Expression to be converted.</param>
        /// <param name="target">Target type.</param>
        /// <returns>Expression calculating the cost of conversion.</returns>
        public static Expression BindCost(Expression arg, Type target)
        {
            Debug.Assert(arg != null && target != null);

            var t = arg.Type;
            if (t == target)
            {
                return Expression.Constant(ConversionCost.Pass);
            }

            if (t == typeof(PhpAlias))
            {
                return BindCost(Expression.Property(arg, Cache.PhpAlias.Value), target); // PhpValue -> target
            }

            if (t == Cache.Types.IndirectLocal)
            {
                return BindCost(Expression.Call(arg, Cache.IndirectLocal.GetValue), target); // PhpValue -> target
            }

            if (target == typeof(PhpValue))
            {
                return Expression.Constant(ConversionCost.PassCostly);
            }

            if (target == typeof(PhpAlias))
            {
                //if (arg.Type.IsByRef && arg.Type == typeof(PhpValue))
                return Expression.Constant(ConversionCost.PassCostly);
                //else
                //    return Expression.Constant(ConversionCost.Warning);
            }

            if (target.IsNullable_T(out var nullable_t))
            {
                if (!t.IsValueType)
                {
                    // object -> Nullable<T> // only NULL is accepted
                    return Expression.Call(typeof(CostOf).GetMethod("ToNullable", Cache.Types.Object), arg);
                }

                if (t == typeof(PhpValue))
                {
                    // value is null|false ? PassCostly : costof(value -> T)
                    return Expression.Condition(
                        PhpValueIsNullOrFalse(arg),
                        Expression.Constant(ConversionCost.PassCostly),
                        BindCost(arg, nullable_t));
                }

                return BindCost(arg, nullable_t);
            }

            if (target.IsEnum)
            {
                target = target.GetEnumUnderlyingType(); // long|int|byte|...
            }

            if (t == typeof(PhpValue)) return BindCostFromValue(arg, target);
            if (t == typeof(double) || t == typeof(float)) return Expression.Constant(BindCostFromDouble(arg, target));
            if (t == typeof(long) || t == typeof(int) || t == typeof(uint)) return Expression.Constant(BindCostFromLong(arg, target));
            if (t == typeof(bool)) return Expression.Constant(BindCostFromBool(arg, target));
            if (t == typeof(PhpNumber)) return BindCostFromNumber(arg, target);
            if (t == typeof(string)) return Expression.Constant(BindCostFromString(arg, target));
            if (t == typeof(PhpString)) return Expression.Constant(BindCostFromPhpString(arg, target));
            if (t == typeof(PhpArray)) return BindCostFromPhpArray(arg, target);

            // other types
            if (target.IsAssignableFrom(t)) return Expression.Constant(ConversionCost.Pass);

            // attempt to cast object:
            if (!t.IsValueType)
            {
                if (typeof(PhpResource).IsAssignableFrom(t)) // resource -> {target}
                {
                    return Expression.Constant(ConversionCost.NoConversion); // if value can be converted, it would be handled above
                }

                // to System.Delegate
                if (target.IsSubclassOf(typeof(Delegate)) && t == typeof(Closure))
                {
                    return Expression.Constant(ConversionCost.ImplicitCast);
                }

                if (ReflectionUtils.IsPhpClassType(target))
                {
                    if (!t.IsInterface && !target.IsInterface && !target.IsAssignableFrom(t) && !t.IsAssignableFrom(target))
                    {
                        // no way
                        return Expression.Constant(ConversionCost.NoConversion);
                    }

                    var toclass_T = typeof(CostOf).GetMethod("ToClass", Cache.Types.Object).MakeGenericMethod(target);
                    return Expression.Call(toclass_T, arg); // CostOf.ToClass<T>(object)
                }

                // object -> string
                if (target == typeof(string) || target == typeof(PhpString))
                {
                    if (t.GetPhpTypeInfo().RuntimeMethods[TypeMethods.MagicMethods.__tostring] != null)
                        return Expression.Constant(ConversionCost.ImplicitCast);

                    return Expression.Constant(ConversionCost.Warning); // conversion to string is always possible /w warning
                }

                // object -> array|bool|resource
                if (target == typeof(PhpArray) ||
                    target == typeof(bool) ||
                    target == typeof(PhpResource))
                {
                    return Expression.Constant(ConversionCost.NoConversion);
                }
            }

            // return Expression.Constant(ConversionCost.AttemptConvert);

            // other objects (a literal null, stdClass, ...) cost what the same value as PhpValue costs
            if (!t.IsValueType)
            {
                return BindCost(BindToValue(arg), target);
            }

            //
            throw new NotImplementedException($"costof({t} -> {target})");
        }

        static Expression BindCostFromValue(Expression arg, Type target)
        {
            // constant cases
            if (target == typeof(PhpValue) ||
                target == typeof(PhpAlias)) return Expression.Constant(ConversionCost.Pass);

            //
            if (target.IsEnum)
            {
                return Expression.Call(typeof(CostOf).GetMethod("ToInt64", arg.Type), arg);
            }

            if (target == typeof(PhpArray) || target == typeof(IPhpArray) || target == typeof(IPhpEnumerable) || target == typeof(PhpHashtable))
            {
                return Expression.Call(typeof(CostOf).GetMethod("ToPhpArray", arg.Type), arg);
            }

            //
            if (target.IsValueType)
            {
                // conversion to a struct?
                
            }
            else
            {
                if (target.IsByRef)
                {
                    // ref T : cost(T) | ConversionCost.Warning
                    // CONSIDER: no warning if PhpValue is passed by ref as well and we implement this in CallBinder {ref PhpValue value; int tmp; foo(ref tmp); value = tmp;}
                    return Expression.Or(
                        BindCostFromValue(arg, target.GetElementType()),
                        Expression.Constant(ConversionCost.Warning),
                        Cache.Operators.Or_ConversionCost_ConversionCost);
                }

                if (ReflectionUtils.IsPhpClassType(target))
                {
                    var toclass_T = typeof(CostOf).GetMethod("ToClass", Cache.Types.PhpValue).MakeGenericMethod(target);
                    return Expression.Call(toclass_T, arg); // CostOf.ToClass<T>(arg)
                }

                // TODO
            }

            // fallback
            if (Cache.TryGetMethod(typeof(CostOf), "To" + target.Name, new[] { arg.Type }, out var method))
            {
                return Expression.Call(method, arg);
            }
            else
            {
                // TODO
                return Expression.Constant(ConversionCost.NoConversion);
            }
        }

        static ConversionCost BindCostFromBool(Expression arg, Type target)
        {
            if (target == typeof(bool)) return (ConversionCost.Pass);

            if (target == typeof(PhpValue)) return (ConversionCost.PassCostly);

            if (target == typeof(double) || target == typeof(float) || target == typeof(decimal) ||
                target == typeof(long) || target == typeof(int) || target == typeof(uint) ||
                target == typeof(string) || target == typeof(PhpString) ||
                target == typeof(PhpNumber)) return (ConversionCost.ImplicitCast);

            //
            return ConversionCost.NoConversion;
        }

        static ConversionCost BindCostFromDouble(Expression arg, Type target)
        {
            if (target == typeof(double) || target == typeof(float) || target == typeof(decimal)) return (ConversionCost.Pass);
            if (target == typeof(PhpNumber)) return (ConversionCost.PassCostly);
            if (target == typeof(long) || target == typeof(int) || target == typeof(uint)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(bool)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(PhpValue)) return (ConversionCost.PassCostly);
            if (target == typeof(string) || target == typeof(PhpString)) return (ConversionCost.ImplicitCast);
            if (target == typeof(PhpArray)) return (ConversionCost.Warning);

            //throw new NotImplementedException($"costof(double -> {target})");
            return ConversionCost.NoConversion;
        }

        static ConversionCost BindCostFromLong(Expression arg, Type target)
        {
            if (target == typeof(int) || target == typeof(long) || target == typeof(uint)) return (ConversionCost.Pass);
            if (target == typeof(ulong)) return ConversionCost.ImplicitCast;
            if (target == typeof(PhpNumber)) return (ConversionCost.PassCostly);
            if (target == typeof(double) || target == typeof(float) || target == typeof(decimal)) return (ConversionCost.ImplicitCast);
            if (target == typeof(bool)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(PhpValue)) return (ConversionCost.PassCostly);
            if (target == typeof(string) || target == typeof(PhpString)) return (ConversionCost.ImplicitCast);
            if (target == typeof(PhpArray)) return (ConversionCost.Warning);
            //if (target == typeof(object) || target == typeof(stdClass)) return ConversionCost.PassCostly;    // TODO: Error when passing to a PHP function

            // TODO: lookup for cast operator

            //throw new NotImplementedException($"costof(long -> {target})");
            return ConversionCost.NoConversion;
        }

        static Expression BindCostFromNumber(Expression arg, Type target)
        {
            if (target == typeof(double) || target == typeof(long) || target == typeof(int) || target == typeof(uint) || target == typeof(float))
            {
                return Expression.Call(typeof(CostOf).GetMethod("To" + target.Name, arg.Type), arg);
            }

            if (target == typeof(PhpNumber)) return Expression.Constant(ConversionCost.Pass);
            if (target == typeof(string)) return Expression.Constant(ConversionCost.ImplicitCast);
            if (target == typeof(bool)) return Expression.Constant(ConversionCost.LoosingPrecision);
            if (target == typeof(decimal)) return Expression.Constant(ConversionCost.ImplicitCast);
            if (target == typeof(PhpValue)) return Expression.Constant(ConversionCost.PassCostly);
            if (target == typeof(PhpArray)) return Expression.Constant(ConversionCost.NoConversion);

            return Expression.Constant(ConversionCost.Warning);
        }

        static ConversionCost BindCostFromString(Expression arg, Type target)
        {
            if (target == typeof(bool)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(long) || target == typeof(uint) || target == typeof(int)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(double) || target == typeof(float) || target == typeof(decimal)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(PhpNumber)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(string)) return (ConversionCost.Pass);
            if (target == typeof(PhpString)) return (ConversionCost.PassCostly);
            if (target == typeof(PhpValue)) return (ConversionCost.PassCostly);
            if (target == typeof(PhpArray)) return (ConversionCost.Warning);
            if (target == typeof(object)) return ConversionCost.PassCostly;    // TODO: Error when passing to a PHP function

            var tinfo = target.GetTypeInfo();

            if (tinfo.IsAssignableFrom(typeof(IPhpCallable).GetTypeInfo())) return (ConversionCost.ImplicitCast); // string -> callable

            return ConversionCost.Error;
        }

        static ConversionCost BindCostFromPhpString(Expression arg, Type target)
        {
            if (target == typeof(bool)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(long) || target == typeof(uint) || target == typeof(int)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(double) || target == typeof(float) || target == typeof(decimal)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(PhpNumber)) return (ConversionCost.LoosingPrecision);
            if (target == typeof(string)) return (ConversionCost.PassCostly);
            if (target == typeof(PhpString)) return (ConversionCost.Pass);
            if (target == typeof(PhpValue)) return (ConversionCost.PassCostly);
            if (target == typeof(PhpArray)) return (ConversionCost.Warning);
            if (target == typeof(object)) return ConversionCost.PassCostly;    // TODO: Error when passing to a PHP function

            var tinfo = target.GetTypeInfo();

            if (tinfo.IsAssignableFrom(typeof(IPhpCallable).GetTypeInfo())) return (ConversionCost.ImplicitCast); // string -> callable

            return ConversionCost.Error;
        }

        static Expression BindCostFromPhpArray(Expression arg, Type target)
        {
            if (target == typeof(PhpArray)) return Expression.Constant(ConversionCost.Pass);
            if (target == typeof(long) || target == typeof(int) || target == typeof(uint)) return Expression.Constant(ConversionCost.LoosingPrecision);
            if (target == typeof(string) || target == typeof(PhpString)) return Expression.Constant(ConversionCost.Warning);
            if (target == typeof(IPhpCallable)) return Expression.Constant(ConversionCost.LoosingPrecision);
            //if (target == typeof(object) || target == typeof(stdClass)) return Expression.Constant(ConversionCost.NoConversion);

            //throw new NotImplementedException($"costof(array -> {target})");
            return Expression.Constant(ConversionCost.NoConversion);
        }

        #endregion
    }

    /// <summary>
    /// Runtime routines that calculates cost of conversion.
    /// </summary>
    public static class CostOf
    {
        /// <summary>
        /// Gets minimal value of given operands.
        /// </summary>
        public static ConversionCost Min(ConversionCost a, ConversionCost b) => (a < b) ? a : b;

        /// <summary>
        /// Gets maximal value of given operands.
        /// </summary>
        public static ConversionCost Max(ConversionCost a, ConversionCost b) => (a > b) ? a : b;

        public static ConversionCost Or(ConversionCost a, ConversionCost b) => a | b;

        #region CostOf

        public static ConversionCost ToInt32(PhpNumber value) => ToInt64(value);

        public static ConversionCost ToInt64(PhpNumber value) => value.IsLong ? ConversionCost.Pass : ConversionCost.LoosingPrecision;

        public static ConversionCost ToDouble(PhpNumber value) => value.IsLong ? ConversionCost.ImplicitCast : ConversionCost.Pass;

        public static ConversionCost ToBoolean(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Boolean:
                    return ConversionCost.Pass;

                case PhpTypeCode.Long:
                case PhpTypeCode.Double:
                case PhpTypeCode.MutableString:
                case PhpTypeCode.String:
                    return ConversionCost.LoosingPrecision;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToSByte(PhpValue value) => ToInt64(value);

        public static ConversionCost ToByte(PhpValue value) => ToInt64(value);

        public static ConversionCost ToInt16(PhpValue value) => ToInt64(value);

        public static ConversionCost ToUInt16(PhpValue value) => ToInt64(value);

        public static ConversionCost ToInt32(PhpValue value) => ToInt64(value);

        public static ConversionCost ToUInt32(PhpValue value) => ToInt64(value);

        public static ConversionCost ToUInt64(PhpValue value) => ToInt64(value);

        public static ConversionCost ToInt64(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                    return ConversionCost.Pass;

                case PhpTypeCode.Boolean:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.Double:
                case PhpTypeCode.MutableString:
                case PhpTypeCode.String:
                    return ConversionCost.LoosingPrecision;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToString(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                case PhpTypeCode.Boolean:
                case PhpTypeCode.Double:
                case PhpTypeCode.Object:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.MutableString:
                    return value.MutableString.ContainsBinaryData ? ConversionCost.LoosingPrecision : ConversionCost.PassCostly;

                case PhpTypeCode.String:
                    return ConversionCost.Pass;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToChar(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.MutableString:
                    return value.MutableStringBlob.Length == 1
                        ? ConversionCost.Pass
                        : value.MutableStringBlob.Length == 0
                            ? ConversionCost.DefaultValue
                            : ConversionCost.LoosingPrecision;

                case PhpTypeCode.String:
                    return value.String.Length == 1
                        ? ConversionCost.Pass
                        : value.String.Length == 0
                            ? ConversionCost.DefaultValue
                            : ConversionCost.LoosingPrecision;

                case PhpTypeCode.Boolean:
                case PhpTypeCode.Double:
                case PhpTypeCode.Object:
                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                case PhpTypeCode.Alias:
                    return ToChar(value.Alias.Value);

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToPhpString(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                case PhpTypeCode.Boolean:
                case PhpTypeCode.Double:
                case PhpTypeCode.Object:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.MutableString:
                    return ConversionCost.Pass;

                case PhpTypeCode.String:
                    return ConversionCost.PassCostly;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToSingle(PhpValue value) => ToDouble(value);

        public static ConversionCost ToDecimal(PhpValue value) => ToDouble(value);

        public static ConversionCost ToDouble(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                case PhpTypeCode.Boolean:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.Double:
                    return ConversionCost.Pass;

                case PhpTypeCode.MutableString:
                case PhpTypeCode.String:
                    return ConversionCost.LoosingPrecision;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToPhpNumber(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                case PhpTypeCode.Double:
                    return ConversionCost.Pass;

                case PhpTypeCode.Boolean:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.MutableString:
                case PhpTypeCode.String:
                    return ConversionCost.LoosingPrecision;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Warning;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToPhpArray(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long:
                case PhpTypeCode.Double:
                case PhpTypeCode.Boolean:
                case PhpTypeCode.MutableString:
                case PhpTypeCode.String:
                    return ConversionCost.Warning; // CONSIDER: NoConversion

                case PhpTypeCode.Null:
                    return ConversionCost.ImplicitCast;

                case PhpTypeCode.PhpArray:
                    return ConversionCost.Pass;

                case PhpTypeCode.Object:
                    if (value.Object is IPhpConvertible)
                    {
                        return ConversionCost.LoosingPrecision;
                    }
                    goto default;

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToDateTime(PhpValue value) => ToClass<DateTime>(value);    // TODO: DateTime from long or string

        public static ConversionCost ToClass<T>(object value)
        {
            if (value == null)
            {
                return ConversionCost.DefaultValue;
            }

            var type = value.GetType();
            if (type == typeof(T))
            {
                return ConversionCost.Pass;
            }
            else if (typeof(T).IsAssignableFrom(type))
            {
                return ConversionCost.PassCostly;
            }
            else
            {
                return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToClass<T>(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Null:
                    return ConversionCost.DefaultValue;

                case PhpTypeCode.Object:
                    return ToClass<T>(value.Object);

                case PhpTypeCode.String:
                    if (typeof(T) == typeof(byte[])) // string -> byte[]
                    {
                        return ConversionCost.PassCostly;
                    }
                    return ConversionCost.NoConversion;
                case PhpTypeCode.MutableString:
                    if (typeof(T) == typeof(byte[])) // MutableString -> byte[]
                    {
                        return value.MutableString.ContainsBinaryData ? ConversionCost.Pass : ConversionCost.PassCostly;
                    }
                    return ConversionCost.NoConversion;

                case PhpTypeCode.Alias:
                    return ToClass<T>(value.Alias.Value);

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToIPhpCallable(object value)
        {
            return (value is IPhpCallable) ? ConversionCost.Pass : ConversionCost.NoConversion;
        }

        public static ConversionCost ToIPhpCallable(PhpValue value)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.String:
                case PhpTypeCode.MutableString:
                case PhpTypeCode.PhpArray:
                    return ConversionCost.LoosingPrecision;

                case PhpTypeCode.Object:
                    return ToIPhpCallable(value.Object);

                case PhpTypeCode.Alias:
                    return ToIPhpCallable(value.Alias.Value);

                default:
                    return ConversionCost.NoConversion;
            }
        }

        public static ConversionCost ToIntPtr(PhpValue value)
        {
            // TODO: once we'll be able to store structs
            return ConversionCost.NoConversion;
        }

        public static ConversionCost ToNullable(object obj)
        {
            return obj == null ? ConversionCost.PassCostly : ConversionCost.NoConversion;
        }

        #endregion
    }
}
