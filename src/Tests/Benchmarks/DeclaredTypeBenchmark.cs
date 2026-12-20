using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// The entry check of a compiled routine with a declared type narrower than its <see cref="PhpValue"/> parameter (#1218):
    /// a value that already has the declared type, and one that is converted.
    /// The routines are called directly (as a coercive caller calls them, passing the PhpValue), and once through <c>call_user_func</c> from a strict file.
    /// </summary>
    [MemoryDiagnoser]
    public class DeclaredTypeBenchmark
    {
        const string Code = @"<?php
declare(strict_types=1);
function f(?int $x) { return $x; }
function g(int|string $x) { return $x; }
function cuf($v) { return call_user_func('f', $v); }
";

        Context _ctx;
        Func<Context, PhpValue, PhpValue> _f, _g, _cuf;

        readonly PhpValue _long = 5, _null = PhpValue.Null, _numstr = "5", _str = "a", _double = 5.0;

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                Location = new Location(Path.Combine(Path.GetTempPath(), "declared_types.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _f = Bind("f");
            _g = Bind("g");
            _cuf = Bind("cuf");
        }

        Func<Context, PhpValue, PhpValue> Bind(string name)
        {
            var method = _ctx.GetDeclaredFunction(name).Methods[0];
            return (Func<Context, PhpValue, PhpValue>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue>), method);
        }

        [GlobalCleanup]
        public void Cleanup() => _ctx.Dispose();

        [Benchmark] public PhpValue F_Int() => _f(_ctx, _long);
        [Benchmark] public PhpValue F_Null() => _f(_ctx, _null);
        [Benchmark] public PhpValue F_NumericString() => _f(_ctx, _numstr);
        [Benchmark] public PhpValue G_Int() => _g(_ctx, _long);
        [Benchmark] public PhpValue G_String() => _g(_ctx, _str);
        [Benchmark] public PhpValue G_Float() => _g(_ctx, _double);
        [Benchmark] public PhpValue CallUserFunc_F_Int_Strict() => _cuf(_ctx, _long);
    }
}
