using System;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Library routines and constructors called at run time (callsite 0: $f(), call_user_func, new $c): one bound delegate per routine for all Contexts,
    /// whose PHP 7 arm is a second delegate compiled on the first call from a PHP 7.x Context (#1294).
    /// <c>BoundDelegate</c> calls the routine's bound delegate directly, without the name lookup and the callback allocation around it.
    /// </summary>
    [MemoryDiagnoser]
    public class DynamicBoundDelegateBenchmark
    {
        const string Code = @"<?php
function dyn($f, $v) { return $f($v); }
function cuf($f, $v) { return call_user_func($f, $v); }
function cuf_method($o, $v) { return call_user_func([$o, 'seek'], $v); }
function new_dyn($c, $v) { return new $c($v); }
function make_iterator() { return new ArrayIterator([1, 2, 3]); }
";

        Context _ctx74, _ctx84;
        Func<Context, PhpValue, PhpValue, PhpValue> _dyn74, _cuf74, _method74, _new74, _dyn84, _cuf84, _method84, _new84;
        PhpCallable _strlen;
        PhpValue _iterator74, _iterator84;

        readonly PhpValue _string = "abc", _one = 1L, _three = 3L, _strlenName = "strlen", _fixedArray = "SplFixedArray";
        readonly PhpValue[] _args = new PhpValue[] { "abc" };

        [GlobalSetup]
        public void Setup()
        {
            _ctx74 = Create("7.4", new Version(7, 4));
            _ctx84 = Create("8.4", new Version(8, 4));

            _dyn74 = Bind(_ctx74, "dyn"); _cuf74 = Bind(_ctx74, "cuf"); _method74 = Bind(_ctx74, "cuf_method"); _new74 = Bind(_ctx74, "new_dyn");
            _dyn84 = Bind(_ctx84, "dyn"); _cuf84 = Bind(_ctx84, "cuf"); _method84 = Bind(_ctx84, "cuf_method"); _new84 = Bind(_ctx84, "new_dyn");

            _strlen = _ctx84.GetDeclaredFunction("strlen").PhpCallable; // the same delegate for both Contexts
            _iterator74 = _ctx74.Call("make_iterator");
            _iterator84 = _ctx84.Call("make_iterator");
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
                Location = new Location(Path.Combine(Path.GetTempPath(), "dynamic_bound_delegate_" + level + ".php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(ctx, ctx.Globals, null); // declares the functions
            return ctx;
        }

        /// <summary>A delegate of the compiled function; its return type differs between builds, so the result is converted to PhpValue.</summary>
        static Func<Context, PhpValue, PhpValue, PhpValue> Bind(Context ctx, string name)
        {
            var method = ctx.GetDeclaredFunction(name).Methods[0];
            var ps = method.GetParameters().Select(p => System.Linq.Expressions.Expression.Parameter(p.ParameterType, p.Name)).ToArray();
            var call = System.Linq.Expressions.Expression.Call((System.Reflection.MethodInfo)method, ps);
            var body = call.Type == typeof(PhpValue) ? (System.Linq.Expressions.Expression)call
                : call.Type.IsValueType ? (System.Linq.Expressions.Expression)System.Linq.Expressions.Expression.Convert(call, typeof(PhpValue))
                : System.Linq.Expressions.Expression.Call(typeof(PhpValue).GetMethod(nameof(PhpValue.FromClass)), call);
            return System.Linq.Expressions.Expression.Lambda<Func<Context, PhpValue, PhpValue, PhpValue>>(body, ps).Compile();
        }

        [GlobalCleanup]
        public void Cleanup() { _ctx74.Dispose(); _ctx84.Dispose(); }

        // strlen's bound delegate called directly: PhpRoutineInfo.PhpCallable(ctx, ["abc"])
        [Benchmark] public PhpValue Php84_BoundDelegate() => _strlen(_ctx84, _args);
        [Benchmark] public PhpValue Php74_BoundDelegate() => _strlen(_ctx74, _args);

        // $f = 'strlen'; $f($v) and call_user_func($f, $v)
        [Benchmark] public PhpValue Php84_Dynamic() => _dyn84(_ctx84, _strlenName, _string);
        [Benchmark] public PhpValue Php84_CallUserFunc() => _cuf84(_ctx84, _strlenName, _string);
        [Benchmark] public PhpValue Php74_Dynamic() => _dyn74(_ctx74, _strlenName, _string);
        [Benchmark] public PhpValue Php74_CallUserFunc() => _cuf74(_ctx74, _strlenName, _string);

        // a library method: call_user_func([$o, 'seek'], 1) with an ArrayIterator
        [Benchmark] public PhpValue Php84_LibraryMethod() => _method84(_ctx84, _iterator84, _one);
        [Benchmark] public PhpValue Php74_LibraryMethod() => _method74(_ctx74, _iterator74, _one);

        // a library constructor: new $c(3) with $c = 'SplFixedArray'
        [Benchmark] public PhpValue Php84_NewLibraryClass() => _new84(_ctx84, _fixedArray, _three);
        [Benchmark] public PhpValue Php74_NewLibraryClass() => _new74(_ctx74, _fixedArray, _three);
    }
}
