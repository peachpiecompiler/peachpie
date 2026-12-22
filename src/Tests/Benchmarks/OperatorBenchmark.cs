using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Operators on a <see cref="PhpValue"/> operand whose CLR type could hold an array:
    /// the compiler emits Operators.ShiftLeftAsLong/BitAndAsLong/UnaryMinus/UnaryPlus (array operand: TypeError)
    /// where it emitted PhpValue.ToLong()/Convert.ToNumber() before.
    /// </summary>
    [MemoryDiagnoser]
    public class OperatorBenchmark
    {
        const string Code = @"<?php
function shl($a) { return $a << 2; }
function band($a) { return $a & 0xff; }
function cshl($a) { $a <<= 3; return $a; }
function neg($a) { return -$a; }
function pls($a) { return +$a; }
function sub($a) { return $a - 1; }
function lshl($a) { return 5 << $a; }
function iand($a) { $i = (int)PHP_INT_SIZE; return $i & $a; }
function band2($a) { $b = $a; return $a & $b; }
";

        Context _ctx;
        Func<Context, PhpValue, PhpValue> _shl, _band, _cshl, _neg, _pls, _sub, _lshl, _iand, _band2;

        readonly PhpValue _long = 5, _numstr = "5", _double = 5.0;

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                Location = new Location(Path.Combine(Path.GetTempPath(), "operators.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _shl = Bind("shl");
            _band = Bind("band");
            _cshl = Bind("cshl");
            _neg = Bind("neg");
            _pls = Bind("pls");
            _sub = Bind("sub");
            _lshl = Bind("lshl");
            _iand = Bind("iand");
            _band2 = Bind("band2");
        }

        Func<Context, PhpValue, PhpValue> Bind(string name)
        {
            var method = _ctx.GetDeclaredFunction(name).Methods[0];
            // compiled return types differ (long, PhpNumber, PhpValue); box the result to PhpValue
            if (method.ReturnType == typeof(long)) { var d = (Func<Context, PhpValue, long>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, long>), method); return (c, v) => d(c, v); }
            if (method.ReturnType == typeof(PhpNumber)) { var d = (Func<Context, PhpValue, PhpNumber>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpNumber>), method); return (c, v) => d(c, v).ToPhpValue(); }
            if (method.ReturnType == typeof(PhpValue)) { return (Func<Context, PhpValue, PhpValue>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue>), method); }
            throw new NotSupportedException(name + ": " + method.ReturnType);
        }

        [GlobalCleanup]
        public void Cleanup() => _ctx.Dispose();

        [Benchmark] public PhpValue ShiftLeft_Int() => _shl(_ctx, _long);
        [Benchmark] public PhpValue ShiftLeft_Float() => _shl(_ctx, _double);
        [Benchmark] public PhpValue ShiftLeft_NumericString() => _shl(_ctx, _numstr);
        [Benchmark] public PhpValue BitAnd_Int() => _band(_ctx, _long);
        [Benchmark] public PhpValue ShiftLeftAssign_Int() => _cshl(_ctx, _long);
        [Benchmark] public PhpValue Minus_Int() => _neg(_ctx, _long);
        [Benchmark] public PhpValue Minus_NumericString() => _neg(_ctx, _numstr);
        [Benchmark] public PhpValue Plus_Float() => _pls(_ctx, _double);
        [Benchmark] public long Direct_ToLong() => _long.ToLong() & 255;
        [Benchmark] public long Direct_BitAndAsLong() => Operators.BitAndAsLong(_long, 255L);
        [Benchmark] public long Direct_BitAndAsLong_Values() => Operators.BitAndAsLong(_long, (PhpValue)255);
        [Benchmark] public PhpValue Sub_Int() => _sub(_ctx, _long);
        [Benchmark] public PhpValue IntShiftLeft_Int() => _lshl(_ctx, _long);
        [Benchmark] public PhpValue IntBitAnd_Int() => _iand(_ctx, _long);
        [Benchmark] public PhpValue BitAndValues_Int() => _band2(_ctx, _long);
    }
}
