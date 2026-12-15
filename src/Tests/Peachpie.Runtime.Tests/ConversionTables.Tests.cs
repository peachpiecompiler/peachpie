using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Reflection;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// Checks the cast, coercive and strict conversion bodies against the tables generated from real PHP
    /// (<c>ConversionTables.php</c> -> <c>ConversionTables.Generated.cs</c>).
    /// </summary>
    [TestClass]
    public partial class ConversionTablesTest
    {
        /// <summary>Same as <c>class S { function __toString() { return "7"; } }</c>.</summary>
        sealed class S
        {
            public override string ToString() => "7";
        }

        static readonly PhpResource Resource = new PhpResource("stream");

        internal static string Describe(object result) => result switch
        {
            long l => "i:" + l.ToString(),
            double d => "d:" + BitConverter.DoubleToInt64Bits(d).ToString(),
            bool b => b ? "b:1" : "b:0",
            string s => "s:" + s.Replace("#" + Resource.Id.ToString(), "#<id>"),
            PhpArray a => "a:" + a.Count.ToString(),
            null => "?NULL",
            _ => "?" + result.GetType().Name,
        };

        static Func<PhpValue, object> Conversion(string table, Context ctx) => table switch
        {
            "Cast_Long" => v => (long)v,
            "Cast_Double" => v => (double)v,
            "Cast_String" => v => Conversions.CastToString(v, ctx),
            "Cast_Boolean" => v => (bool)v,
            "Coerce_Long" => v => Conversions.CoerceToLong(v),
            "Coerce_Double" => v => Conversions.CoerceToDouble(v),
            "Coerce_String" => v => Conversions.CoerceToString(v, ctx),
            "Coerce_Boolean" => v => Conversions.CoerceToBoolean(v),
            "Coerce_PhpArray" => v => Conversions.CoerceToPhpArray(v),
            "Strict_Long" => v => Conversions.StrictToLong(v),
            "Strict_Double" => v => Conversions.StrictToDouble(v),
            "Strict_String" => v => Conversions.StrictToString(v, ctx),
            "Strict_Boolean" => v => Conversions.StrictToBoolean(v),
            "Strict_PhpArray" => v => Conversions.StrictToPhpArray(v),
            _ => null, // tested through the resolver only (ConversionResolverTest)
        };

        [TestMethod]
        public void ConversionTablesMatchPhp()
        {
            using var ctx = Context.CreateEmpty();
            var failures = new List<string>();
            int count = 0;

            foreach (var (table, expected) in Tables)
            {
                Assert.AreEqual(Values.Length, expected.Length, table);
                var conv = Conversion(table, ctx);
                if (conv == null) continue;

                for (int i = 0; i < Values.Length; i++)
                {
                    string actual;
                    try
                    {
                        actual = Describe(conv(Values[i].Value()));
                    }
                    catch (Exception ex)
                    {
                        actual = "!" + ex.GetType().Name;
                    }

                    if (Values[i].Label == "resource")
                    {
                        // resource ids differ between PHP and the test
                        if (actual == "i:" + Resource.Id.ToString()) actual = "i:<id>";
                        if (actual == Describe((double)Resource.Id)) actual = "d:<id>";
                    }

                    count++;
                    if (actual != expected[i])
                    {
                        failures.Add($"{table}({Values[i].Label}): expected {expected[i]}, got {actual}");
                    }
                }
            }

            Assert.AreEqual(0, failures.Count, $"{failures.Count} of {count} conversions differ from PHP:\n" + string.Join("\n", failures));
        }

        [TestMethod]
        public void FormatDouble()
        {
            // serialize_precision = -1 (var_dump, var_export), values from PHP 8.4
            Assert.AreEqual("0.30000000000000004", Conversions.FormatDouble(0.1 + 0.2, -1));
            Assert.AreEqual("1.0E+20", Conversions.FormatDouble(1e20, -1));
            Assert.AreEqual("1.0E-5", Conversions.FormatDouble(1e-5, -1));
            Assert.AreEqual("0.0001", Conversions.FormatDouble(0.0001, -1));
            Assert.AreEqual("1000000000000000", Conversions.FormatDouble(1e15, -1));
            Assert.AreEqual("1234567890123456", Conversions.FormatDouble(1234567890123456.0, -1));
            Assert.AreEqual("2.5E-7", Conversions.FormatDouble(2.5e-7, -1));
            Assert.AreEqual("-0", Conversions.FormatDouble(-0.0, -1));
            Assert.AreEqual("1.5", Conversions.FormatDouble(1.5, -1));
        }

        /// <summary>A plain CLR type (not a PHP class) that does not override <see cref="object.ToString"/>.</summary>
        sealed class PlainClr { }

        [TestMethod]
        public void ObjectWithoutToString()
        {
            using var ctx = Context.CreateEmpty();

            // plain CLR object: converts with object.ToString(), as before the redesign
            var clr = new PlainClr();
            Assert.AreEqual(typeof(PlainClr).ToString(), Conversions.CastToString(clr));
            Assert.AreEqual(typeof(PlainClr).ToString(), Conversions.CastToString(PhpValue.FromClass(clr), ctx));
            Assert.AreEqual(typeof(PlainClr).ToString(), Conversions.CoerceToString(PhpValue.FromClass(clr), ctx));

            // PHP class without __toString(): (string) throws Error, a string parameter throws TypeError (PHP 8.4)
            var std = new stdClass();
            Assert.AreEqual("Error", ThrownPhpClass(() => Conversions.CastToString(std)));
            Assert.AreEqual("TypeError", ThrownPhpClass(() => Conversions.CoerceToString(PhpValue.FromClass(std), ctx)));
        }

        static string ThrownPhpClass(Action action)
        {
            try
            {
                action();
                return "(nothing thrown)";
            }
            catch (Exception e)
            {
                return e.GetType().GetPhpTypeInfo().Name;
            }
        }
    }
}
