using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core;
using Pchp.Core.Dynamic;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// The shared conversion resolver (<c>ConversionResolver.cs</c>, linked into the runtime) over the runtime type facts.
    /// </summary>
    partial class ConversionTablesTest
    {
        static ConversionPlan<Type, MethodInfo> Resolve(Type from, TargetType<Type> to, ConversionMode mode, Version language = null, ITypeFacts<Type, MethodInfo> facts = null) =>
            ConversionResolver<Type, MethodInfo>.Resolve(from, to, mode, language, facts ?? RuntimeTypeFacts.Instance);

        /// <summary>Table name (from <c>ConversionTables.php</c>) -> mode and target type.</summary>
        static (ConversionMode, TargetType<Type>) TableTarget(string table)
        {
            var sep = table.IndexOf('_');
            var mode = Enum.Parse<ConversionMode>(table.Substring(0, sep));
            var phpvalue = typeof(PhpValue);
            TargetType<Type> target = table.Substring(sep + 1) switch
            {
                "Long" => new TargetType<Type>(typeof(long), false),
                "Double" => new TargetType<Type>(typeof(double), false),
                "String" => new TargetType<Type>(typeof(string), false),
                "Boolean" => new TargetType<Type>(typeof(bool), false),
                "PhpArray" => new TargetType<Type>(typeof(PhpArray), false),
                "Object" => new TargetType<Type>(typeof(object), false),
                "Class" => new TargetType<Type>(typeof(S), false),
                "NullableString" => new TargetType<Type>(typeof(string), true),
                "NullablePhpArray" => new TargetType<Type>(typeof(PhpArray), true),
                "NullableLong" => new TargetType<Type>(phpvalue, true, new[] { typeof(long) }),
                "IntString" => new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }),
                "IntFloat" => new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(double) }),
                "FloatString" => new TargetType<Type>(phpvalue, false, new[] { typeof(double), typeof(string) }),
                "StringBool" => new TargetType<Type>(phpvalue, false, new[] { typeof(string), typeof(bool) }),
                "IntFloatNull" => new TargetType<Type>(phpvalue, true, new[] { typeof(long), typeof(double) }),
                var t => throw new ArgumentException(t),
            };

            return (mode, target);
        }

        static string DescribeAny(object result) => result switch
        {
            PhpValue v => v.TypeCode switch
            {
                PhpTypeCode.Null => "?NULL",
                PhpTypeCode.Long => Describe(v.Long),
                PhpTypeCode.Double => Describe(v.Double),
                PhpTypeCode.Boolean => Describe(v.Boolean),
                PhpTypeCode.String => Describe(v.String),
                PhpTypeCode.MutableString => Describe(v.ToString()),
                PhpTypeCode.PhpArray => Describe(v.Array),
                PhpTypeCode.Object => DescribeAny(v.Object),
                _ => "?" + v.TypeCode,
            },
            PhpResource => "?resource",
            string or long or double or bool or PhpArray or null => Describe(result),
            _ => "?object",
        };

        /// <summary>
        /// Every table generated from real PHP 8.4 (<c>ConversionTables.php</c>), run through the plan the resolver chooses
        /// for a <c>PhpValue</c> source, built as a runtime expression.
        /// </summary>
        [TestMethod]
        public void ResolvedPlansMatchPhp()
        {
            using var ctx = Context.CreateEmpty();
            var failures = new List<string>();
            int count = 0;

            foreach (var (table, expected) in Tables)
            {
                var (mode, target) = TableTarget(table);
                var plan = Resolve(typeof(PhpValue), target, mode);
                Assert.IsTrue(plan.Exists, $"{table}: no conversion");

                var pvalue = Expression.Parameter(typeof(PhpValue), "value");
                var pctx = Expression.Parameter(typeof(Context), "ctx");
                var body = ConversionPlanExpression.Build(pvalue, plan, pctx);
                var fn = Expression.Lambda<Func<PhpValue, Context, object>>(Expression.Convert(body, typeof(object)), pvalue, pctx).Compile();

                for (int i = 0; i < Values.Length; i++)
                {
                    string actual;
                    try
                    {
                        actual = DescribeAny(fn(Values[i].Value(), ctx));
                    }
                    catch (Exception ex)
                    {
                        actual = "!" + ex.GetType().Name;
                    }

                    if (Values[i].Label == "resource")
                    {
                        if (actual == "i:" + Resource.Id.ToString()) actual = "i:<id>";
                        if (actual == Describe((double)Resource.Id)) actual = "d:<id>";
                    }

                    count++;
                    if (actual != expected[i])
                    {
                        failures.Add($"{table}({Values[i].Label}): expected {expected[i]}, got {actual}  [{plan}]");
                    }
                }
            }

            Assert.AreEqual(0, failures.Count, $"{failures.Count} of {count} conversions differ from PHP:\n" + string.Join("\n", failures));
        }

        static readonly (string Name, Type Type)[] WellKnownTypes = new[]
        {
            ("bool", typeof(bool)),
            ("long", typeof(long)),
            ("int", typeof(int)),
            ("double", typeof(double)),
            ("string", typeof(string)),
            ("PhpString", typeof(PhpString)),
            ("PhpNumber", typeof(PhpNumber)),
            ("PhpValue", typeof(PhpValue)),
            ("PhpAlias", typeof(PhpAlias)),
            ("PhpArray", typeof(PhpArray)),
            ("object", typeof(object)),
            ("stdClass", typeof(stdClass)),
            ("PhpResource", typeof(PhpResource)),
        };

        static string PlanText(ConversionPlan<Type, MethodInfo> plan) => plan.Kind switch
        {
            PlanKind.Call => MethodText(plan.Method),
            PlanKind.None or PlanKind.Identity or PlanKind.NumericIL or PlanKind.ReferenceCast => plan.Kind.ToString(),
            PlanKind.TypeCheck => plan.Kind + "[" + string.Join(", ", plan.PassKinds) + "](" + string.Join(", ", plan.Steps.Select(PlanText)) + ")",
            _ => plan.Kind + "(" + string.Join(", ", plan.Steps.Select(PlanText)) + ")",
        };

        static string MethodText(MethodInfo m) =>
            m.DeclaringType.Name + "." + m.Name + (m.IsGenericMethod ? "<" + m.GetGenericArguments()[0].Name + ">" : "") +
            "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name)) + ")";

        /// <summary>
        /// The plan kind and the chosen method for every pair of well-known source and target types, in every mode.
        /// Pins the choices: a change in the conversion methods that changes a choice shows here.
        /// No pair may have two equally good candidates (the resolver throws, and the test fails).
        /// </summary>
        [TestMethod]
        public void PlansForWellKnownTypes()
        {
            var sb = new StringBuilder();
            foreach (var mode in Enum.GetValues<ConversionMode>())
            {
                foreach (var (fname, from) in WellKnownTypes)
                {
                    foreach (var (tname, to) in WellKnownTypes)
                    {
                        // targets of declared PHP types do not allow null, except reference targets as before (library parameters without [NotNull])
                        var plan = Resolve(from, new TargetType<Type>(to, allowsNull: false), mode);
                        sb.Append(mode).Append(' ').Append(fname).Append(" -> ").Append(tname).Append(": ").Append(PlanText(plan)).Append('\n');
                    }
                }
            }

            var actual = sb.ToString();
            if (actual != ExpectedPlans.Replace("\r\n", "\n"))
            {
                var e = ExpectedPlans.Replace("\r\n", "\n").Split('\n');
                var a = actual.Split('\n');
                var diff = a.Where((line, i) => i >= e.Length || e[i] != line).Take(20);
                Assert.Fail("Plans differ from ExpectedPlans; first differing lines:\n" + string.Join("\n", diff) + "\n\nActual:\n" + actual);
            }
        }

        [TestMethod]
        public void NullableUnionAndClassPlans()
        {
            var phpvalue = typeof(PhpValue);

            // ?int: an int or null passes by its type code; otherwise null stays null (an alias of null), else PhpValue -> long -> PhpValue
            Assert.AreEqual(
                "TypeCheck[Long, Null](NullCheck(Sequence(Conversions.CoerceToLong(PhpValue, Context), PhpValue.op_Implicit(Int64))))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(long) }), ConversionMode.Coerce)));

            // ?string on a CLR string: null stays null
            Assert.AreEqual(
                "NullCheck(Conversions.CoerceToString(PhpValue, Context))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(string), true), ConversionMode.Coerce)));

            // string (not nullable): null is a TypeError from the body
            Assert.AreEqual(
                "Conversions.CoerceToString(PhpValue, Context)",
                PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(string), false), ConversionMode.Coerce)));

            // int|string: an int or a string passes by its type code; then exact member types, then coercion int, string
            Assert.AreEqual(
                "TypeCheck[Long, String](UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&), Conversions.TryCoerceToLong(PhpValue, Context, Int64&), Conversions.TryCoerceToString(PhpValue, Context, String&)))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Coerce)));

            // int|float: numeric strings decide (TryCoerceToPhpNumber)
            Assert.AreEqual(
                "TypeCheck[Long, Double](UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToDouble(PhpValue, Double&), Conversions.TryCoerceToPhpNumber(PhpValue, PhpNumber&)))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(double) }), ConversionMode.Coerce)));

            // strict int|string: exact member types only
            Assert.AreEqual(
                "TypeCheck[Long, String](UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&)))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Strict)));

            // a union from a CLR long: box to PhpValue first
            Assert.AreEqual(
                "Sequence(PhpValue.op_Implicit(Int64), TypeCheck[Long, String](UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&), Conversions.TryCoerceToLong(PhpValue, Context, Int64&), Conversions.TryCoerceToString(PhpValue, Context, String&))))",
                PlanText(Resolve(typeof(long), new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Coerce)));

            // class types: CoerceToClass<T>, StrictToClass<T>; ?S keeps null
            Assert.AreEqual("Conversions.CoerceToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.Coerce)));
            Assert.AreEqual("Conversions.CoerceToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.CoerceInternal)));
            Assert.AreEqual("Conversions.StrictToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.Strict)));
            Assert.AreEqual("NullCheck(Conversions.CoerceToClass<S>(PhpValue))", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), true), ConversionMode.Coerce)));
            Assert.AreEqual("Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToClass<S>(PhpValue))", PlanText(Resolve(typeof(object), new TargetType<Type>(typeof(S), false), ConversionMode.Coerce)));
            Assert.AreEqual("ReferenceCast", PlanText(Resolve(typeof(S), new TargetType<Type>(typeof(object), false), ConversionMode.Coerce)));

            // type codes that pass: float only for a float member (int -> float changes the value); bool never (it may be the literal type false or true);
            // null with another kind only (alone, the null check does the same); nothing for classes
            Assert.AreEqual("TypeCheck[Double]", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(double) }), ConversionMode.Coerce)).Split('(')[0]);
            Assert.AreEqual("TypeCheck[String, Null]", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(string), typeof(bool) }), ConversionMode.Strict)).Split('(')[0]);
            Assert.AreEqual("TypeCheck[PhpArray, Null]", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(PhpArray) }), ConversionMode.Coerce)).Split('(')[0]);
            Assert.AreEqual("NullCheck", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(bool) }), ConversionMode.Coerce)).Split('(')[0]);
            Assert.AreEqual("UnionDispatch", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(S), typeof(bool) }), ConversionMode.Coerce)).Split('(')[0]);
            Assert.AreEqual("TypeCheck[Long]", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(S), typeof(long) }), ConversionMode.Strict)).Split('(')[0]);

            // casts never check declared types
            Assert.AreEqual("Identity", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Cast)));
        }

        [TestMethod]
        public void TypeErrorForms()
        {
            var phpvalue = typeof(PhpValue);
            var facts = RuntimeTypeFacts.Instance;
            ConversionPlan<Type, MethodInfo> Checked(Type from, TargetType<Type> to, ConversionMode mode, Version language = null) =>
                ConversionResolver<Type, MethodInfo>.WithTypeError(Resolve(from, to, mode, language), language, facts);

            // a conversion that may fail becomes its Try* counterpart and the error, which the emitter throws with the routine, argument and type
            Assert.AreEqual("UnionDispatch(Conversions.TryCoerceToLong(PhpValue, Context, Int64&))", PlanText(Checked(phpvalue, typeof(long), ConversionMode.Coerce)));
            Assert.AreEqual("UnionDispatch(Conversions.TryCoerceToLong_Php7(PhpValue, Context, Int64&))", PlanText(Checked(phpvalue, typeof(long), ConversionMode.Coerce, new Version(7, 4))));
            Assert.AreEqual("UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&))", PlanText(Checked(phpvalue, typeof(long), ConversionMode.Strict)));
            Assert.AreEqual("UnionDispatch(Conversions.TryCoerceToLong(String, Context, Int64&))", PlanText(Checked(typeof(string), typeof(long), ConversionMode.Coerce)));
            Assert.AreEqual("NullCheck(UnionDispatch(Conversions.TryCoerceToClass<S>(PhpValue, S&)))", PlanText(Checked(phpvalue, new TargetType<Type>(typeof(S), true), ConversionMode.Coerce)));
            Assert.AreEqual("UnionDispatch(Conversions.TryStrictToClass<S>(PhpValue, S&))", PlanText(Checked(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.Strict)));
            Assert.AreEqual(
                "TypeCheck[Long, Null](NullCheck(Sequence(UnionDispatch(Conversions.TryCoerceToLong(PhpValue, Context, Int64&)), PhpValue.op_Implicit(Int64))))",
                PlanText(Checked(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(long) }), ConversionMode.Coerce)));

            // a union already throws through the error; a cast and a widening do not fail
            var union = Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Coerce);
            Assert.AreSame(union, ConversionResolver<Type, MethodInfo>.WithTypeError(union, null, facts));
            var cast = Resolve(phpvalue, typeof(long), ConversionMode.Cast);
            Assert.AreSame(cast, ConversionResolver<Type, MethodInfo>.WithTypeError(cast, null, facts));
            Assert.AreEqual("NumericIL", PlanText(Checked(typeof(long), typeof(double), ConversionMode.Strict)));

            // type names as PHP prints them
            string Name(TargetType<Type> to) => ConversionResolver<Type, MethodInfo>.TypeErrorName(to, facts);
            Assert.AreEqual("int", Name(new TargetType<Type>(typeof(long), true)));
            Assert.AreEqual("?int", Name(new TargetType<Type>(phpvalue, true, new[] { typeof(long) })));
            Assert.AreEqual("string|int|null", Name(new TargetType<Type>(phpvalue, true, new[] { typeof(long), typeof(string) })));
            Assert.AreEqual("int|float", Name(new TargetType<Type>(typeof(PhpNumber), false)));
            Assert.AreEqual("?array", Name(new TargetType<Type>(typeof(PhpArray), true)));
            Assert.AreEqual("string", Name(new TargetType<Type>(typeof(PhpString), false)));

            // messages
            Assert.AreEqual("A::m(): Argument #2 ($x) must be of type ?int, {0} given", TypeErrorMessages.For(TypeErrorSite.ForArgument("A::m", 2, "x"), "?int"));
            Assert.AreEqual("f(): Return value must be of type int, {0} returned", TypeErrorMessages.For(TypeErrorSite.ForReturn("f"), "int"));
            Assert.AreEqual("must be of type int, {0} given", TypeErrorMessages.Plain("int"));
            Assert.AreEqual("{closure}(): Argument #1 ($x) must be of type int, true given",
                Conversions.DeclaredTypeError(PhpValue.True, TypeErrorMessages.For(TypeErrorSite.ForArgument("{closure}", 1, "x"), "int")).Message);
        }

        /// <summary>Type facts with extra conversion methods, to test the resolver's rules on a method set that is not the real one.</summary>
        sealed class ExtraFacts : ITypeFacts<Type, MethodInfo>
        {
            readonly ConversionMethod<Type, MethodInfo>[] _methods;
            public ExtraFacts(params ConversionMethod<Type, MethodInfo>[] extra) => _methods = RuntimeTypeFacts.Instance.ConversionMethods.Concat(extra).ToArray();
            public ExtraFacts(IEnumerable<ConversionMethod<Type, MethodInfo>> methods) => _methods = methods.ToArray();
            public Type PhpValue => typeof(PhpValue);
            public Type Long => typeof(long);
            public IReadOnlyList<ConversionMethod<Type, MethodInfo>> ConversionMethods => _methods;
            public PhpKind Classify(Type type) => RuntimeTypeFacts.Instance.Classify(type);
            public bool IsAssignableTo(Type from, Type to) => RuntimeTypeFacts.Instance.IsAssignableTo(from, to);
            public bool IsReferenceType(Type type) => RuntimeTypeFacts.Instance.IsReferenceType(type);
            public MethodInfo MakeGeneric(MethodInfo definition, Type typeArgument) => RuntimeTypeFacts.Instance.MakeGeneric(definition, typeArgument);
            public IReadOnlyList<ConversionMethod<Type, MethodInfo>> Operators(Type type) => RuntimeTypeFacts.Instance.Operators(type);
            public string PhpTypeName(Type type) => RuntimeTypeFacts.Instance.PhpTypeName(type);
            public string MethodName(MethodInfo method) => RuntimeTypeFacts.Instance.MethodName(method);
        }

        static ConversionMethod<Type, MethodInfo> Variant(string name, string min, string max) =>
            // any distinct method stands for the variant; the resolver only looks at the descriptor
            new ConversionMethod<Type, MethodInfo>(typeof(Conversions).GetMethod(nameof(Conversions.CoerceInternalToLong)), name, typeof(long), typeof(PhpValue),
                takesContext: false, isTry: false, isGenericDefinition: false, min != null ? Version.Parse(min) : null, max != null ? Version.Parse(max) : null);

        [TestMethod]
        public void EqualCandidatesAreAnError()
        {
            // a second CoerceToLong(PhpValue) for all versions: two equally good candidates, never tie-broken
            var facts = new ExtraFacts(Variant("CoerceToLong_Dup", null, null));
            Assert.ThrowsException<AmbiguousConversionException>(() => Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, null, facts));
        }

        [TestMethod]
        public void LanguageVersionPicksTheVariant()
        {
            MethodInfo Picked(Type from, Type to, ConversionMode mode, Version language)
            {
                var plan = Resolve(from, new TargetType<Type>(to, false), mode, language);
                return plan.Method ?? plan.Steps.Select(s => s.Method).Last(m => m != null);
            }

            // the real method set: PHP 7.x numeric-string variants below 8.0, the PHP 8 bodies from 8.0 and for the latest version (null)
            foreach (var (from, to, mode, name) in new[]
            {
                (typeof(PhpValue), typeof(long), ConversionMode.Coerce, nameof(Conversions.CoerceToLong)),
                (typeof(PhpValue), typeof(double), ConversionMode.Coerce, nameof(Conversions.CoerceToDouble)),
                (typeof(string), typeof(long), ConversionMode.Coerce, nameof(Conversions.CoerceToLong)),
                (typeof(string), typeof(double), ConversionMode.Coerce, nameof(Conversions.CoerceToDouble)),
                (typeof(PhpValue), typeof(long), ConversionMode.CoerceInternal, nameof(Conversions.CoerceInternalToLong)),
                (typeof(PhpValue), typeof(double), ConversionMode.CoerceInternal, nameof(Conversions.CoerceInternalToDouble)),
            })
            {
                Assert.AreEqual(name + "_Php7", Picked(from, to, mode, new Version(7, 4)).Name, $"{from.Name} -> {to.Name} {mode} at 7.4");
                Assert.AreEqual(name + "_Php7", Picked(from, to, mode, new Version(7, 4, 33)).Name, $"{from.Name} -> {to.Name} {mode} at 7.4.33 (compared as major.minor)");
                Assert.AreEqual(name, Picked(from, to, mode, new Version(8, 0)).Name, $"{from.Name} -> {to.Name} {mode} at 8.0");
                Assert.AreEqual(name, Picked(from, to, mode, null).Name, $"{from.Name} -> {to.Name} {mode}, latest");
            }

            // union members: TryCoerceTo*_Php7 below 8.0
            var union = new TargetType<Type>(typeof(PhpValue), false, new[] { typeof(long), typeof(string) });
            // (the union dispatch is behind the type code test)
            var steps74 = Resolve(typeof(PhpValue), union, ConversionMode.Coerce, new Version(7, 4)).Steps.Single().Steps.Select(s => s.Method.Name).ToArray();
            var steps84 = Resolve(typeof(PhpValue), union, ConversionMode.Coerce, new Version(8, 4)).Steps.Single().Steps.Select(s => s.Method.Name).ToArray();
            CollectionAssert.Contains(steps74, nameof(Conversions.TryCoerceToLong_Php7));
            CollectionAssert.DoesNotContain(steps74, nameof(Conversions.TryCoerceToLong));
            CollectionAssert.Contains(steps84, nameof(Conversions.TryCoerceToLong));
            CollectionAssert.DoesNotContain(steps84, nameof(Conversions.TryCoerceToLong_Php7));

            // casts have no variants
            Assert.AreEqual(Picked(typeof(PhpValue), typeof(long), ConversionMode.Cast, null), Picked(typeof(PhpValue), typeof(long), ConversionMode.Cast, new Version(7, 4)));

            // a variant without a version bound next to the bounded ones: two candidates at 7.4, an error in the method set
            var dup = new ExtraFacts(Variant("CoerceToLong_Dup", null, null));
            Assert.ThrowsException<AmbiguousConversionException>(() => Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, new Version(7, 4), dup));
        }

        [TestMethod]
        public void Php7NumericStringBodies()
        {
            // PHP 7: leading-numeric strings are accepted by int and float parameters (with E_NOTICE, tested by the scripts in tests/conversions)
            using var ctx = Context.CreateEmpty();
            Assert.AreEqual(42L, Conversions.CoerceToLong_Php7("42abc", ctx));
            Assert.AreEqual(1L, Conversions.CoerceToLong_Php7("1.5abc", ctx));
            Assert.AreEqual(42L, Conversions.CoerceToLong_Php7("42 abc", ctx));
            Assert.AreEqual(42L, Conversions.CoerceToLong_Php7("42 ", ctx));
            Assert.AreEqual(1.5, Conversions.CoerceToDouble_Php7("1.5abc", ctx));
            Assert.AreEqual(42L, Conversions.CoerceToLong_Php7((PhpValue)"42abc", ctx));
            Assert.AreEqual(0L, Conversions.CoerceInternalToLong_Php7(PhpValue.Null, ctx));

            // not numeric at all: TypeError in both
            foreach (var s in new[] { "abc", "", " " })
            {
                Assert.AreEqual("TypeError", ThrownPhpClass(() => Conversions.CoerceToLong_Php7(s, ctx)), s);
                Assert.AreEqual("TypeError", ThrownPhpClass(() => Conversions.CoerceToDouble_Php7(s, ctx)), s);
            }

            // PHP 8: leading-numeric strings are a TypeError
            Assert.AreEqual("TypeError", ThrownPhpClass(() => Conversions.CoerceToLong("42abc")));
            Assert.AreEqual(42L, Conversions.CoerceToLong("42 "));
        }

        [TestMethod]
        public void CallSiteConstant()
        {
            Assert.AreEqual(ConversionMode.Coerce, ConversionCallSite.ModeOf(ConversionCallSite.Pack(ConversionMode.Coerce, null)));
            Assert.IsNull(ConversionCallSite.LanguageOf(ConversionCallSite.Pack(ConversionMode.Coerce, null)));
            Assert.AreEqual(new Version(7, 4), ConversionCallSite.LanguageOf(ConversionCallSite.Pack(ConversionMode.Strict, new Version(7, 4))));
            Assert.AreEqual(ConversionMode.Strict, ConversionCallSite.ModeOf(ConversionCallSite.Pack(ConversionMode.Strict, new Version(8, 3))));
            Assert.AreEqual(new Version(8, 3), ConversionCallSite.LanguageOf(ConversionCallSite.Pack(ConversionMode.Cast, new Version(8, 3))));

            // 0: not from compiled code
            Assert.IsNull(ConversionCallSite.ModeOf(0));
            Assert.IsNull(ConversionCallSite.LanguageOf(0));
            Assert.AreNotEqual(0, ConversionCallSite.Pack(ConversionMode.Cast, null));
        }
    }
}
