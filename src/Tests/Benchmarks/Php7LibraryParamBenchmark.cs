using System;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Pchp.Core;

namespace Benchmarks
{
    /// <summary>
    /// Library routine calls in coercive mode (#1230). In a module compiled for PHP 7.4 an argument that may not convert makes the call
    /// evaluate its arguments first and give NULL on failure, so a typed result (<c>strlen()</c>: int) is held as PhpValue.
    /// The <c>Dynamic</c> cases call a library routine at run time ($f(), call_user_func) from a PHP 8.4 module with an 8.4 Context:
    /// the bound call reads the Context's language level (callsite 0 with a library callee).
    /// </summary>
    [MemoryDiagnoser]
    public class Php7LibraryParamBenchmark
    {
        const string Code = @"<?php
function len_value($v) { return strlen($v) + 1; }
function len_string(string $s) { return strlen($s) + 1; }
function rep_value($v) { return str_repeat('a', $v); }
function dyn($f, $v) { return $f($v); }
function cuf($f, $v) { return call_user_func($f, $v); }
function dyn_opt($f, $v) { return $f($v, 1); }
function dyn_opt_given($f, $v) { return $f($v, 1, 2); }
";

        Context _ctx74, _ctx84;
        Func<Context, PhpValue, PhpValue> _lenValue74, _repValue74, _lenValue84, _repValue84;
        Func<Context, PhpString, PhpValue> _lenString74;
        Func<Context, PhpValue, PhpValue, PhpValue> _dyn84, _cuf84, _dyn74, _dynOpt74, _dynOptGiven74, _dynOpt84, _dynOptGiven84;

        readonly PhpValue _string = "abc", _long = 3, _array = PhpValue.Create(new PhpArray()), _strlen = "strlen", _substr = "substr";
        readonly PhpString _phpString = new PhpString("abc");

        [GlobalSetup]
        public void Setup()
        {
            _ctx74 = Create("7.4", new Version(7, 4));
            _ctx84 = Create("8.4", new Version(8, 4));

            _lenValue74 = Bind<Func<Context, PhpValue, PhpValue>>(_ctx74, "len_value");
            _repValue74 = Bind<Func<Context, PhpValue, PhpValue>>(_ctx74, "rep_value");
            _lenString74 = Bind<Func<Context, PhpString, PhpValue>>(_ctx74, "len_string");
            _dyn74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx74, "dyn");
            _lenValue84 = Bind<Func<Context, PhpValue, PhpValue>>(_ctx84, "len_value");
            _repValue84 = Bind<Func<Context, PhpValue, PhpValue>>(_ctx84, "rep_value");
            _dyn84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "dyn");
            _cuf84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "cuf");
            _dynOpt74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx74, "dyn_opt");
            _dynOptGiven74 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx74, "dyn_opt_given");
            _dynOpt84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "dyn_opt");
            _dynOptGiven84 = Bind<Func<Context, PhpValue, PhpValue, PhpValue>>(_ctx84, "dyn_opt_given");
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
                Location = new Location(Path.Combine(Path.GetTempPath(), "php7_library_param_" + level + ".php"), 0, 0),
                AdditionalReferences = new[] { typeof(Peachpie.Library.Scripting.Standard).Assembly.Location },
            }, Code);

            script.Evaluate(ctx, ctx.Globals, null); // declares the functions
            return ctx;
        }

        /// <summary>A delegate of the compiled function; its return type (long, PhpNumber, PhpString, PhpValue, ...) differs between builds, so the result is converted to PhpValue.</summary>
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

        // PHP 7.4 module: strlen($v) + 1 with an untyped argument (typed result held as PhpValue), str_repeat('a', $v), and a string argument that cannot fail
        [Benchmark] public PhpValue Php74_Strlen_Value() => _lenValue74(_ctx74, _string);
        [Benchmark] public PhpValue Php74_Strlen_String() => _lenString74(_ctx74, _phpString);
        [Benchmark] public PhpValue Php74_StrRepeat_Value() => _repValue74(_ctx74, _long);
        [Benchmark] public PhpValue Php74_Strlen_Array() // the warning (no handler); TypeError before #1230
        {
            try { return _lenValue74(_ctx74, _array); }
            catch (Exception) { return PhpValue.Null; }
        }
        [Benchmark] public PhpValue Php74_Dynamic() => _dyn74(_ctx74, _strlen, _string);
        [Benchmark] public PhpValue Php74_Dynamic_Array() // $f = 'strlen'; $f([]): the bound call throws and catches ArgumentWarningException, then the warning (no handler); TypeError before #1230
        {
            try { return _dyn74(_ctx74, _strlen, _array); }
            catch (Exception) { return PhpValue.Null; }
        }

        // PHP 8.4 module and Context: the same direct calls (IL unchanged) and dynamic calls (the bound call checks the Context's level)
        [Benchmark] public PhpValue Php84_Strlen_Value() => _lenValue84(_ctx84, _string);
        [Benchmark] public PhpValue Php84_StrRepeat_Value() => _repValue84(_ctx84, _long);
        [Benchmark] public PhpValue Php84_Dynamic() => _dyn84(_ctx84, _strlen, _string);
        [Benchmark] public PhpValue Php84_CallUserFunc() => _cuf84(_ctx84, _strlen, _string);

        // $f = 'substr'; $f($v, 1) and $f($v, 1, 2): an optional parameter omitted and given (#1292)
        [Benchmark] public PhpValue Php74_Dynamic_Optional() => _dynOpt74(_ctx74, _substr, _string);
        [Benchmark] public PhpValue Php74_Dynamic_OptionalGiven() => _dynOptGiven74(_ctx74, _substr, _string);
        [Benchmark] public PhpValue Php84_Dynamic_Optional() => _dynOpt84(_ctx84, _substr, _string);
        [Benchmark] public PhpValue Php84_Dynamic_OptionalGiven() => _dynOptGiven84(_ctx84, _substr, _string);
    }
}
