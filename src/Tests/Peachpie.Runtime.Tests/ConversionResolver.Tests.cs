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

            // ?int: null stays null, otherwise PhpValue -> long -> PhpValue
            Assert.AreEqual(
                "NullCheck(Sequence(Conversions.CoerceToLong(PhpValue), PhpValue.op_Implicit(Int64)))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, true, new[] { typeof(long) }), ConversionMode.Coerce)));

            // ?string on a CLR string: null stays null
            Assert.AreEqual(
                "NullCheck(Conversions.CoerceToString(PhpValue, Context))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(string), true), ConversionMode.Coerce)));

            // string (not nullable): null is a TypeError from the body
            Assert.AreEqual(
                "Conversions.CoerceToString(PhpValue, Context)",
                PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(string), false), ConversionMode.Coerce)));

            // int|string: exact member types first, then coercion int, string
            Assert.AreEqual(
                "UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&), Conversions.TryCoerceToLong(PhpValue, Int64&), Conversions.TryCoerceToString(PhpValue, Context, String&))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Coerce)));

            // int|float: numeric strings decide (TryCoerceToPhpNumber)
            Assert.AreEqual(
                "UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToDouble(PhpValue, Double&), Conversions.TryCoerceToPhpNumber(PhpValue, PhpNumber&))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(double) }), ConversionMode.Coerce)));

            // strict int|string: exact member types only
            Assert.AreEqual(
                "UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&))",
                PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Strict)));

            // a union from a CLR long: box to PhpValue first
            Assert.AreEqual(
                "Sequence(PhpValue.op_Implicit(Int64), UnionDispatch(Conversions.TryStrictToLong(PhpValue, Int64&), Conversions.TryStrictToString(PhpValue, Context, String&), Conversions.TryCoerceToLong(PhpValue, Int64&), Conversions.TryCoerceToString(PhpValue, Context, String&)))",
                PlanText(Resolve(typeof(long), new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Coerce)));

            // class types: CoerceToClass<T>, StrictToClass<T>; ?S keeps null
            Assert.AreEqual("Conversions.CoerceToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.Coerce)));
            Assert.AreEqual("Conversions.CoerceToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.CoerceInternal)));
            Assert.AreEqual("Conversions.StrictToClass<S>(PhpValue)", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), false), ConversionMode.Strict)));
            Assert.AreEqual("NullCheck(Conversions.CoerceToClass<S>(PhpValue))", PlanText(Resolve(phpvalue, new TargetType<Type>(typeof(S), true), ConversionMode.Coerce)));
            Assert.AreEqual("Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToClass<S>(PhpValue))", PlanText(Resolve(typeof(object), new TargetType<Type>(typeof(S), false), ConversionMode.Coerce)));
            Assert.AreEqual("ReferenceCast", PlanText(Resolve(typeof(S), new TargetType<Type>(typeof(object), false), ConversionMode.Coerce)));

            // casts never check declared types
            Assert.AreEqual("Identity", PlanText(Resolve(phpvalue, new TargetType<Type>(phpvalue, false, new[] { typeof(long), typeof(string) }), ConversionMode.Cast)));
        }

        /// <summary>Type facts with extra conversion methods, to test the resolver's rules on a method set that is not the real one.</summary>
        sealed class ExtraFacts : ITypeFacts<Type, MethodInfo>
        {
            readonly ConversionMethod<Type, MethodInfo>[] _methods;
            public ExtraFacts(params ConversionMethod<Type, MethodInfo>[] extra) => _methods = RuntimeTypeFacts.Instance.ConversionMethods.Concat(extra).ToArray();
            public ExtraFacts(IEnumerable<ConversionMethod<Type, MethodInfo>> methods) => _methods = methods.ToArray();
            public Type PhpValue => typeof(PhpValue);
            public IReadOnlyList<ConversionMethod<Type, MethodInfo>> ConversionMethods => _methods;
            public PhpKind Classify(Type type) => RuntimeTypeFacts.Instance.Classify(type);
            public bool IsAssignableTo(Type from, Type to) => RuntimeTypeFacts.Instance.IsAssignableTo(from, to);
            public bool IsReferenceType(Type type) => RuntimeTypeFacts.Instance.IsReferenceType(type);
            public MethodInfo MakeGeneric(MethodInfo definition, Type typeArgument) => RuntimeTypeFacts.Instance.MakeGeneric(definition, typeArgument);
            public IReadOnlyList<ConversionMethod<Type, MethodInfo>> Operators(Type type) => RuntimeTypeFacts.Instance.Operators(type);
            public string PhpTypeName(Type type) => RuntimeTypeFacts.Instance.PhpTypeName(type);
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
            // a variant for PHP 7.x only: picked below 8.0; at 8.0 and later it does not apply
            var variant = Variant("CoerceToLong_Php7", null, "7.4");
            var real = typeof(Conversions).GetMethod(nameof(Conversions.CoerceToLong), new[] { typeof(PhpValue) });
            var both = new ExtraFacts(variant);

            // the real CoerceToLong has no version bound, so at 7.4 both apply: an error in the method set
            Assert.ThrowsException<AmbiguousConversionException>(() => Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, new Version(7, 4), both));
            Assert.AreEqual(real, Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, new Version(8, 4), both).Method);

            // with the 8.x body bounded as well, each version gets its own
            var php8 = new ConversionMethod<Type, MethodInfo>(real, real.Name, typeof(long), typeof(PhpValue), false, false, false, new Version(8, 0), null);
            var bounded = new ExtraFacts(RuntimeTypeFacts.Instance.ConversionMethods.Where(m => m.Method != real).Append(php8).Append(variant));

            Assert.AreEqual(variant.Method, Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, new Version(7, 4), bounded).Method);
            Assert.AreEqual(real, Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, new Version(8, 0), bounded).Method);

            // no language version: the latest, methods with an upper bound do not apply
            Assert.AreEqual(real, Resolve(typeof(PhpValue), new TargetType<Type>(typeof(long), false), ConversionMode.Coerce, null, bounded).Method);
        }
    }
}
