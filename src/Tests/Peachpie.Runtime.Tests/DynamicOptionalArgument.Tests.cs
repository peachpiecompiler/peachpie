using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Dynamic;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// A library routine with overloads that differ in an optional parameter, called dynamically (the binder, <c>callsite == 0</c>).
    /// An optional argument is converted in the call's argument list for the overload that is called (#1292),
    /// so the conversion for another overload neither raises its warning or TypeError nor shares its converted value.
    /// No library routine has such overloads today (Spl's LimitIterator and CachingIterator <c>__construct</c> methods
    /// differ in the optional parameter but cannot be called by name); these test routines cover the case.
    /// </summary>
    [TestClass]
    public class DynamicOptionalArgumentTests
    {
        public static class Lib
        {
            // the second argument converts to string, not to long: an array first argument picks the first overload
            public static string Choose(PhpArray a, string s = "d") => "array " + s;
            public static string Choose(string a, long n = 0) => "string " + n;

            // the same default text ("NULL") at the same index, different parameter types
            public static string Same(PhpArray a, string s = null) => "array " + (s ?? "null");
            public static string Same(string a, PhpArray b = null) => "string " + (b == null ? "null" : b.Count.ToString());
        }

        static PhpValue Call(string name, string language, params PhpValue[] args)
        {
            using var ctx = Context.CreateEmpty();
            ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute(language, false);

            var callable = BinderHelpers.BindToPhpCallable(typeof(Lib).GetMethods().Where(m => m.Name == name).ToArray());
            return callable(ctx, args);
        }

        [DataTestMethod]
        [DataRow("8.0")]
        [DataRow("7.4")]
        public void OptionalConvertedForTheCalledOverloadOnly(string language)
        {
            // "x" does not convert to long (the other overload): no warning (PHP 7: NULL instead of the call), no TypeError (PHP 8)
            Assert.AreEqual("array x", Call(nameof(Lib.Choose), language, PhpValue.Create(new PhpArray()), "x").ToString());
            Assert.AreEqual("array d", Call(nameof(Lib.Choose), language, PhpValue.Create(new PhpArray())).ToString());
            Assert.AreEqual("string 2", Call(nameof(Lib.Choose), language, "abc", 2L).ToString());
            Assert.AreEqual("string 0", Call(nameof(Lib.Choose), language, "abc").ToString());
        }

        [DataTestMethod]
        [DataRow("8.0")]
        [DataRow("7.4")]
        public void SameDefaultTextDifferentTypes(string language)
        {
            Assert.AreEqual("array x", Call(nameof(Lib.Same), language, PhpValue.Create(new PhpArray()), "x").ToString());
            Assert.AreEqual("array null", Call(nameof(Lib.Same), language, PhpValue.Create(new PhpArray())).ToString());
            Assert.AreEqual("string 1", Call(nameof(Lib.Same), language, "abc", PhpValue.Create(PhpArray.New((PhpValue)1L))).ToString());
            Assert.AreEqual("string null", Call(nameof(Lib.Same), language, "abc").ToString());
        }
    }
}
