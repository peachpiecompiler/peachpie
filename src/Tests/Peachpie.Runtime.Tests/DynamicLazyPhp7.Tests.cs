using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Dynamic;
using Pchp.Core.Reflection;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// A library routine or constructor bound with no known call site (<c>callsite == 0</c>: callbacks, <c>call_user_func</c>, <c>$f()</c>, <c>new $c</c>, reflection)
    /// is one delegate for all Contexts; its PHP 7 arm is a second delegate compiled on the first call from a PHP 7 Context (#1294).
    /// The shared delegate called with an 8.4, a 7.4 and an 8.4 Context again gives each time what a delegate bound for that level alone gives,
    /// and the PHP 7 delegate is not compiled before the first 7.4 call.
    /// </summary>
    [TestClass]
    public class DynamicLazyPhp7Tests
    {
        public static class Lib
        {
            public static long Twice(long n) => n * 2;
        }

        public sealed class Obj
        {
            public long Twice(long n) => n * 2;
        }

        public sealed class Ctor
        {
            public readonly long N;
            public Ctor(long n) { N = n; }
        }

        static Context Create(string language)
        {
            var ctx = Context.CreateEmpty();
            ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute(language, false);
            return ctx;
        }

        /// <summary>The result, or the exception's type and message.</summary>
        static string Outcome(Func<object> call)
        {
            try
            {
                var value = call();
                return value is PhpValue v ? (v.IsNull ? "NULL" : v.ToString()) : value is Ctor c ? "Ctor(" + c.N + ")" : value?.ToString() ?? "null";
            }
            catch (Exception e)
            {
                return e.GetType().Name + ": " + e.Message;
            }
        }

        /// <summary>The PHP 7 holders the bound delegate's closure keeps.</summary>
        static bool[] Php7Compiled(Delegate d)
        {
            // the compiled lambda's System.Runtime.CompilerServices.Closure (not in the reference assemblies)
            var constants = d.Target?.GetType().GetField("Constants")?.GetValue(d.Target) as object[] ?? Array.Empty<object>();
            return constants
                .Where(c => c != null && c.GetType().IsGenericType && c.GetType().GetGenericTypeDefinition() == typeof(LazyPhp7Delegate<>))
                .Select(c => (bool)c.GetType().GetProperty("IsCompiled", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(c))
                .ToArray();
        }

        static void Sequence<TDelegate>(Func<TDelegate> bind, Func<TDelegate, Context, PhpValue, object> call) where TDelegate : Delegate
        {
            var shared = bind();
            Assert.AreEqual(1, Php7Compiled(shared).Length, "one PHP 7 arm, kept lazy");

            foreach (var arg in new PhpValue[] { "x", PhpValue.Create(new PhpArray()), "3", 3L })
            {
                // what a delegate bound for one level alone gives (the same binder, its own delegate)
                string Expected(string language)
                {
                    using var ctx = Create(language);
                    return Outcome(() => call(bind(), ctx, arg));
                }

                string Shared(string language)
                {
                    using var ctx = Create(language);
                    return Outcome(() => call(shared, ctx, arg));
                }

                var e84 = Expected("8.4");
                var e74 = Expected("7.4");

                Assert.AreEqual(e84, Shared("8.4"), "8.4 " + arg);
                Assert.AreEqual(e74, Shared("7.4"), "7.4 " + arg);
                Assert.IsTrue(Php7Compiled(shared)[0], "compiled after a 7.4 call");
                Assert.AreEqual(e84, Shared("8.4"), "8.4 again " + arg);
            }
        }

        static void NotCompiledBefore7<TDelegate>(TDelegate d, Action<TDelegate, Context> call) where TDelegate : Delegate
        {
            using (var ctx = Create("8.4")) { try { call(d, ctx); } catch (Exception) { } }
            Assert.IsFalse(Php7Compiled(d).Single(), "not compiled by an 8.4 call");
            using (var ctx = Create("7.4")) { try { call(d, ctx); } catch (Exception) { } }
            Assert.IsTrue(Php7Compiled(d).Single(), "compiled by the first 7.4 call");
        }

        static PhpCallable BindCallable() => BinderHelpers.BindToPhpCallable(new[] { typeof(Lib).GetMethod(nameof(Lib.Twice)) });

        static PhpInvokable BindInvokable() => BinderHelpers.BindToPhpInvokable(new[] { typeof(Obj).GetMethod(nameof(Obj.Twice)) });

        static TObjectCreator BindCreator() => BinderHelpers.BindToCreator(typeof(Ctor), typeof(Ctor).GetConstructors());

        [TestMethod]
        public void Callable_84_74_84()
        {
            NotCompiledBefore7(BindCallable(), (d, ctx) => d(ctx, PhpValue.Create("x")));
            Sequence(BindCallable, (d, ctx, arg) => d(ctx, arg));
        }

        [TestMethod]
        public void Invokable_84_74_84()
        {
            NotCompiledBefore7(BindInvokable(), (d, ctx) => d(ctx, new Obj(), PhpValue.Create("x")));
            Sequence(BindInvokable, (d, ctx, arg) => d(ctx, new Obj(), arg));
        }

        [TestMethod]
        public void Creator_84_74_84()
        {
            NotCompiledBefore7(BindCreator(), (d, ctx) => d(ctx, PhpValue.Create("x")));
            Sequence(BindCreator, (d, ctx, arg) => d(ctx, arg));
        }

        [TestMethod]
        public void Levels()
        {
            // the outcomes the sequence compares, so a silent change of either level shows here
            string Run(string language, PhpValue arg)
            {
                using var ctx = Create(language);
                return Outcome(() => BindCallable()(ctx, arg));
            }

            Assert.AreEqual("6", Run("8.4", "3"));
            Assert.AreEqual("6", Run("7.4", "3"));
            StringAssert.StartsWith(Run("8.4", "x"), "TypeError");
            Assert.AreEqual("NULL", Run("7.4", "x"));
        }
    }
}
