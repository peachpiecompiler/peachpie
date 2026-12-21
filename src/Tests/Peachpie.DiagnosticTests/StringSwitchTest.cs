using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Pchp.Core;
using Peachpie.Library.Scripting;
using Xunit;

namespace Peachpie.DiagnosticTests
{
    public class StringSwitchTest
    {
        static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes).GetFields()
            .Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(op => op.Value);

        static IScript Compile(string code)
        {
            using var ctx = Context.CreateEmpty();
            return (IScript)Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = ctx,
                Location = new Location(Path.Combine(Directory.GetCurrentDirectory(), "switch.php"), 0, 0),
                IsSubmission = false,
            }, "<?php " + code);
        }

        sealed class Latin1Context : Context
        {
            public Latin1Context() : base(null) { InitOutput(null); }
            public override Encoding StringEncoding => Encoding.Latin1;
        }

        static string Run(IScript script, bool latin1 = false)
        {
            using var ctx = latin1 ? new Latin1Context() : Context.CreateEmpty();
            var output = new StringWriter();
            ctx.Output = output;
            script.Evaluate(ctx, ctx.Globals, null);
            return output.ToString();
        }

        static (int Lookups, int Switches) CountDispatch(MethodInfo method)
        {
            var il = method.GetMethodBody().GetILAsByteArray();
            int lookups = 0, switches = 0;
            for (int pos = 0; pos < il.Length;)
            {
                short value = il[pos++];
                if (value == 0xfe) value = (short)(0xfe00 | il[pos++]);
                var op = OpCodesByValue[value];
                switch (op.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: pos++; break;
                    case OperandType.InlineVar: pos += 2; break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: pos += 8; break;
                    case OperandType.InlineSwitch:
                        switches++;
                        pos += 4 + 4 * BitConverter.ToInt32(il, pos);
                        break;
                    default:
                        if (op.OperandType == OperandType.InlineMethod &&
                            method.Module.ResolveMethod(BitConverter.ToInt32(il, pos)).Name == "TryGetValue")
                        {
                            lookups++;
                        }
                        pos += 4;
                        break;
                }
            }
            return (lookups, switches);
        }

        [Fact]
        public void LargeStringSwitchUsesDictionaryAndIntegerSwitch()
        {
            var code = new StringBuilder("function choose(string $value) { switch ($value) {");
            for (int i = 0; i < 128; i++) code.Append($"case 'key_{i:D3}': return {i};");
            code.Append("default: return -1; } } $sum = 0;");
            for (int i = 0; i < 128; i++) code.Append($"$sum += choose('key_{i:D3}');");
            code.Append("echo $sum, ':', choose('missing');");
            var script = Compile(code.ToString());
            Assert.Equal("8128:-1", Run(script));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
            var method = script.GetGlobalRoutineHandle("choose").Single();
            var fields = method.DeclaringType.Assembly.GetTypes()
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(f => f.FieldType == typeof(Dictionary<string, int>)).ToArray();
            Assert.Single(fields);
            Assert.True(fields[0].IsInitOnly);
        }

        [Fact]
        public void NumericSwitchKeepsFirstMatch()
        {
            var script = Compile(@"
function choose(string $value) { switch ($value) {
    case '9007199254740993': return 0;
    case '9007199254740992': return 1;
    case '9.007199254740992e15': return 2;
    case '01': return 3;
    case '1.0': return 4;
    default: return -1;
} }
echo choose('9007199254740992'), ':', choose('9.007199254740992e15'), ':', choose('1e0'), ':', choose('missing');");
            Assert.Equal("1:0:3:-1", Run(script));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Fact]
        public void MixedSubjectsAndDynamicCasesKeepSequentialEvaluation()
        {
            var script = Compile(@"
function mixed($value) { switch ($value) {
    case 'alpha': return 1; case 'beta': return 2; case 'gamma': return 3; default: return 4;
} }
function dynamic(string $value, &$count) { switch ($value) {
    case 'alpha': return 1; case (++$count ? 'beta' : 'gamma'): return 2; case 'delta': return 3; default: return 4;
} }
$count = 0; echo mixed(true), ':', dynamic('alpha', $count), ':', $count, ':', dynamic('beta', $count), ':', $count;");
            Assert.Equal("1:1:0:2:1", Run(script));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("mixed").Single()));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("dynamic").Single()));
        }

        public static string NullText() => null;

        [Fact]
        public void NullableClrStringKeepsExistingComparison()
        {
            using var ctx = Context.CreateEmpty();
            var script = (IScript)Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = ctx,
                IsSubmission = false,
                Location = new Location(Path.Combine(Directory.GetCurrentDirectory(), "switch-clr.php"), 0, 0),
                AdditionalReferences = new[] { typeof(StringSwitchTest).Assembly.Location },
            }, @"<?php
function choose() { switch (\Peachpie\DiagnosticTests\StringSwitchTest::NullText()) {
    case 'alpha': return 1; case 'beta': return 2; case '': return 3; default: return 4;
} }
function numeric() { switch (\Peachpie\DiagnosticTests\StringSwitchTest::NullText()) {
    case '01': return 1; case '1.0': return 2; case '': return 3; default: return 4;
} }
echo choose(), ':', numeric();");
            Assert.Equal("4:4", Run(script));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("numeric").Single()));
        }

        [Fact]
        public void NumericLabelsUseRuntimeWhitespaceRules()
        {
            var script = Compile(@"
function choose(string $value) { switch ($value) {
    case ' 1': return 1; case 'alpha': return 2; case 'beta': return 3; default: return 4;
} } echo choose('1');");
            Assert.Equal(Comparison.Ceq("1", "\u00a01") ? "1" : "4", Run(script));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WritableStringSubjectUsesComparisonEncoding(bool latin1)
        {
            var script = Compile(@"
function choose(string $value) { switch ($value) {
    case 'é': return 1; case 'alpha': return 2; case 'beta': return 3; default: return 4;
} }
function sequential(string $value) {
    if ($value == 'é') return 1;
    if ($value == 'alpha') return 2;
    if ($value == 'beta') return 3;
    return 4;
}
echo choose(""\xc3\xa9""), ':', sequential(""\xc3\xa9"");");
            Assert.Equal("1:1", Run(script, latin1));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Fact]
        public void ConstantStringConcatenationUsesDispatchTable()
        {
            var script = Compile(@"
function choose(string $value) { switch ($value) {
    case 'al' . 'pha': return 1; case 'be' . 'ta': return 2; case 'gam' . 'ma': return 3; default: return 4;
} } echo choose('alpha'), ':', choose('beta'), ':', choose('gamma'), ':', choose('missing');");
            Assert.Equal("1:2:3:4", Run(script));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Fact]
        public void BinaryLabelsKeepExistingComparison()
        {
            var script = Compile(@"
function choose(string $value) { switch ($value) {
    case ""\xff"": return 1; case ""\x80"": return 2; case 'text': return 3; default: return 4;
} }
echo choose('text'), ':', choose('missing');");
            Assert.Equal("3:4", Run(script));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Fact]
        public void SaturatedTypeContextDoesNotTreatBooleanAsString()
        {
            var code = new StringBuilder();
            for (int i = 0; i < 140; i++) code.Append($"class MaskType{i} {{}} ");
            code.Append("function choose($value) { $value = (bool)$value;");
            for (int i = 0; i < 140; i++) code.Append($"$v{i} = new MaskType{i};");
            code.Append(@"switch ($value) {
                case 'alpha': return 1; case 'beta': return 2; case 'gamma': return 3; default: return 4;
            } } echo choose(true), ':', choose(false);");
            var script = Compile(code.ToString());
            Assert.Equal("1:4", Run(script));
            Assert.Equal((0, 0), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }

        [Fact]
        public void DuplicatesDefaultAndFallthrough()
        {
            var script = Compile(@"
function choose(string $value) { $result = ''; switch ($value) {
    case 'alpha': $result .= 'A';
    case 'beta': $result .= 'B'; break;
    default: $result .= 'D';
    case 'gamma': $result .= 'C';
    case 'alpha': $result .= 'X'; break;
} return $result; }
echo choose('alpha'), ':', choose('beta'), ':', choose('gamma'), ':', choose('missing');");
            Assert.Equal("AB:B:CX:DCX", Run(script));
            Assert.Equal((1, 1), CountDispatch(script.GetGlobalRoutineHandle("choose").Single()));
        }
    }
}
