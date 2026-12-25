using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Operators on untyped operands (no array at run time) in a module compiled for PHP 7.4 and 8.4.
    /// At 7.x the compiler emits Operators.*Php7 when an operand may be an array (#1264); 8.x code is unchanged.
    /// </summary>
    [MemoryDiagnoser]
    public class Php7ArrayOperandBenchmark
    {
        const string Code = @"<?php
function add1($a, $b) { return $a + 1; }
function addv($a, $b) { return $a + $b; }
function sub1($a, $b) { return $a - 1; }
function mul2($a, $b) { return $a * 2; }
function div2($a, $b) { return $a / 2; }
function mod3($a, $b) { return $a % 3; }
function pow2($a, $b) { return $a ** 2; }
function inc($a, $b) { $a++; return $a; }
function addassign($a, $b) { $a += 1; return $a; }
function neg($a, $b) { return -$a; }
function shl($a, $b) { return $a << 2; }
function bandv($a, $b) { return $a & $b; }
function plus($a, $b) { return +$a; }
function bnot($a, $b) { return ~$a; }
function borv($a, $b) { return $a | $b; }
function bxorv($a, $b) { return $a ^ $b; }
";

        [Params("7.4", "8.4")]
        public string Level { get; set; }

        Context _ctx;
        Func<Context, PhpValue, PhpValue, PhpValue> _add1, _addv, _sub1, _mul2, _div2, _mod3, _pow2, _inc, _addassign, _neg, _shl, _bandv, _plus, _bnot, _borv, _bxorv;

        readonly PhpValue _long = 5, _numstr = "5", _double = 5.5, _two = 2;

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();
            _ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute(Level, shortOpenTag: false);

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                LanguageVersion = Version.Parse(Level),
                Location = new Location(Path.Combine(Path.GetTempPath(), "php7arrayoperand.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _add1 = Bind("add1"); _addv = Bind("addv"); _sub1 = Bind("sub1"); _mul2 = Bind("mul2"); _div2 = Bind("div2"); _mod3 = Bind("mod3");
            _pow2 = Bind("pow2"); _inc = Bind("inc"); _addassign = Bind("addassign"); _neg = Bind("neg"); _shl = Bind("shl"); _bandv = Bind("bandv");
            _plus = Bind("plus"); _bnot = Bind("bnot"); _borv = Bind("borv"); _bxorv = Bind("bxorv");
        }

        Func<Context, PhpValue, PhpValue, PhpValue> Bind(string name)
        {
            var method = _ctx.GetDeclaredFunction(name).Methods[0];
            // compiled return types differ; box the result to PhpValue
            if (method.ReturnType == typeof(long)) { var d = (Func<Context, PhpValue, PhpValue, long>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue, long>), method); return (c, a, b) => d(c, a, b); }
            if (method.ReturnType == typeof(double)) { var d = (Func<Context, PhpValue, PhpValue, double>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue, double>), method); return (c, a, b) => d(c, a, b); }
            if (method.ReturnType == typeof(PhpNumber)) { var d = (Func<Context, PhpValue, PhpValue, PhpNumber>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue, PhpNumber>), method); return (c, a, b) => d(c, a, b).ToPhpValue(); }
            if (method.ReturnType == typeof(PhpValue)) { return (Func<Context, PhpValue, PhpValue, PhpValue>)Delegate.CreateDelegate(typeof(Func<Context, PhpValue, PhpValue, PhpValue>), method); }
            throw new NotSupportedException(name + ": " + method.ReturnType);
        }

        [GlobalCleanup]
        public void Cleanup() => _ctx.Dispose();

        [Benchmark] public PhpValue Add1_Int() => _add1(_ctx, _long, _two);
        [Benchmark] public PhpValue Add1_Float() => _add1(_ctx, _double, _two);
        [Benchmark] public PhpValue Add1_NumericString() => _add1(_ctx, _numstr, _two);
        [Benchmark] public PhpValue AddValues_Int() => _addv(_ctx, _long, _two);
        [Benchmark] public PhpValue AddValues_Float() => _addv(_ctx, _double, _two);
        [Benchmark] public PhpValue Sub1_Int() => _sub1(_ctx, _long, _two);
        [Benchmark] public PhpValue Sub1_NumericString() => _sub1(_ctx, _numstr, _two);
        [Benchmark] public PhpValue Mul2_Int() => _mul2(_ctx, _long, _two);
        [Benchmark] public PhpValue Mul2_Float() => _mul2(_ctx, _double, _two);
        [Benchmark] public PhpValue Div2_Int() => _div2(_ctx, _long, _two);
        [Benchmark] public PhpValue Div2_Float() => _div2(_ctx, _double, _two);
        [Benchmark] public PhpValue Mod3_Int() => _mod3(_ctx, _long, _two);
        [Benchmark] public PhpValue Mod3_NumericString() => _mod3(_ctx, _numstr, _two);
        [Benchmark] public PhpValue Pow2_Int() => _pow2(_ctx, _long, _two);
        [Benchmark] public PhpValue Pow2_Float() => _pow2(_ctx, _double, _two);
        [Benchmark] public PhpValue Inc_Int() => _inc(_ctx, _long, _two);
        [Benchmark] public PhpValue Inc_NumericString() => _inc(_ctx, _numstr, _two);
        [Benchmark] public PhpValue AddAssign_Int() => _addassign(_ctx, _long, _two);
        [Benchmark] public PhpValue Neg_Int() => _neg(_ctx, _long, _two);
        [Benchmark] public PhpValue Neg_Float() => _neg(_ctx, _double, _two);
        [Benchmark] public PhpValue ShiftLeft_Int() => _shl(_ctx, _long, _two);
        [Benchmark] public PhpValue ShiftLeft_NumericString() => _shl(_ctx, _numstr, _two);
        [Benchmark] public PhpValue BitAndValues_Int() => _bandv(_ctx, _long, _two);
        [Benchmark] public PhpValue Plus_Int() => _plus(_ctx, _long, _two);
        [Benchmark] public PhpValue Plus_Float() => _plus(_ctx, _double, _two);
        [Benchmark] public PhpValue BitNot_Int() => _bnot(_ctx, _long, _two);
        [Benchmark] public PhpValue BitOrValues_Int() => _borv(_ctx, _long, _two);
        [Benchmark] public PhpValue BitXorValues_Int() => _bxorv(_ctx, _long, _two);
    }
}
