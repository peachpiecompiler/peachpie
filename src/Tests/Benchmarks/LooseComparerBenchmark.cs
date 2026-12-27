using System;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Library routines comparing values loosely (in_array, array_search, sort with SORT_REGULAR, max), in a module compiled for PHP 8.4.
    /// They take the comparer from the Context (<c>ctx.LooseComparer()</c>), they used <c>PhpComparer.Default</c> before.
    /// </summary>
    [MemoryDiagnoser]
    public class LooseComparerBenchmark
    {
        const string Code = @"<?php
function f_in_array($x, $a) { return in_array($x, $a); }
function f_array_search($x, $a) { return array_search($x, $a); }
function f_sort($a) { sort($a); return $a; }
function f_max($a) { return max($a); }
";

        Context _ctx;
        Func<Context, PhpValue, PhpValue, PhpValue> _inArray, _arraySearch;
        Func<Context, PhpValue, PhpValue> _sort, _max;

        readonly PhpValue _needle = "0"; // the last element, a string compared with ints
        readonly PhpValue _intNeedle = 0; // the last element, an int compared with ints
        readonly PhpValue _array = PhpValue.Create(new PhpArray(Enumerable.Range(0, 16).Reverse().Select(i => PhpValue.Create(i))));

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();
            _ctx.Output = TextWriter.Null;
            _ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute("8.4", shortOpenTag: false);

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                LanguageVersion = new Version(8, 4),
                Location = new Location(Path.Combine(Path.GetTempPath(), "loose_comparer.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _inArray = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>("f_in_array");
            _arraySearch = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>("f_array_search");
            _sort = Bind<Func<Context, PhpValue, PhpValue>>("f_sort");
            _max = Bind<Func<Context, PhpValue, PhpValue>>("f_max");
        }

        /// <summary>A delegate of the compiled function; its return type may differ between builds, so the result is converted to PhpValue.</summary>
        T Bind<T>(string name) where T : Delegate
        {
            var method = _ctx.GetDeclaredFunction(name).Methods[0];
            var ps = method.GetParameters().Select(p => System.Linq.Expressions.Expression.Parameter(p.ParameterType, p.Name)).ToArray();
            var call = System.Linq.Expressions.Expression.Call((System.Reflection.MethodInfo)method, ps);
            var body = call.Type == typeof(PhpValue) ? (System.Linq.Expressions.Expression)call : System.Linq.Expressions.Expression.Convert(call, typeof(PhpValue));
            return System.Linq.Expressions.Expression.Lambda<T>(body, ps).Compile();
        }

        [GlobalCleanup]
        public void Cleanup() => _ctx.Dispose();

        [Benchmark] public PhpValue InArray_Last() => _inArray(_ctx, _needle, _array);
        [Benchmark] public PhpValue ArraySearch_Last() => _arraySearch(_ctx, _needle, _array);
        [Benchmark] public PhpValue InArray_LastInt() => _inArray(_ctx, _intNeedle, _array);
        [Benchmark] public PhpValue ArraySearch_LastInt() => _arraySearch(_ctx, _intNeedle, _array);
        [Benchmark] public PhpValue Sort_16() => _sort(_ctx, _array);
        [Benchmark] public PhpValue Max_16() => _max(_ctx, _array);
    }
}
