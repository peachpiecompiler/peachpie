#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

// Shared by the compiler (over TypeSymbol/MethodSymbol) and the runtime (over System.Type/MethodInfo).
// The file is linked into Peachpie.Runtime; it must not use Roslyn or reflection types.

namespace Pchp.CodeAnalysis.Semantics
{
    /// <summary>
    /// How a value is converted, decided by the place of the conversion.
    /// </summary>
    internal enum ConversionMode
    {
        /// <summary>PHP cast, as in <c>(int)$x</c>, and conversions inside operators and language constructs. Does not throw <c>TypeError</c> for scalars.</summary>
        Cast,

        /// <summary>Coercive typing mode: typed parameters, return values of user routines (no <c>strict_types</c>). May throw <c>TypeError</c>.</summary>
        Coerce,

        /// <summary>Coercive typing mode for a parameter of a library routine: like <see cref="Coerce"/>, but <c>null</c> converts to a scalar silently (PHP 8.1+ deprecates it).</summary>
        CoerceInternal,

        /// <summary><c>declare(strict_types=1)</c>: only the declared type, or <c>int</c> widened to <c>float</c>.</summary>
        Strict,
    }

    /// <summary>
    /// The conversion information of a call site, packed into one <see cref="int"/> constant the compiler passes to the runtime binders
    /// (<c>BinderFactory</c>): the caller's typing mode and the language version of the calling module.
    /// <c>0</c> means none is known (calls made by the runtime itself); the callee's module version is used then.
    /// </summary>
    internal static class ConversionCallSite
    {
        // bits 0-3: ConversionMode + 1 (0 = not specified), bits 8-15: minor version, bits 16-23: major version (0 = not specified)

        public static int Pack(ConversionMode mode, Version? language)
        {
            var packed = (int)mode + 1;
            if (language != null)
            {
                packed |= (Math.Min(Math.Max(language.Minor, 0), 0xff) << 8) | (Math.Min(language.Major, 0xff) << 16);
            }
            return packed;
        }

        /// <summary>The caller's mode, or <c>null</c> if not specified.</summary>
        public static ConversionMode? ModeOf(int packed) => (packed & 0xf) == 0 ? null : (ConversionMode)((packed & 0xf) - 1);

        /// <summary>The calling module's language version, or <c>null</c> if not specified.</summary>
        public static Version? LanguageOf(int packed) => (packed >> 16) == 0 ? null : new Version((packed >> 16) & 0xff, (packed >> 8) & 0xff);
    }

    /// <summary>
    /// What a CLR type represents for PHP conversions.
    /// </summary>
    internal enum PhpKind
    {
        /// <summary>Anything the resolver does not handle (CLR interop types, other numerics, delegates, ...).</summary>
        Other,
        Void,
        Boolean,
        Long,
        /// <summary>CLR <c>int</c>, a parameter type of library functions: PHP <c>int</c>, converted as <see cref="Long"/> and narrowed.</summary>
        Int32,
        Double,
        String,
        PhpString,
        PhpNumber,
        PhpValue,
        PhpAlias,
        PhpArray,
        /// <summary><see cref="System.Object"/>, PHP <c>object</c>.</summary>
        Object,
        /// <summary>A class or interface type, PHP or CLR.</summary>
        Class,
        Resource,
        /// <summary><c>Pchp.Core.Context</c>, an implicit parameter of conversion methods.</summary>
        Context,
        /// <summary>The <c>null</c> value; no type is classified so, used in <see cref="ConversionPlan{TType, TMethod}.PassKinds"/>.</summary>
        Null,
    }

    internal enum PlanKind
    {
        /// <summary>No conversion exists; the caller reports an error or uses another way.</summary>
        None,
        /// <summary>Nothing to emit.</summary>
        Identity,
        /// <summary>IL numeric conversion (<c>conv.r8</c>, <c>conv.i8</c>): widening only.</summary>
        NumericIL,
        /// <summary>Reference conversion that cannot fail (upcast).</summary>
        ReferenceCast,
        /// <summary>Call of <see cref="ConversionPlan{TType, TMethod}.Method"/> with the value (and <c>Context</c> when <see cref="ConversionPlan{TType, TMethod}.TakesContext"/>).</summary>
        Call,
        /// <summary><see cref="ConversionPlan{TType, TMethod}.Steps"/> one after another.</summary>
        Sequence,
        /// <summary>
        /// <c>null</c> stays <c>null</c> (the default value of the target), anything else goes through <c>Steps[0]</c>.
        /// </summary>
        NullCheck,
        /// <summary>
        /// Declared type on a <c>PhpValue</c>: a value whose type code is one of <see cref="ConversionPlan{TType, TMethod}.PassKinds"/>
        /// already has a declared type and stays as it is (PHP leaves it unchanged in every mode, with no message);
        /// anything else goes through <c>Steps[0]</c>. An alias never passes.
        /// </summary>
        TypeCheck,
        /// <summary>
        /// Union type on a <c>PhpValue</c>. Each step is a <c>Try*</c> call (<c>bool Try(PhpValue value, [Context,] out T result)</c>);
        /// the first that succeeds gives the result (converted back to <c>PhpValue</c> by <c>Steps[i].Steps[0]</c>).
        /// When none succeeds, <see cref="ConversionPlan{TType, TMethod}.Method"/> (<c>Exception DeclaredTypeError(PhpValue, string)</c>) is called
        /// with the value (as <c>PhpValue</c>) and the message, and its result thrown. The message is the emitter's: the routine, argument and type
        /// (<see cref="TypeErrorMessages"/>), or <see cref="TypeErrorMessages.Plain"/> with <see cref="ConversionPlan{TType, TMethod}.TypeName"/>.
        /// Also the form <see cref="ConversionResolver{TType, TMethod}.WithTypeError"/> gives a single conversion that may fail
        /// (one <c>Try*</c> step, from and to any type).
        /// </summary>
        UnionDispatch,
        /// <summary>
        /// PHP 7, an argument of a library routine (<see cref="ConversionResolver{TType, TMethod}.ResolveArgumentWarning_Php7"/>):
        /// <see cref="ConversionPlan{TType, TMethod}.Method"/> (<c>bool TryXOrWarn(PhpValue value, Context ctx, int argument, string routine, out T result)</c>)
        /// converts the value, or raises the warning and gives <c>false</c>; then the routine is not called and the call gives <c>NULL</c>.
        /// The emitter passes the argument number and the routine name.
        /// </summary>
        ArgumentWarning,
        /// <summary>
        /// A parameter or the return value of a user routine (<see cref="ConversionResolver{TType, TMethod}.WithDeclaredTypeError"/>):
        /// <see cref="ConversionPlan{TType, TMethod}.Method"/> (<c>T XOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter)</c>)
        /// converts the value, or throws <c>TypeError</c> worded by the runtime from the routine's metadata.
        /// The emitter passes the routine, its declaring type and the CLR position of the parameter (<see cref="TypeErrorMessages.ReturnValue"/>).
        /// </summary>
        ThrowingCall,
    }

    /// <summary>
    /// How good a conversion is. For overload ranking (stage 5); no numeric costs.
    /// </summary>
    internal enum ConversionRank { Identity, Lossless, Coercive, Cast, None }

    /// <summary>
    /// A conversion method or operator, as seen by the resolver.
    /// </summary>
    internal sealed class ConversionMethod<TType, TMethod>
        where TType : class
        where TMethod : class
    {
        public TMethod Method { get; }
        public string Name { get; }
        /// <summary>The converted value type: the return type, or the type of the <c>out</c> parameter of a <c>Try*</c> method.</summary>
        public TType ResultType { get; }
        /// <summary>Type of the value parameter. A generic parameter is represented by the facts as it likes; see <see cref="IsGenericDefinition"/>.</summary>
        public TType ParameterType { get; }
        public bool TakesContext { get; }
        /// <summary><c>bool TryX(value, [ctx,] out T)</c>.</summary>
        public bool IsTry { get; }
        /// <summary>Generic method definition with one type argument, which is the result type (<c>CoerceToClass&lt;T&gt;</c>).</summary>
        public bool IsGenericDefinition { get; }
        /// <summary>From <c>[PhpLanguageVersion(Min, Max)]</c>; <c>null</c> means no bound.</summary>
        public Version? MinVersion { get; }
        public Version? MaxVersion { get; }

        /// <summary>Number of parameters after the value (and <c>Context</c>), other than the <c>out</c> result. Conversions have none.</summary>
        public int ExtraParameters { get; }

        public ConversionMethod(TMethod method, string name, TType resultType, TType parameterType, bool takesContext, bool isTry, bool isGenericDefinition, Version? minVersion, Version? maxVersion, int extraParameters = 0)
        {
            ExtraParameters = extraParameters;
            Method = method;
            Name = name;
            ResultType = resultType;
            ParameterType = parameterType;
            TakesContext = takesContext;
            IsTry = isTry;
            IsGenericDefinition = isGenericDefinition;
            MinVersion = minVersion;
            MaxVersion = maxVersion;
        }

        public bool IsOperator => Name == OpImplicit || Name == OpExplicit;

        internal const string OpImplicit = "op_Implicit";
        internal const string OpExplicit = "op_Explicit";

        /// <summary>
        /// Whether the method implements the given language version. No version means the latest one: only methods without an upper bound apply.
        /// </summary>
        public bool AppliesTo(Version? language)
        {
            if (language == null)
            {
                return MaxVersion == null;
            }

            // compared as major.minor ("7.4.33" is "7.4")
            var v = new Version(language.Major, Math.Max(language.Minor, 0));
            return (MinVersion == null || v >= MinVersion) && (MaxVersion == null || v <= MaxVersion);
        }

        public override string ToString() => Name;
    }

    /// <summary>
    /// What the resolver needs to know about types; implemented over symbols by the compiler and over <see cref="Type"/> by the runtime.
    /// </summary>
    internal interface ITypeFacts<TType, TMethod>
        where TType : class
        where TMethod : class
    {
        PhpKind Classify(TType type);

        /// <summary>Reference conversion that cannot fail (same type, base class, interface).</summary>
        bool IsAssignableTo(TType from, TType to);

        /// <summary>Whether <paramref name="type"/> is a reference type (can be <c>null</c>).</summary>
        bool IsReferenceType(TType type);

        /// <summary><c>Pchp.Core.PhpValue</c>.</summary>
        TType PhpValue { get; }

        /// <summary>CLR <c>long</c>.</summary>
        TType Long { get; }

        /// <summary>Public static methods of <c>Pchp.Core.Conversions</c>.</summary>
        IReadOnlyList<ConversionMethod<TType, TMethod>> ConversionMethods { get; }

        /// <summary>Public conversion operators (<c>op_Implicit</c>, <c>op_Explicit</c>) declared on <paramref name="type"/>.</summary>
        IReadOnlyList<ConversionMethod<TType, TMethod>> Operators(TType type);

        /// <summary>Constructs a generic method definition with the given type argument.</summary>
        TMethod MakeGeneric(TMethod definition, TType typeArgument);

        /// <summary>PHP name of the type for <c>TypeError</c> messages.</summary>
        string PhpTypeName(TType type);

        /// <summary>Name of the method (of a constructed generic method, the name of its definition).</summary>
        string MethodName(TMethod method);
    }

    /// <summary>
    /// Where a value is converted to a declared type, for the <c>TypeError</c> message: an argument of a routine, or its return value.
    /// </summary>
    internal readonly struct TypeErrorSite
    {
        /// <summary>The routine as PHP names it in messages: <c>f</c>, <c>A::m</c>, <c>{closure}</c>.</summary>
        public string Routine { get; }

        /// <summary>1-based number of the argument, <c>0</c> for the return value.</summary>
        public int Argument { get; }

        /// <summary>Name of the parameter (without <c>$</c>), or <c>null</c>.</summary>
        public string? Parameter { get; }

        /// <summary>The declared type as PHP prints it, if the conversion target does not tell it (a copy of a parameter); otherwise <c>null</c>.</summary>
        public string? TypeName { get; }

        /// <summary>
        /// An argument of a library routine at PHP 7: the message is PHP 7's (<c>f() expects parameter 1 to be int, string given</c>),
        /// with <see cref="TypeName"/>, and a failed coercive conversion raises <c>E_WARNING</c> instead of the routine call (except constructors).
        /// </summary>
        public bool IsLibraryArgument_Php7 { get; }

        /// <summary>
        /// PHP 7 checks the array arguments of a library routine with a variadic array parameter (<c>array_merge</c>, <c>array_map</c>, <c>array_diff</c>, ...)
        /// in the routine's body: <c>f(): Expected parameter 2 to be an array, string given</c>. Implies <see cref="IsLibraryArgument_Php7"/>.
        /// </summary>
        public bool IsArrayCheck_Php7 { get; }

        /// <summary>
        /// At PHP 7, a failed conversion in <paramref name="mode"/> raises the warning instead of the routine call, not <c>TypeError</c>:
        /// an argument checked in parameter parsing only in coercive mode, an array checked in the body (<see cref="IsArrayCheck_Php7"/>) in every mode,
        /// since <c>strict_types</c> does not apply to the body (#1313).
        /// </summary>
        public bool RaisesArgumentWarning_Php7(ConversionMode mode) => IsArrayCheck_Php7 || (IsLibraryArgument_Php7 && mode == ConversionMode.CoerceInternal);

        /// <summary><see cref="Argument"/> of an element of a variadic parameter whose position is known only at run time;
        /// the caller passes the number to the runtime, which words the PHP 7 warning (<c>Conversions.TryCoerceToPhpArrayOrWarnInBody</c>).</summary>
        public const int UnknownArgument = -1;

        TypeErrorSite(string routine, int argument, string? parameter, string? typeName, bool php7 = false, bool arrayCheck = false)
        {
            Routine = routine;
            Argument = argument;
            Parameter = parameter;
            TypeName = typeName;
            IsLibraryArgument_Php7 = php7;
            IsArrayCheck_Php7 = arrayCheck;
        }

        public static TypeErrorSite ForArgument(string routine, int number, string? parameter) => new TypeErrorSite(routine, number, parameter, null);

        /// <summary>An argument of a library routine at PHP 7 (<see cref="IsLibraryArgument_Php7"/>); <paramref name="typeName"/> is the parameter's type as PHP 7 names it.</summary>
        public static TypeErrorSite ForLibraryArgument_Php7(string routine, int number, string typeName) => new TypeErrorSite(routine, number, null, typeName, php7: true);

        /// <summary>An array argument of a library routine at PHP 7 checked as <see cref="IsArrayCheck_Php7"/>; <paramref name="number"/> may be <see cref="UnknownArgument"/>.</summary>
        public static TypeErrorSite ForLibraryArrayArgument_Php7(string routine, int number) => new TypeErrorSite(routine, number, null, "array", php7: true, arrayCheck: true);

        public static TypeErrorSite ForReturn(string routine) => new TypeErrorSite(routine, 0, null, null);

        public bool IsReturn => Argument == 0;
    }

    /// <summary>
    /// <c>TypeError</c> messages of declared types, as PHP 8 words them (<c>zend_verify_arg_error</c>, <c>zend_verify_return_error</c>),
    /// with <c>{0}</c> for the value's name, which <c>Conversions.DeclaredTypeError</c> fills in when the conversion fails.
    /// PHP adds <c>", called in FILE on line N"</c> to an argument of a user routine called from user code; that is left out (the callee does not know its caller).
    /// </summary>
    internal static class TypeErrorMessages
    {
        /// <summary>The position passed for the return value of a routine (<see cref="PlanKind.ThrowingCall"/>), as <c>ParameterInfo.Position</c> of the return parameter.</summary>
        public const int ReturnValue = -1;

        /// <summary><c>must be of type int, {0} given</c>: no routine known.</summary>
        public static string Plain(string typeName) => "must be of type " + typeName + ", {0} given";

        /// <summary><c>f(): Argument #1 ($x) must be of type int, {0} given</c>, or <c>f(): Return value must be of type int, {0} returned</c>.</summary>
        public static string For(TypeErrorSite site, string typeName) =>
            site.IsLibraryArgument_Php7 ? Php7(site) : site.IsReturn
            ? site.Routine + "(): Return value must be of type " + typeName + ", {0} returned"
            : site.Routine + "(): Argument #" + site.Argument.ToString(System.Globalization.CultureInfo.InvariantCulture) + (site.Parameter != null ? " ($" + site.Parameter + ")" : "") + " must be of type " + typeName + ", {0} given";

        /// <summary>PHP 7 <c>f() expects parameter 1 to be int, {1} given</c> (<c>zend_wrong_parameter_type_error</c>), <c>{1}</c> for the value's PHP 7 type name;
        /// <c>f(): Expected parameter 1 to be an array, {1} given</c> for <see cref="TypeErrorSite.IsArrayCheck_Php7"/>.</summary>
        static string Php7(TypeErrorSite site) => site.IsArrayCheck_Php7
            ? site.Routine + "(): Expected parameter " + Number(site) + " to be an array, {1} given"
            : site.Routine + "() expects parameter " + Number(site) + " to be " + site.TypeName + ", {1} given";

        static string Number(TypeErrorSite site) => site.Argument.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The PHP declared type a value is converted to.
    /// </summary>
    internal readonly struct TargetType<TType> where TType : class
    {
        /// <summary>CLR type of the parameter, return value or local.</summary>
        public TType Clr { get; }

        /// <summary><c>null</c> is a valid value (<c>?T</c>, <c>T|null</c>, a default value of <c>null</c>, or a library parameter without <c>[NotNull]</c>).</summary>
        public bool AllowsNull { get; }

        /// <summary>
        /// The PHP types when <see cref="Clr"/> is <c>PhpValue</c> and the PHP type is narrower (<c>?int</c>, <c>int|string</c>).
        /// Empty otherwise.
        /// </summary>
        public TType[] Members { get; }

        public TargetType(TType clr, bool allowsNull, TType[]? members = null)
        {
            Clr = clr;
            AllowsNull = allowsNull;
            Members = members ?? Array.Empty<TType>();
        }

        public static implicit operator TargetType<TType>(TType clr) => new TargetType<TType>(clr, allowsNull: true);
    }

    internal sealed class ConversionPlan<TType, TMethod>
        where TType : class
        where TMethod : class
    {
        public PlanKind Kind { get; }
        public ConversionRank Rank { get; }
        public TType From { get; }
        public TType To { get; }
        public TMethod? Method { get; }
        public bool TakesContext { get; }
        public ConversionPlan<TType, TMethod>[] Steps { get; }
        /// <summary>PHP type name for <see cref="PlanKind.UnionDispatch"/> errors.</summary>
        public string? TypeName { get; }
        /// <summary>The kinds of values <see cref="PlanKind.TypeCheck"/> passes unchanged.</summary>
        public PhpKind[] PassKinds { get; }

        public ConversionPlan(PlanKind kind, ConversionRank rank, TType from, TType to, TMethod? method = null, bool takesContext = false, ConversionPlan<TType, TMethod>[]? steps = null, string? typeName = null, PhpKind[]? passKinds = null)
        {
            PassKinds = passKinds ?? Array.Empty<PhpKind>();
            Kind = kind;
            Rank = rank;
            From = from;
            To = to;
            Method = method;
            TakesContext = takesContext;
            Steps = steps ?? Array.Empty<ConversionPlan<TType, TMethod>>();
            TypeName = typeName;
        }

        public bool Exists => Kind != PlanKind.None;

        public override string ToString() => Kind switch
        {
            PlanKind.Call => $"{Kind}({Method})",
            PlanKind.None or PlanKind.Identity or PlanKind.NumericIL or PlanKind.ReferenceCast => Kind.ToString(),
            PlanKind.TypeCheck => $"{Kind}({string.Join(", ", PassKinds)})[{string.Join(", ", (IEnumerable<ConversionPlan<TType, TMethod>>)Steps)}]",
            _ => $"{Kind}[{string.Join(", ", (IEnumerable<ConversionPlan<TType, TMethod>>)Steps)}]",
        };
    }

    /// <summary>
    /// Thrown when two conversion methods match a conversion equally well. This is an error in the set of conversion methods, never tie-broken.
    /// </summary>
    internal sealed class AmbiguousConversionException : InvalidOperationException
    {
        public AmbiguousConversionException(string message) : base(message) { }
    }

    /// <summary>
    /// Finds how a value of one type is converted to a target type in a given mode.
    /// The rules, in order:
    /// 1. identity, reference upcast, <c>long -> double</c> widening;
    /// 2. a target that allows <c>null</c>: <see cref="PlanKind.NullCheck"/> around the plan for a non-null value;
    /// 3. union and nullable targets on a <c>PhpValue</c>: see <see cref="PlanKind.UnionDispatch"/>;
    /// 4. class targets: <c>{prefix}Class&lt;T&gt;</c> (not in <see cref="ConversionMode.Cast"/>);
    /// 5. a method by rule: <c>op_Implicit</c> on the source or target type; in <see cref="ConversionMode.Cast"/> then <c>op_Explicit</c>;
    ///    then a method of <c>Pchp.Core.Conversions</c> named by the mode prefix (<c>CastTo</c>, <c>CoerceTo</c>, <c>CoerceInternalTo</c> then <c>CoerceTo</c>, <c>StrictTo</c>),
    ///    returning the target type and taking the source type (exactly, then as a reference upcast), optionally followed by <c>Context</c>;
    /// 6. otherwise, once: the source to <c>PhpValue</c> (an implicit operator), then the rules above from <c>PhpValue</c>.
    /// Two methods matching in the same step make an <see cref="AmbiguousConversionException"/>.
    /// </summary>
    internal static class ConversionResolver<TType, TMethod>
        where TType : class
        where TMethod : class
    {
        static readonly EqualityComparer<TType> s_eq = EqualityComparer<TType>.Default;

        public static ConversionPlan<TType, TMethod> Resolve(TType from, TargetType<TType> to, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            if (facts.Classify(from) == PhpKind.Int32 && !s_eq.Equals(from, to.Clr))
            {
                return WidenedInt32(from, Resolve(facts.Long, to, mode, language, facts), facts);
            }

            if (to.Members.Length != 0)
            {
                return ResolveDeclared(from, to, mode, language, facts);
            }

            return ResolveSingle(from, to.Clr, to.AllowsNull, mode, language, facts);
        }

        /// <summary>
        /// A CLR <c>int</c> (a library's return value) is a PHP <c>int</c>: <c>conv.i8</c>, then the plan from <c>long</c>.
        /// </summary>
        static ConversionPlan<TType, TMethod> WidenedInt32(TType from, ConversionPlan<TType, TMethod> fromlong, ITypeFacts<TType, TMethod> facts)
        {
            if (!fromlong.Exists) return None(from, fromlong.To);

            var widen = new ConversionPlan<TType, TMethod>(PlanKind.NumericIL, ConversionRank.Lossless, from, facts.Long);
            return fromlong.Kind == PlanKind.Identity
                ? widen
                : new ConversionPlan<TType, TMethod>(PlanKind.Sequence, fromlong.Rank, from, fromlong.To, steps: new[] { widen, fromlong });
        }

        static ConversionPlan<TType, TMethod> None(TType from, TType to) => new ConversionPlan<TType, TMethod>(PlanKind.None, ConversionRank.None, from, to);

        static ConversionRank CallRank(ConversionMode mode) => mode == ConversionMode.Cast ? ConversionRank.Cast : ConversionRank.Coercive;

        static ConversionPlan<TType, TMethod> ResolveSingle(TType from, TType to, bool allowsNull, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            if (s_eq.Equals(from, to))
            {
                return new ConversionPlan<TType, TMethod>(PlanKind.Identity, ConversionRank.Identity, from, to);
            }

            var fk = facts.Classify(from);
            var tk = facts.Classify(to);

            if (fk == PhpKind.Other || tk == PhpKind.Other || fk == PhpKind.Void || tk == PhpKind.Void || fk == PhpKind.Context || tk == PhpKind.Context ||
                fk == PhpKind.Int32)
            {
                return None(from, to);
            }

            if (tk == PhpKind.Int32)
            {
                // the conversion to long, then conv.i4; a value out of the int range wraps, as the CLR interop conversion did
                var tolong = ResolveSingle(from, facts.Long, false, mode, language, facts);
                if (!tolong.Exists) return None(from, to);

                var narrow = new ConversionPlan<TType, TMethod>(PlanKind.NumericIL, tolong.Kind == PlanKind.Identity ? CallRank(mode) : tolong.Rank, facts.Long, to);
                return tolong.Kind == PlanKind.Identity
                    ? narrow
                    : new ConversionPlan<TType, TMethod>(PlanKind.Sequence, tolong.Rank, from, to, steps: new[] { tolong, narrow });
            }

            // 1. reference upcast; (PHP) string, array, alias, resource are not objects
            if (facts.IsReferenceType(from) && facts.IsReferenceType(to) && facts.IsAssignableTo(from, to) &&
                !(tk == PhpKind.Object && (fk == PhpKind.String || fk == PhpKind.PhpArray || fk == PhpKind.Resource || fk == PhpKind.PhpAlias)))
            {
                return new ConversionPlan<TType, TMethod>(PlanKind.ReferenceCast, ConversionRank.Lossless, from, to);
            }

            // 1. widening
            if ((fk == PhpKind.Long && tk == PhpKind.Double) ||
                (fk == PhpKind.Boolean && (tk == PhpKind.Long || tk == PhpKind.Double) && mode != ConversionMode.Strict))
            {
                return new ConversionPlan<TType, TMethod>(PlanKind.NumericIL, fk == PhpKind.Long ? ConversionRank.Lossless : CallRank(mode), from, to);
            }

            var plan = ResolveNonNull(from, fk, to, tk, mode, language, facts);

            // 2. null stays null
            if (plan.Exists && allowsNull && facts.IsReferenceType(to) && mode != ConversionMode.Cast &&
                (fk == PhpKind.PhpValue || fk == PhpKind.PhpAlias || facts.IsReferenceType(from)) &&
                plan.Kind != PlanKind.ReferenceCast)
            {
                return new ConversionPlan<TType, TMethod>(PlanKind.NullCheck, plan.Rank, from, to, steps: new[] { plan });
            }

            return plan;
        }

        static ConversionPlan<TType, TMethod> ResolveNonNull(TType from, PhpKind fk, TType to, PhpKind tk, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            // 4. class types
            if (tk == PhpKind.Class && mode != ConversionMode.Cast)
            {
                if (fk != PhpKind.PhpValue)
                {
                    return ViaPhpValue(from, fk, to, tk, mode, language, facts);
                }

                foreach (var prefix in Prefixes(mode))
                {
                    var def = FindUnique(facts.ConversionMethods, m => m.IsGenericDefinition && !m.IsTry && m.ExtraParameters == 0 && NameIs(m.Name, prefix + "Class") && s_eq.Equals(m.ParameterType, from) && m.AppliesTo(language), from, to);
                    if (def != null)
                    {
                        return new ConversionPlan<TType, TMethod>(PlanKind.Call, CallRank(mode), from, to, facts.MakeGeneric(def.Method, to), def.TakesContext);
                    }
                }

                return None(from, to);
            }

            // 5. operators and methods
            var found = FindMethod(from, to, mode, language, facts);
            if (found != null)
            {
                var rank = found.Name == ConversionMethod<TType, TMethod>.OpImplicit ? ConversionRank.Lossless : CallRank(mode);
                return new ConversionPlan<TType, TMethod>(PlanKind.Call, rank, from, to, found.Method, found.TakesContext);
            }

            // 6. via PhpValue
            if (fk != PhpKind.PhpValue)
            {
                return ViaPhpValue(from, fk, to, tk, mode, language, facts);
            }

            return None(from, to);
        }

        static ConversionPlan<TType, TMethod> ViaPhpValue(TType from, PhpKind fk, TType to, PhpKind tk, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var phpvalue = facts.PhpValue;
            // the value as PhpValue: an implicit operator, or CastToPhpValue for class instances; never fails
            var box = FindMethod(from, phpvalue, ConversionMode.Cast, language, facts);
            if (box == null || (box.Name != ConversionMethod<TType, TMethod>.OpImplicit && !box.Name.StartsWith("CastTo", StringComparison.Ordinal)))
            {
                return None(from, to);
            }

            var rest = ResolveNonNull(phpvalue, PhpKind.PhpValue, to, tk, mode, language, facts);
            if (!rest.Exists)
            {
                return rest;
            }

            return new ConversionPlan<TType, TMethod>(PlanKind.Sequence, rest.Rank, from, to, steps: new[]
            {
                new ConversionPlan<TType, TMethod>(PlanKind.Call, ConversionRank.Lossless, from, phpvalue, box.Method, box.TakesContext),
                rest,
            });
        }

        static string[] Prefixes(ConversionMode mode) => mode switch
        {
            ConversionMode.Cast => new[] { "CastTo" },
            ConversionMode.Coerce => new[] { "CoerceTo" },
            ConversionMode.CoerceInternal => new[] { "CoerceInternalTo", "CoerceTo" },
            ConversionMode.Strict => new[] { "StrictTo" },
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };

        static IEnumerable<ConversionMethod<TType, TMethod>> Candidates(TType from, TType to, ITypeFacts<TType, TMethod> facts)
        {
            foreach (var m in facts.Operators(from)) yield return m;
            if (!s_eq.Equals(from, to))
            {
                foreach (var m in facts.Operators(to)) yield return m;
            }
        }

        static bool Matches(ConversionMethod<TType, TMethod> m, TType from, TType to, bool exact, Version? language) =>
            !m.IsTry && !m.IsGenericDefinition && m.ExtraParameters == 0 && s_eq.Equals(m.ResultType, to) && m.AppliesTo(language) &&
            (exact ? s_eq.Equals(m.ParameterType, from) : true);

        static ConversionMethod<TType, TMethod>? FindMethod(TType from, TType to, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            // coercive modes: a conversion method for exactly this source type replaces op_Implicit,
            // when the coercive conversion does more than the operator (PhpNumber to long raises the PHP 8.1 deprecation)
            if (mode == ConversionMode.Coerce || mode == ConversionMode.CoerceInternal)
            {
                foreach (var prefix in Prefixes(mode))
                {
                    var name = prefix + Suffix(to, facts);
                    var exact = FindUnique(facts.ConversionMethods, m => NameIs(m.Name, name) && Matches(m, from, to, true, language), from, to);
                    if (exact != null) return exact;
                }
            }

            // op_Implicit, in all modes
            var op = FindUnique(Candidates(from, to, facts), m => m.Name == ConversionMethod<TType, TMethod>.OpImplicit && Matches(m, from, to, true, language), from, to);
            if (op != null) return op;

            if (mode == ConversionMode.Cast)
            {
                op = FindUnique(Candidates(from, to, facts), m => m.Name == ConversionMethod<TType, TMethod>.OpExplicit && Matches(m, from, to, true, language), from, to);
                if (op != null) return op;
            }

            foreach (var prefix in Prefixes(mode))
            {
                var name = prefix + Suffix(to, facts);
                var exact = FindUnique(facts.ConversionMethods, m => NameIs(m.Name, name) && Matches(m, from, to, true, language), from, to);
                if (exact != null) return exact;

                if (facts.Classify(from) == PhpKind.Class)
                {
                    // a class instance to a method taking a base type (object); not PHP strings, arrays, aliases or resources
                    var upcast = FindUnique(facts.ConversionMethods, m => NameIs(m.Name, name) && Matches(m, from, to, false, language) && facts.IsReferenceType(m.ParameterType) && facts.IsAssignableTo(from, m.ParameterType), from, to);
                    if (upcast != null) return upcast;
                }
            }

            return null;
        }

        /// <summary>Method name suffix for a target type: the CLR name of the PHP kind.</summary>
        static string Suffix(TType to, ITypeFacts<TType, TMethod> facts) => facts.Classify(to) switch
        {
            PhpKind.Boolean => "Boolean",
            PhpKind.Long => "Long",
            PhpKind.Double => "Double",
            PhpKind.String => "String",
            PhpKind.PhpString => "PhpString",
            PhpKind.PhpNumber => "PhpNumber",
            PhpKind.PhpValue => "PhpValue",
            PhpKind.PhpArray => "PhpArray",
            PhpKind.Object => "Object",
            PhpKind.Resource => "Resource",
            PhpKind.Class => "Class",
            _ => "?",
        };

        static ConversionMethod<TType, TMethod>? FindUnique(IEnumerable<ConversionMethod<TType, TMethod>> candidates, Func<ConversionMethod<TType, TMethod>, bool> predicate, TType from, TType to)
        {
            ConversionMethod<TType, TMethod>? found = null;
            foreach (var m in candidates)
            {
                if (predicate(m))
                {
                    if (found != null && !ReferenceEquals(found.Method, m.Method) && !Equals(found.Method, m.Method))
                    {
                        throw new AmbiguousConversionException($"Ambiguous conversion from '{from}' to '{to}': '{found.Method}' and '{m.Method}'.");
                    }

                    found = m;
                }
            }

            return found;
        }

        // 3. declared PHP types on a PhpValue: ?int, int|string, ?S

        static ConversionPlan<TType, TMethod> ResolveDeclared(TType from, TargetType<TType> to, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var phpvalue = facts.PhpValue;

            if (!s_eq.Equals(to.Clr, phpvalue) || mode == ConversionMode.Cast)
            {
                // declared types are only checked on a PhpValue, and never in casts
                return ResolveSingle(from, to.Clr, to.AllowsNull, mode, language, facts);
            }

            if (!s_eq.Equals(from, phpvalue))
            {
                var box = ResolveSingle(from, phpvalue, true, ConversionMode.Cast, language, facts);
                if (box.Kind != PlanKind.Call && box.Kind != PlanKind.Identity)
                {
                    return None(from, to.Clr);
                }

                var rest = ResolveDeclared(phpvalue, to, mode, language, facts);
                return rest.Exists
                    ? new ConversionPlan<TType, TMethod>(PlanKind.Sequence, rest.Rank, from, to.Clr, steps: new[] { box, rest })
                    : rest;
            }

            foreach (var m in to.Members)
            {
                var k = facts.Classify(m);
                if (k == PhpKind.PhpValue || k == PhpKind.Other || k == PhpKind.PhpAlias || k == PhpKind.Void)
                {
                    // mixed, or a type the resolver does not check: no conversion
                    return new ConversionPlan<TType, TMethod>(PlanKind.Identity, ConversionRank.Identity, from, to.Clr);
                }
            }

            ConversionPlan<TType, TMethod> plan;

            if (to.Members.Length == 1)
            {
                // T: PhpValue -> T -> PhpValue
                var member = to.Members[0];
                var conv = ResolveNonNull(phpvalue, PhpKind.PhpValue, member, facts.Classify(member), mode, language, facts);
                var back = Box(member, facts, language);
                if (!conv.Exists || back == null)
                {
                    return None(from, to.Clr);
                }

                plan = new ConversionPlan<TType, TMethod>(PlanKind.Sequence, conv.Rank, phpvalue, phpvalue, steps: new[] { conv, back });
            }
            else
            {
                plan = ResolveUnion(to, mode, language, facts);
                if (!plan.Exists)
                {
                    return plan;
                }
            }

            if (to.AllowsNull)
            {
                plan = new ConversionPlan<TType, TMethod>(PlanKind.NullCheck, plan.Rank, phpvalue, phpvalue, steps: new[] { plan });
            }

            // a value that already has one of the declared types passes unchanged; the plan above stays for the rest
            // (it also keeps an alias of null as it is)
            var pass = PassKinds(to, facts);
            return pass.Length != 0
                ? new ConversionPlan<TType, TMethod>(PlanKind.TypeCheck, plan.Rank, phpvalue, phpvalue, steps: new[] { plan }, passKinds: pass)
                : plan;
        }

        /// <summary>
        /// The kinds of values PHP leaves unchanged for a declared type, in every mode and with no message:
        /// <c>int</c>, <c>float</c> (not an int: int to float changes the value), <c>string</c>, <c>array</c>, and <c>null</c> when allowed.
        /// <c>bool</c> is left out: a member <c>bool</c> may stand for the literal types <c>false</c> and <c>true</c>, which accept only one value.
        /// Classes, <c>object</c> and the like need more than a type code and add nothing.
        /// </summary>
        static PhpKind[] PassKinds(TargetType<TType> to, ITypeFacts<TType, TMethod> facts)
        {
            var kinds = new List<PhpKind>(4);
            foreach (var m in to.Members)
            {
                var k = facts.Classify(m);
                if (k == PhpKind.PhpString) k = PhpKind.String;
                if ((k == PhpKind.Long || k == PhpKind.Double || k == PhpKind.String || k == PhpKind.PhpArray) && !kinds.Contains(k))
                {
                    kinds.Add(k);
                }
            }

            if (to.AllowsNull && kinds.Count != 0)
            {
                // with no other kind, the null check of the plan does the same
                kinds.Add(PhpKind.Null);
            }

            return kinds.ToArray();
        }

        /// <summary>
        /// Names of the <c>Pchp.Core.PhpTypeCode</c> values of a kind in <see cref="ConversionPlan{TType, TMethod}.PassKinds"/>,
        /// for the emitters (the compiler reads their values from the runtime's metadata).
        /// </summary>
        public static string[] TypeCodeNames(PhpKind kind) => kind switch
        {
            PhpKind.Long => new[] { "Long" },
            PhpKind.Double => new[] { "Double" },
            PhpKind.String => new[] { "String", "MutableString" },
            PhpKind.PhpArray => new[] { "PhpArray" },
            PhpKind.Null => new[] { "Null" },
            _ => throw new ArgumentException(kind.ToString()),
        };

        /// <summary>Member type back to <c>PhpValue</c>: an implicit operator, or <c>CastToPhpValue</c> for reference types.</summary>
        static ConversionPlan<TType, TMethod>? Box(TType member, ITypeFacts<TType, TMethod> facts, Version? language)
        {
            var phpvalue = facts.PhpValue;
            var box = ResolveSingle(member, phpvalue, true, ConversionMode.Cast, language, facts);
            return box.Kind == PlanKind.Call || box.Kind == PlanKind.Identity ? box : null;
        }

        static ConversionPlan<TType, TMethod> ResolveUnion(TargetType<TType> to, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var phpvalue = facts.PhpValue;
            var steps = new List<ConversionPlan<TType, TMethod>>();
            var kinds = new HashSet<PhpKind>(to.Members.Select(facts.Classify));

            var name = DeclaredTypeName(to, facts);

            // a) the value is of one of the member types (strict test)
            foreach (var m in to.Members)
            {
                var step = TryStep(phpvalue, m, "TryStrictTo", language, facts);
                if (step == null) return None(phpvalue, to.Clr);
                steps.Add(step);
            }

            // b) coercion, in PHP's order of preference: int, float, string, bool
            if (mode != ConversionMode.Strict)
            {
                var order = new List<PhpKind>();
                if (kinds.Contains(PhpKind.Long) && kinds.Contains(PhpKind.Double))
                {
                    // int|float: numeric strings decide between int and float
                    order.Add(PhpKind.PhpNumber);
                }
                else
                {
                    if (kinds.Contains(PhpKind.Long)) order.Add(PhpKind.Long);
                    if (kinds.Contains(PhpKind.Double)) order.Add(PhpKind.Double);
                }
                if (kinds.Contains(PhpKind.String)) order.Add(PhpKind.String);
                if (kinds.Contains(PhpKind.Boolean)) order.Add(PhpKind.Boolean);

                foreach (var k in order)
                {
                    var step = FindTry(phpvalue, k, "TryCoerceTo", language, facts);
                    if (step == null) return None(phpvalue, to.Clr);
                    steps.Add(step);
                }
            }

            var error = FindTypeError(facts);
            if (error == null) return None(phpvalue, to.Clr);

            return new ConversionPlan<TType, TMethod>(PlanKind.UnionDispatch, CallRank(mode), phpvalue, phpvalue, error.Method, false, steps.ToArray(), name);
        }

        /// <summary><c>Exception DeclaredTypeError(PhpValue value, string message)</c>.</summary>
        static ConversionMethod<TType, TMethod>? FindTypeError(ITypeFacts<TType, TMethod> facts)
        {
            var phpvalue = facts.PhpValue;
            return FindUnique(facts.ConversionMethods, m => m.Name == "DeclaredTypeError" && !m.IsTry && m.ExtraParameters == 1 && s_eq.Equals(m.ParameterType, phpvalue), phpvalue, phpvalue);
        }

        /// <summary>
        /// The plan with every conversion call that may fail with <c>TypeError</c> in the form of <see cref="PlanKind.UnionDispatch"/>:
        /// its <c>Try*</c> counterpart (the method named <c>Try</c> + its name, taking the same value and giving the same type) and the error,
        /// so the emitter can throw the error with the routine, argument and type (<see cref="TypeErrorMessages"/>).
        /// Values convert exactly as by <paramref name="plan"/>; a call with no <c>Try*</c> counterpart stays as it is (and throws its own, plain message).
        /// </summary>
        public static ConversionPlan<TType, TMethod> WithTypeError(ConversionPlan<TType, TMethod> plan, Version? language, ITypeFacts<TType, TMethod> facts) =>
            // a union already throws through the error method
            Rewrite(plan, p => p.Kind == PlanKind.Call ? TryForm(p, language, facts) ?? p : null);

        /// <summary>
        /// <see cref="WithTypeError"/> for a parameter or the return value of a user routine, whose <c>TypeError</c> the runtime words from the routine's metadata:
        /// a single <c>Try*</c> conversion in its <see cref="PlanKind.ThrowingCall"/> form (<c>TryCoerceToLong</c>: <c>CoerceToLongOrThrow</c>),
        /// any other <see cref="PlanKind.UnionDispatch"/> failing through <c>Exception DeclaredTypeError(PhpValue value, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter)</c>.
        /// </summary>
        public static ConversionPlan<TType, TMethod> WithDeclaredTypeError(ConversionPlan<TType, TMethod> plan, Version? language, ITypeFacts<TType, TMethod> facts) =>
            Rewrite(WithTypeError(plan, language, facts), p => p.Kind == PlanKind.UnionDispatch ? ThrowingForm(p, language, facts) ?? WithDeclarationError(p, facts, extraParameters: 3) : null);

        /// <summary>
        /// The plan of a value stored to a typed property: conversions keep their own plain <c>TypeError</c>, a <see cref="PlanKind.UnionDispatch"/> fails through
        /// <c>Exception DeclaredTypeError(PhpValue value, RuntimeFieldHandle field, RuntimeTypeHandle type)</c>, which the runtime words from the property's <c>[PhpDeclaredType]</c>.
        /// </summary>
        public static ConversionPlan<TType, TMethod> WithPropertyTypeError(ConversionPlan<TType, TMethod> plan, ITypeFacts<TType, TMethod> facts) =>
            Rewrite(plan, p => p.Kind == PlanKind.UnionDispatch ? WithDeclarationError(p, facts, extraParameters: 2) : null);

        /// <summary>A <see cref="PlanKind.UnionDispatch"/> of one <c>Try*</c> step as <see cref="PlanKind.ThrowingCall"/>, or <c>null</c>.</summary>
        static ConversionPlan<TType, TMethod>? ThrowingForm(ConversionPlan<TType, TMethod> union, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            if (union.Steps.Length != 1 || union.Steps[0].Steps[0].Kind != PlanKind.Identity)
            {
                return null;
            }

            var step = union.Steps[0];
            var name = WithoutVersionTag(facts.MethodName(step.Method!)).Substring("Try".Length) + "OrThrow";
            var generic = facts.Classify(step.To) == PhpKind.Class;
            var m = FindUnique(facts.ConversionMethods, c =>
                !c.IsTry && c.ExtraParameters == 3 && c.TakesContext && c.IsGenericDefinition == generic && NameIs(c.Name, name) &&
                s_eq.Equals(c.ParameterType, step.From) && (generic || s_eq.Equals(c.ResultType, step.To)) && c.AppliesTo(language), step.From, step.To);

            return m != null
                ? new ConversionPlan<TType, TMethod>(PlanKind.ThrowingCall, union.Rank, union.From, union.To, generic ? facts.MakeGeneric(m.Method, step.To) : m.Method, true)
                : null;
        }

        /// <summary>
        /// The union failing through the <c>DeclaredTypeError</c> of a declaration: <c>(PhpValue, RuntimeMethodHandle, RuntimeTypeHandle, int)</c> of a routine (3 extra parameters),
        /// <c>(PhpValue, RuntimeFieldHandle, RuntimeTypeHandle)</c> of a property (2).
        /// </summary>
        static ConversionPlan<TType, TMethod> WithDeclarationError(ConversionPlan<TType, TMethod> union, ITypeFacts<TType, TMethod> facts, int extraParameters)
        {
            var phpvalue = facts.PhpValue;
            var error = FindUnique(facts.ConversionMethods, m => m.Name == "DeclaredTypeError" && !m.IsTry && m.ExtraParameters == extraParameters && s_eq.Equals(m.ParameterType, phpvalue), phpvalue, phpvalue);

            return error != null
                ? new ConversionPlan<TType, TMethod>(PlanKind.UnionDispatch, union.Rank, union.From, union.To, error.Method, false, union.Steps, union.TypeName)
                : union;
        }

        /// <summary>The method name without its version tag: <c>TryCoerceToLong_Php7</c>: <c>TryCoerceToLong</c>.</summary>
        static string WithoutVersionTag(string name)
        {
            var tag = name.IndexOf('_');
            return tag < 0 ? name : name.Substring(0, tag);
        }

        /// <summary>Whether the conversion may fail: no conversion exists, or its <see cref="WithTypeError"/> form has a conversion that may fail.</summary>
        public static bool MayFail(TType from, TargetType<TType> to, ConversionMode mode, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var plan = WithTypeError(Resolve(from, to, mode, language, facts), language, facts);
            var mayFail = !plan.Exists;
            Rewrite(plan, p => { mayFail |= p.Kind == PlanKind.UnionDispatch; return null; });
            return mayFail;
        }

        /// <summary>
        /// PHP 7: the conversion of an argument of a library routine that raises the warning instead of the call (<see cref="TypeErrorSite.RaisesArgumentWarning_Php7"/>).
        /// The value as <c>PhpValue</c>, then the plan from <c>PhpValue</c> with each <c>Try*</c> conversion of <see cref="WithTypeError"/> in its <see cref="PlanKind.ArgumentWarning"/> form:
        /// the method named as the <c>Try*</c> method without its version tag followed by <c>OrWarn</c>, taking the same value and giving the same type
        /// (<c>TryCoerceInternalToLong_Php7</c>: <c>TryCoerceInternalToLongOrWarn</c>). An array the routine checks in its body (<paramref name="inBody"/>,
        /// <see cref="TypeErrorSite.IsArrayCheck_Php7"/>) converts as in coercive mode, since <c>strict_types</c> does not apply to the body, by the method followed by <c>OrWarnInBody</c>.
        /// A conversion with no such method stays as it is.
        /// </summary>
        public static ConversionPlan<TType, TMethod> ResolveArgumentWarning_Php7(TType from, TargetType<TType> to, ConversionMode mode, bool inBody, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var phpvalue = facts.PhpValue;
            var plan = WithTypeError(Resolve(phpvalue, to, inBody ? ConversionMode.CoerceInternal : mode, language, facts), language, facts);
            plan = Rewrite(plan, p => p.Kind == PlanKind.UnionDispatch ? WarningForm(p, inBody ? "OrWarnInBody" : "OrWarn", language, facts) ?? p : null);

            if (s_eq.Equals(from, phpvalue) || !plan.Exists)
            {
                return plan;
            }

            var box = FindMethod(from, phpvalue, ConversionMode.Cast, language, facts);
            return box != null
                ? new ConversionPlan<TType, TMethod>(PlanKind.Sequence, plan.Rank, from, to.Clr, steps: new[] { new ConversionPlan<TType, TMethod>(PlanKind.Call, ConversionRank.Lossless, from, phpvalue, box.Method, box.TakesContext), plan })
                : None(from, to.Clr);
        }

        /// <summary>A <see cref="PlanKind.UnionDispatch"/> of one <c>Try*</c> step as <see cref="PlanKind.ArgumentWarning"/>, or <c>null</c>.</summary>
        static ConversionPlan<TType, TMethod>? WarningForm(ConversionPlan<TType, TMethod> union, string suffix, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            if (union.Steps.Length != 1 || union.Steps[0].Method == null)
            {
                return null;
            }

            var step = union.Steps[0];
            var basename = WithoutVersionTag(facts.MethodName(step.Method)) + suffix;

            var m = FindUnique(facts.ConversionMethods, c =>
                c.IsTry && c.ExtraParameters == 2 && c.TakesContext && !c.IsGenericDefinition && NameIs(c.Name, basename) &&
                s_eq.Equals(c.ParameterType, step.From) && s_eq.Equals(c.ResultType, step.To) && c.AppliesTo(language), step.From, step.To);

            return m != null && step.Steps[0].Kind == PlanKind.Identity
                ? new ConversionPlan<TType, TMethod>(PlanKind.ArgumentWarning, union.Rank, union.From, union.To, m.Method, true)
                : null;
        }

        /// <summary>
        /// The plan with each part replaced by <paramref name="map"/>; where it gives <c>null</c>, the steps of a sequence, null check or type check are rewritten.
        /// </summary>
        static ConversionPlan<TType, TMethod> Rewrite(ConversionPlan<TType, TMethod> plan, Func<ConversionPlan<TType, TMethod>, ConversionPlan<TType, TMethod>?> map)
        {
            var mapped = map(plan);
            if (mapped != null)
            {
                return mapped;
            }

            switch (plan.Kind)
            {
                case PlanKind.Sequence:
                case PlanKind.NullCheck:
                case PlanKind.TypeCheck:
                    var steps = plan.Steps;
                    for (int i = 0; i < steps.Length; i++)
                    {
                        var step = Rewrite(steps[i], map);
                        if (!ReferenceEquals(step, steps[i]))
                        {
                            if (ReferenceEquals(steps, plan.Steps)) steps = (ConversionPlan<TType, TMethod>[])steps.Clone();
                            steps[i] = step;
                        }
                    }

                    return ReferenceEquals(steps, plan.Steps)
                        ? plan
                        : new ConversionPlan<TType, TMethod>(plan.Kind, plan.Rank, plan.From, plan.To, plan.Method, plan.TakesContext, steps, plan.TypeName, plan.PassKinds);

                default:
                    return plan;
            }
        }

        static ConversionPlan<TType, TMethod>? TryForm(ConversionPlan<TType, TMethod> call, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            if (call.Method == null)
            {
                return null;
            }

            var name = "Try" + facts.MethodName(call.Method);
            var generic = facts.Classify(call.To) == PhpKind.Class;
            var t = FindUnique(facts.ConversionMethods, m =>
                m.IsTry && m.ExtraParameters == 0 && m.Name == name && m.IsGenericDefinition == generic && m.TakesContext == call.TakesContext &&
                s_eq.Equals(m.ParameterType, call.From) && (generic || s_eq.Equals(m.ResultType, call.To)) && m.AppliesTo(language), call.From, call.To);

            var error = t != null ? FindTypeError(facts) : null;
            if (t == null || error == null)
            {
                return null;
            }

            var method = generic ? facts.MakeGeneric(t.Method, call.To) : t.Method;
            var identity = new ConversionPlan<TType, TMethod>(PlanKind.Identity, ConversionRank.Identity, call.To, call.To);
            var step = new ConversionPlan<TType, TMethod>(PlanKind.Call, call.Rank, call.From, call.To, method, t.TakesContext, new[] { identity });

            return new ConversionPlan<TType, TMethod>(PlanKind.UnionDispatch, call.Rank, call.From, call.To, error.Method, false, new[] { step }, TypeErrorName(new TargetType<TType>(call.To, allowsNull: false), facts));
        }

        /// <summary>
        /// The PHP name of a conversion target as PHP prints it in a <c>TypeError</c>: <see cref="DeclaredTypeName"/> for a declared type
        /// with <see cref="TargetType{TType}.Members"/>, otherwise the name of the CLR type (<c>?A</c> if it allows <c>null</c>).
        /// </summary>
        public static string TypeErrorName(TargetType<TType> to, ITypeFacts<TType, TMethod> facts)
        {
            if (to.Members.Length != 0)
            {
                return DeclaredTypeName(to, facts);
            }

            var kind = facts.Classify(to.Clr);
            if (kind == PhpKind.PhpNumber)
            {
                return to.AllowsNull ? "int|float|null" : "int|float";
            }

            var name = facts.PhpTypeName(to.Clr);
            return to.AllowsNull && kind != PhpKind.PhpValue && facts.IsReferenceType(to.Clr) ? "?" + name : name;
        }

        /// <summary>
        /// The PHP name of a declared type with <see cref="TargetType{TType}.Members"/>, as PHP prints it in a <c>TypeError</c>:
        /// <c>?int</c> for a nullable single type, a union in PHP's order (<c>string|int|null</c>).
        /// </summary>
        public static string DeclaredTypeName(TargetType<TType> to, ITypeFacts<TType, TMethod> facts)
        {
            if (to.Members.Length == 1)
            {
                var single = facts.PhpTypeName(to.Members[0]);
                return to.AllowsNull ? "?" + single : single;
            }

            // PHP prints a union in its own order, not as declared: classes, object, array, string, int, float, bool, null (OrderBy is stable)
            var name = string.Join("|", to.Members.OrderBy(m => NameOrder(facts.Classify(m))).Select(m => facts.PhpTypeName(m)));
            return to.AllowsNull ? name + "|null" : name;
        }

        /// <summary>Position of a member in a union's PHP type name.</summary>
        static int NameOrder(PhpKind kind) => kind switch
        {
            PhpKind.Class => 0,
            PhpKind.Object => 1,
            PhpKind.PhpArray => 2,
            PhpKind.String or PhpKind.PhpString => 3,
            PhpKind.Long => 4,
            PhpKind.Double => 5,
            PhpKind.Boolean => 6,
            _ => 7,
        };

        static ConversionPlan<TType, TMethod>? TryStep(TType phpvalue, TType member, string prefix, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            var k = facts.Classify(member);
            ConversionMethod<TType, TMethod>? m;
            TMethod? method;

            if (k == PhpKind.Class)
            {
                m = FindUnique(facts.ConversionMethods, c => c.IsTry && c.IsGenericDefinition && c.ExtraParameters == 0 && NameIs(c.Name, prefix + "Class") && s_eq.Equals(c.ParameterType, phpvalue) && c.AppliesTo(language), phpvalue, member);
                method = m != null ? facts.MakeGeneric(m.Method, member) : null;
            }
            else
            {
                m = FindUnique(facts.ConversionMethods, c => c.IsTry && !c.IsGenericDefinition && c.ExtraParameters == 0 && NameIs(c.Name, prefix + Suffix(member, facts)) && s_eq.Equals(c.ParameterType, phpvalue) && s_eq.Equals(c.ResultType, member) && c.AppliesTo(language), phpvalue, member);
                method = m?.Method;
            }

            var back = Box(member, facts, language);
            if (m == null || method == null || back == null) return null;

            return new ConversionPlan<TType, TMethod>(PlanKind.Call, ConversionRank.Coercive, phpvalue, member, method, m.TakesContext, new[] { back });
        }

        static ConversionPlan<TType, TMethod>? FindTry(TType phpvalue, PhpKind kind, string prefix, Version? language, ITypeFacts<TType, TMethod> facts)
        {
            foreach (var c in facts.ConversionMethods)
            {
                if (c.IsTry && !c.IsGenericDefinition && c.ExtraParameters == 0 && facts.Classify(c.ResultType) == kind && NameIs(c.Name, prefix + KindName(kind)) && s_eq.Equals(c.ParameterType, phpvalue) && c.AppliesTo(language))
                {
                    return TryStep(phpvalue, c.ResultType, prefix, language, facts);
                }
            }

            return null;
        }

        static string KindName(PhpKind kind) => kind.ToString();

        /// <summary>
        /// The method name is <paramref name="name"/>, or <paramref name="name"/> followed by <c>_</c> and a tag of a language version variant
        /// (<c>CoerceToLong_Php7</c>); variants are told apart by <c>[PhpLanguageVersion]</c> only.
        /// </summary>
        static bool NameIs(string methodName, string name) =>
            methodName.Length == name.Length
                ? methodName == name
                : methodName.Length > name.Length + 1 && methodName[name.Length] == '_' && methodName.StartsWith(name, StringComparison.Ordinal);
    }
}
