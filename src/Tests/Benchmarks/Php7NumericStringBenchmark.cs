using System;
using System.IO;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// A typed <c>int</c> parameter and an <c>: int</c> return value in coercive mode in a module compiled for PHP 7.4:
    /// the <c>_Php7</c> conversions take the <see cref="Context"/> and raise <c>E_NOTICE</c> "A non well formed numeric value encountered"
    /// for a leading-numeric string (#1234, #1263). Only the <c>Leading</c> cases raise it (no handler, output discarded).
    /// </summary>
    [MemoryDiagnoser]
    public class Php7NumericStringBenchmark
    {
        const string Code = @"<?php
function fi(int $x) { return $x; }
function p_int(int $i) { return fi($i); }
function p_value($v) { return fi($v); }
function p_string(string $s) { return fi($s); }
function r_value($v): int { return $v; }
function r_string(string $s): int { return $s; }
";

        Context _ctx;
        Func<Context, long, PhpValue> _pInt;
        Func<Context, PhpValue, PhpValue> _pValue, _rValue;
        Func<Context, PhpString, PhpValue> _pString, _rString; // string parameters compile to PhpString

        readonly PhpValue _valueLong = 5, _valueString = "5", _valueLeading = "5abc";
        readonly PhpString _string = new PhpString("5"), _leading = new PhpString("5abc");

        [GlobalSetup]
        public void Setup()
        {
            _ctx = Context.CreateEmpty();
            _ctx.Output = TextWriter.Null;
            _ctx.TargetPhpLanguage = new TargetPhpLanguageAttribute("7.4", shortOpenTag: false);

            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = _ctx,
                IsSubmission = false,
                EmitDebugInformation = false, // release
                LanguageVersion = new Version(7, 4),
                Location = new Location(Path.Combine(Path.GetTempPath(), "php7_numeric_string.php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(_ctx, _ctx.Globals, null); // declares the functions

            _pInt = Bind<long>("p_int");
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
        [Benchmark] public PhpValue Param_ValueInt() => _pValue(_ctx, _valueLong);
        [Benchmark] public PhpValue Param_String() => _pString(_ctx, _string);
        [Benchmark] public PhpValue Param_ValueString() => _pValue(_ctx, _valueString);
        [Benchmark] public PhpValue Param_Leading() => _pString(_ctx, _leading);
        [Benchmark] public PhpValue Param_ValueLeading() => _pValue(_ctx, _valueLeading);
        [Benchmark] public PhpValue Return_String() => _rString(_ctx, _string);
        [Benchmark] public PhpValue Return_ValueString() => _rValue(_ctx, _valueString);
        [Benchmark] public PhpValue Return_Leading() => _rString(_ctx, _leading);
    }
}
