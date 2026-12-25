using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Dynamic;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// A library routine with <c>[return: CastToFalse]</c> called dynamically (the binder, <c>callsite == 0</c>),
    /// for each return type the binder turns into <c>false</c>. The bound call holds the PHP 7 branch, whose argument
    /// conversion may throw inside a try block; the tree has to compile (#1291) at both language levels.
    /// No library routine returns <c>Nullable&lt;T&gt;</c> with <c>[return: CastToFalse]</c> today; this covers that case.
    /// </summary>
    [TestClass]
    public class DynamicCastToFalseTests
    {
        public static class Lib
        {
            [return: CastToFalse]
            public static PhpString PhpStringOrFalse(PhpString s, int n) => n < 0 ? default : new PhpString(s.ToString(Encoding) + n);

            [return: CastToFalse]
            public static string StringOrFalse(string s, int n) => n < 0 ? null : s + n;

            [return: CastToFalse]
            public static int IntOrFalse(int n) => n;

            [return: CastToFalse]
            public static double DoubleOrFalse(int n) => n;

            [return: CastToFalse]
            public static long? NullableOrFalse(int n) => n < 0 ? (long?)null : n * 2;

            static System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
        }

        static PhpValue Call(string name, string language, params PhpValue[] args)
        {
            using var ctx = Context.CreateEmpty();
            ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute(language, false);

            var callable = BinderHelpers.BindToPhpCallable(new[] { typeof(Lib).GetMethod(name) });
            return callable(ctx, args);
        }

        [DataTestMethod]
        [DataRow("8.0")]
        [DataRow("7.4")]
        public void Values(string language)
        {
            Assert.AreEqual("ab1", Call(nameof(Lib.PhpStringOrFalse), language, "ab", 1L).ToString());
            Assert.IsTrue(Call(nameof(Lib.PhpStringOrFalse), language, "ab", -1L).IsFalse);

            Assert.AreEqual("ab1", Call(nameof(Lib.StringOrFalse), language, "ab", 1L).ToString());
            Assert.IsTrue(Call(nameof(Lib.StringOrFalse), language, "ab", -1L).IsFalse);

            Assert.AreEqual(3L, Call(nameof(Lib.IntOrFalse), language, 3L).ToLong());
            Assert.IsTrue(Call(nameof(Lib.IntOrFalse), language, -1L).IsFalse);

            Assert.AreEqual(3.0, Call(nameof(Lib.DoubleOrFalse), language, 3L).ToDouble());
            Assert.IsTrue(Call(nameof(Lib.DoubleOrFalse), language, -1L).IsFalse);

            Assert.AreEqual(6L, Call(nameof(Lib.NullableOrFalse), language, 3L).ToLong());
            Assert.IsTrue(Call(nameof(Lib.NullableOrFalse), language, -1L).IsFalse);
        }

        [TestMethod]
        public void FailedArgument_Php7()
        {
            // PHP 7: the argument does not convert, the warning instead of the call, NULL
            foreach (var name in new[] { nameof(Lib.PhpStringOrFalse), nameof(Lib.StringOrFalse) })
            {
                Assert.IsTrue(Call(name, "7.4", "ab", "x").IsNull, name);
            }

            foreach (var name in new[] { nameof(Lib.IntOrFalse), nameof(Lib.DoubleOrFalse), nameof(Lib.NullableOrFalse) })
            {
                Assert.IsTrue(Call(name, "7.4", "x").IsNull, name);
            }
        }

        [TestMethod]
        public void FailedArgument_Php8()
        {
            foreach (var name in new[] { nameof(Lib.IntOrFalse), nameof(Lib.DoubleOrFalse), nameof(Lib.NullableOrFalse) })
            {
                try
                {
                    Call(name, "8.0", "x");
                    Assert.Fail(name);
                }
                catch (Exception e) when (!(e is AssertFailedException))
                {
                    Assert.AreEqual("TypeError", e.GetType().Name, name);
                }
            }
        }
    }
}
