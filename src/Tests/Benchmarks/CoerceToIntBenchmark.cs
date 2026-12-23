using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// A typed <c>int</c> parameter and an <c>: int</c> return value in coercive mode:
    /// the coercive conversions to <c>long</c> take the <see cref="Context"/> (PHP 8.1 deprecation of a fractional float, #1214, #1260).
    /// All cases convert successfully; none raises the deprecation.
    /// </summary>
    [MemoryDiagnoser]
    public class CoerceToIntBenchmark
    {
        const string Code = @"<?php
function fi(int $x) { return $x; }
function p_int(int $i) { return fi($i); }
function p_double(float $d) { return fi($d); }
function p_value($v) { return fi($v); }
function p_string(string $s) { return fi($s); }
function r_int(int $i): int { return $i; }
function r_double(float $d): int { return $d; }
function r_value($v): int { return $v; }
function r_string(string $s): int { return $s; }
";

        Context _ctx;
        Func<Context, long, PhpValue> _pInt, _rInt;
        Func<Context, double, PhpValue> _pDouble, _rDouble;
        Func<Context, PhpValue, PhpValue> _pValue, _rValue;
        Func<Context, PhpString, PhpValue> _pString, _rString; // string parameters compile to PhpString

        readonly PhpValue _valueLong = 5, _valueDouble = 1.0;
        readonly PhpString _string = new PhpString("5");

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                Location = new Location(Path.Combine(Path.GetTempPath(), "coerce_to_int.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _pInt = Bind<long>("p_int"); _rInt = Bind<long>("r_int");
            _pDouble = Bind<double>("p_double"); _rDouble = Bind<double>("r_double");
            _pValue = Bind<PhpValue>("p_value"); _rValue = Bind<PhpValue>("r_value");
            _pString = Bind<PhpString>("p_string"); _rString = Bind<PhpString>("r_string");
        }

        Func<Context, T, PhpValue> Bind<T>(string name)
        {
            var method = _ctx.GetDeclaredFunction(name).Methods[0];
            if (method.GetParameters()[1].ParameterType != typeof(T)) throw new NotSupportedException(name + ": " + method.GetParameters()[1].ParameterType);
            // compiled return types differ (long, PhpValue); box the result to PhpValue
            if (method.ReturnType == typeof(long)) { var d = (Func<Context, T, long>)Delegate.CreateDelegate(typeof(Func<Context, T, long>), method); return (c, v) => d(c, v); }
            if (method.ReturnType == typeof(PhpValue)) { return (Func<Context, T, PhpValue>)Delegate.CreateDelegate(typeof(Func<Context, T, PhpValue>), method); }
            throw new NotSupportedException(name + ": " + method.ReturnType);
        }

        [GlobalCleanup]
        public void Cleanup() => _ctx.Dispose();

        [Benchmark] public PhpValue Param_Int() => _pInt(_ctx, 5);
        [Benchmark] public PhpValue Param_Double() => _pDouble(_ctx, 1.0);
        [Benchmark] public PhpValue Param_ValueDouble() => _pValue(_ctx, _valueDouble);
        [Benchmark] public PhpValue Param_String() => _pString(_ctx, _string);
        [Benchmark] public PhpValue Param_ValueInt() => _pValue(_ctx, _valueLong);
        [Benchmark] public PhpValue Return_Int() => _rInt(_ctx, 5);
        [Benchmark] public PhpValue Return_Double() => _rDouble(_ctx, 1.0);
        [Benchmark] public PhpValue Return_ValueDouble() => _rValue(_ctx, _valueDouble);
        [Benchmark] public PhpValue Return_String() => _rString(_ctx, _string);
        [Benchmark] public PhpValue Return_ValueInt() => _rValue(_ctx, _valueLong);
    }
}
