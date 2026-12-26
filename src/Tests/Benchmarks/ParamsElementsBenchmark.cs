using System;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Library routines with a params array (array_merge, array_map: params PhpArray[]) called with untyped arguments, directly and by $f(),
    /// in modules compiled for PHP 8.4 and 7.4 with a Context of the same level. The elements are converted as arguments (#1238 (a1)), they were cast before.
    /// </summary>
    [MemoryDiagnoser]
    public class ParamsElementsBenchmark
    {
        const string Code = @"<?php
function merge($a, $b) { return array_merge($a, $b); }
function merge_dyn($f, $a, $b) { return $f($a, $b); }
function map2($a, $b) { return array_map('max', $a, $b); }
function map2_dyn($f, $a, $b) { return $f('max', $a, $b); }
";

        Context _ctx74, _ctx84;
        Func<Context, PhpValue, PhpValue, PhpValue> _merge74, _merge84, _map74, _map84;
        Func<Context, PhpValue, PhpValue, PhpValue, PhpValue> _mergeDyn74, _mergeDyn84, _mapDyn74, _mapDyn84;

        readonly PhpValue _a = PhpValue.Create(new PhpArray { 1, 2 }), _b = PhpValue.Create(new PhpArray { 3 }), _merge = "array_merge", _map = "array_map";

        [GlobalSetup]
        public void Setup()
        {
            _ctx74 = Create("7.4", new Version(7, 4));
            _ctx84 = Create("8.4", new Version(8, 4));

            _merge74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx74, "merge");
            _merge84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "merge");
            _map74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx74, "map2");
            _map84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "map2");
            _mergeDyn74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue, PhpValue>>(_ctx74, "merge_dyn");
            _mergeDyn84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue, PhpValue>>(_ctx84, "merge_dyn");
            _mapDyn74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue, PhpValue>>(_ctx74, "map2_dyn");
            _mapDyn84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue, PhpValue>>(_ctx84, "map2_dyn");
        }

        static Context Create(string level, Version version)
        {
            var ctx = Context.CreateEmpty();
            ctx.Output = TextWriter.Null;
            ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute(level, shortOpenTag: false);

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                LanguageVersion = version,
                Location = new Location(Path.Combine(Path.GetTempPath(), "params_elements_" + level + ".php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(ctx, ctx.Globals, null); // declares the functions
            return ctx;
        }

        /// <summary>A delegate of the compiled function; its return type may differ between builds, so the result is converted to PhpValue.</summary>
        static T Bind<T>(Context ctx, string name) where T : Delegate
        {
            var method = ctx.GetDeclaredFunction(name).Methods[0];
            var ps = method.GetParameters().Select(p => System.Linq.Expressions.Expression.Parameter(p.ParameterType, p.Name)).ToArray();
            var call = System.Linq.Expressions.Expression.Call((System.Reflection.MethodInfo)method, ps);
            var body = call.Type == typeof(PhpValue) ? (System.Linq.Expressions.Expression)call : System.Linq.Expressions.Expression.Convert(call, typeof(PhpValue));
            return System.Linq.Expressions.Expression.Lambda<T>(body, ps).Compile();
        }

        [GlobalCleanup]
        public void Cleanup() { _ctx74.Dispose(); _ctx84.Dispose(); }

        [Benchmark] public PhpValue Php84_ArrayMerge_Values() => _merge84(_ctx84, _a, _b);
        [Benchmark] public PhpValue Php84_ArrayMerge_Values_Dynamic() => _mergeDyn84(_ctx84, _merge, _a, _b);
        [Benchmark] public PhpValue Php84_ArrayMap_TwoArrays() => _map84(_ctx84, _a, _b);
        [Benchmark] public PhpValue Php84_ArrayMap_TwoArrays_Dynamic() => _mapDyn84(_ctx84, _map, _a, _b);
        [Benchmark] public PhpValue Php74_ArrayMerge_Values() => _merge74(_ctx74, _a, _b);
        [Benchmark] public PhpValue Php74_ArrayMerge_Values_Dynamic() => _mergeDyn74(_ctx74, _merge, _a, _b);
        [Benchmark] public PhpValue Php74_ArrayMap_TwoArrays() => _map74(_ctx74, _a, _b);
        [Benchmark] public PhpValue Php74_ArrayMap_TwoArrays_Dynamic() => _mapDyn74(_ctx74, _map, _a, _b);
    }
}
