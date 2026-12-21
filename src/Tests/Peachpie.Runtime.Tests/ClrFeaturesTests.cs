using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Reflection;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class ClrFeaturesTests
    {
        string CompileAndRun(string code, string[] additionalReferences = null)
        {
            using (var ctx = Context.CreateEmpty())
            {
                return CompileAndRun(ctx, code, additionalReferences);
            }
        }

        string CompileAndRun(Context ctx, string code, string[] additionalReferences = null)
        {
            var outputStream = new MemoryStream();

            // mimic the execution in the given folder
            ctx.RootPath = ctx.WorkingDirectory = Directory.GetCurrentDirectory();

            // redirect text output
            ctx.Output = new StreamWriter(outputStream, Encoding.UTF8) { AutoFlush = true };
            ctx.OutputStream = outputStream;

            // Compile and load 
            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions()
            {
                Context = ctx,
                IsSubmission = false,
                //EmitDebugInformation = true,
                Location = new Location(Path.GetFullPath("dummy.php"), 0, 0),
                AdditionalReferences = additionalReferences,
            }, code);

            // run
            script.Evaluate(ctx, ctx.Globals, null);

            //
            outputStream.Position = 0;
            return new StreamReader(outputStream, Encoding.UTF8).ReadToEnd();
        }

        [TestMethod]
        public void StructInterop()
        {
            Assert.AreEqual("4243\n42,43\n52,53\n62,63\n", CompileAndRun(@"<?php
function show(\Peachpie\Runtime\Tests\InteropValue $typed, $untyped) {
    echo $typed->Value, ',', $untyped->Value, ""\n"";
}
function change(\Peachpie\Runtime\Tests\InteropValue $typed, $untyped) {
    show($typed, $untyped);
    $typed->Value = 52;
    $untyped->Value = 53;
    show($typed, $untyped);
    $typed->SetValue(62);
    $untyped->SetValue(63);
    show($typed, $untyped);
}
function original(\Peachpie\Runtime\Tests\InteropValue $typed, $untyped) {
    echo $typed->Value, $untyped->Value, ""\n"";
}
original(new \Peachpie\Runtime\Tests\InteropValue(42), new \Peachpie\Runtime\Tests\InteropValue(43));
change(new \Peachpie\Runtime\Tests\InteropValue(42), new \Peachpie\Runtime\Tests\InteropValue(43));
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropPropertiesAndConversions()
        {
            Assert.AreEqual("8,9,10\n10,10,10\n0\n", CompileAndRun(@"<?php
function late($s) {
    $s->Value = 8;
    echo $s->Value, ',';
    $s->Property = 9;
    echo $s->Property, ',';
    $m = 'SetValue';
    $s->$m(10);
    echo $s->Read(), ""\n"";
    return $s;
}
$s = late(new \Peachpie\Runtime\Tests\InteropValue(1));
$a = &$s;
echo \Peachpie\Runtime\Tests\InteropValue::Echo($a)->Read(), ',';
echo \Peachpie\Runtime\Tests\InteropValue::Pick($a), ',';
echo \Peachpie\Runtime\Tests\InteropValue::ReadMaybe($a), ""\n"";
$s = new \Peachpie\Runtime\Tests\InteropEmpty;
echo $s->Value, ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropCallables()
        {
            Assert.AreEqual("6,7,8\n", CompileAndRun(@"<?php
$s = new \Peachpie\Runtime\Tests\InteropValue(5);
$f = [$s, 'SetValue'];
$f(6);
echo $s->Read(), ',';
call_user_func([$s, 'SetValue'], 7);
echo $s->Read(), ',';
call_user_func_array([$s, 'SetValue'], [8]);
echo $s->Read(), ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropClrConversions()
        {
            var value = PhpValue.FromStruct(new InteropValue(12));
            Assert.AreEqual(12, ((InteropValue)value.ToClr()).Value);
            Assert.AreEqual(12, ((InteropValue)value.ToClr(typeof(InteropValue))).Value);
            Assert.AreEqual(12, ((InteropValue)PhpValue.Create(PhpAlias.Create(value)).ToClr(typeof(InteropValue))).Value);
            Assert.IsNull(PhpValue.Null.ToClr(typeof(InteropValue?)));
            Assert.AreEqual(12, value.Cast<InteropValue>().Value);
            Assert.AreEqual(12, PhpValue.Create(PhpAlias.Create(value)).Cast<InteropValue>().Value);
            Assert.AreEqual(12, value.Cast<InteropValue?>().Value.Value);
            Assert.IsNull(PhpValue.Null.Cast<InteropValue?>());
            Assert.IsNull(PhpValue.Create(PhpAlias.Create(PhpValue.Null)).Cast<InteropValue?>());
            Assert.ThrowsException<InvalidCastException>(() => PhpValue.Create("invalid").Cast<InteropValue>());
        }

        [TestMethod]
        public void StructInteropDynamicConstruction()
        {
            using var ctx = Context.CreateEmpty();
            ctx.DeclareType<InteropValue>();
            ctx.DeclareType<InteropEmpty>();
            Assert.AreEqual("9,0,10,11\n", CompileAndRun(ctx, @"<?php
$name = 'Peachpie\\Runtime\\Tests\\InteropValue';
$s = new $name(9);
echo $s->Read(), ',';
$name = 'Peachpie\\Runtime\\Tests\\InteropEmpty';
$s = new $name;
echo $s->Value, ',';
$r = new ReflectionClass('Peachpie\\Runtime\\Tests\\InteropValue');
$s = $r->newInstance(10);
echo $s->Read(), ',';
$s = $r->newInstanceArgs([11]);
echo $s->Read(), ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropValueSemantics()
        {
            Assert.AreEqual("3,1,3\n20,1\n30\n", CompileAndRun(@"<?php
function typed(\Peachpie\Runtime\Tests\InteropValue $s) {
    $s->Property = 2;
    $s->SetValue(3);
    echo $s->Read(), ',';
    return $s;
}
$s = new \Peachpie\Runtime\Tests\InteropValue(1);
$t = typed($s);
echo $s->Read(), ',', $t->Read(), ""\n"";
echo \Peachpie\Runtime\Tests\InteropValue::ChangeCopy($s), ',', $s->Read(), ""\n"";
\Peachpie\Runtime\Tests\InteropValue::ChangeRef($s);
echo $s->Read(), ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropReflection()
        {
            using var ctx = Context.CreateEmpty();
            ctx.DeclareType<InteropValue>();
            Assert.AreEqual("14,15,16,17,18\n", CompileAndRun(ctx, @"<?php
$s = new \Peachpie\Runtime\Tests\InteropValue(1);
$r = new ReflectionClass('Peachpie\\Runtime\\Tests\\InteropValue');
$r->getProperty('Value')->setValue($s, 14);
echo $r->getProperty('Value')->getValue($s), ',';
$r->getProperty('Property')->setValue($s, 15);
echo $r->getProperty('Property')->getValue($s), ',';
$r->getMethod('SetValue')->invoke($s, 16);
echo $s->Read(), ',';
$r->getMethod('SetValue')->invokeArgs($s, [17]);
echo $s->Read(), ',';
$field = 'Value';
$s->$field = 18;
echo $s->$field, ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropFieldReceivers()
        {
            Assert.AreEqual("2,1,1\n", CompileAndRun(@"<?php
function change(\Peachpie\Runtime\Tests\InteropHolder $holder) {
    $holder->Field->SetValue(2);
    echo $holder->Field->Read(), ',';
    $holder->ReadOnlyField->SetValue(3);
    echo $holder->ReadOnlyField->Read(), ',';
    $holder->Property->SetValue(4);
    echo $holder->Property->Read(), ""\n"";
}
change(new \Peachpie\Runtime\Tests\InteropHolder(1));
", new[] { typeof(InteropHolder).Assembly.Location }));
        }

        [TestMethod]
        public void StructInteropDefaultConstruction()
        {
            using var ctx = Context.CreateEmpty();
            ctx.DeclareType<InteropValue>();
            ctx.DeclareType<InteropDefault>();
            Assert.AreEqual("0,17,0,17,0,17\n", CompileAndRun(ctx, @"<?php
$s = new \Peachpie\Runtime\Tests\InteropValue;
echo $s->Read(), ',';
$s = new \Peachpie\Runtime\Tests\InteropDefault;
echo $s->Value, ',';
$name = 'Peachpie\\Runtime\\Tests\\InteropValue';
$s = new $name;
echo $s->Read(), ',';
$name = 'Peachpie\\Runtime\\Tests\\InteropDefault';
$s = new $name;
echo $s->Value, ',';
$r = new ReflectionClass('Peachpie\\Runtime\\Tests\\InteropValue');
$s = $r->newInstance();
echo $s->Read(), ',';
$r = new ReflectionClass('Peachpie\\Runtime\\Tests\\InteropDefault');
$s = $r->newInstanceArgs([]);
echo $s->Value, ""\n"";
", new[] { typeof(InteropValue).Assembly.Location }));
        }

        [TestMethod]
        public void ScriptingProvider()
        {
            Assert.AreEqual("ok", CompileAndRun("<?php echo 'ok';"));
        }

        [TestMethod]
        public void Dictionary()
        {
            Assert.AreEqual(
                "ok,key=>ok",
                CompileAndRun(@"<?php
$d = new \System\Collections\Generic\Dictionary<string,string>;

$d['key'] = 'ok';
echo $d['key']; // ok

foreach ($d as $k => $v) {
  echo ',', $k, '=>', $v; // ,key=>ok
}
"));

            Assert.AreEqual(
                "ok",
                CompileAndRun(@"<?php
$d = new \System\Collections\Generic\Dictionary<string,string>;

$d['key'] = 'ok';
if (isset($d['key'])) echo 'ok';
"));
        }

        [TestMethod]
        public void Property()
        {
            using (var ctx = Context.CreateEmpty())
            {
                CompileAndRun(@"<?php

class C {
    function get_MyProperty() { return 1; }
    function set_MyProperty($value) {}

    function get_ValueOnly(): int { return 2; }

    function get_StringOnly(): \System\String { return 'Hello'; }
}");

                var c = ctx.Create("C");

                var c_phptype = c.GetPhpTypeInfo();
                Assert.IsNull(c_phptype.GetDeclaredProperty("MyProperty")); // not visible as PHP property

                var c_type = c.GetType();
                Assert.IsNotNull(c_type.GetProperty("MyProperty")); // visible as CLR property

                var valueprop = c_type.GetProperty("ValueOnly");
                Assert.IsNotNull(valueprop);
                Assert.AreEqual(2L, valueprop.GetValue(c));

                Assert.AreEqual("Hello", (string)c_type.GetProperty("StringOnly").GetValue(c));
            }
        }

        [TestMethod]
        public void ClrEvent()
        {
            using (var ctx = Context.CreateEmpty())
            {
                // $x = new ClrEventTestClass;
                ctx.Globals["x"] = PhpValue.FromClass(
                    new ClrEventTestClass()
                );

                var output = CompileAndRun(ctx, @"<?php

$hook = $x->e->add(
    function ($sender, $args) {
        echo '1';
    }
);
$x->fire(); // invoke event
$hook->close(); // unsubscribe callable
$x->fire(); // invoke empty event

");
                Assert.AreEqual("1", output);
            }
        }

        [TestMethod]
        public void ExplicitOverridesWithGenerics()
        {
            using (var ctx = Context.CreateEmpty())
            {
                // compiler must bind all the generic explicitly defined properties and methods correctly
                CompileAndRun(ctx, $@"<?php
class MyCollection extends {typeof(ObservableCollection).GetPhpTypeInfo().Name} //
{{
}}
",
                    additionalReferences: new[] { typeof(ObservableCollection).Assembly.Location }
                );

                Assert.IsNotNull(ctx.Create("MyCollection"));
            }
        }
    }

    #region Test Classes

    public struct InteropValue
    {
        public int Value;
        public int Property { get => Value; set => Value = value; }
        public InteropValue(int value) => Value = value;
        public void SetValue(int value) => Value = value;
        public readonly int Read() => Value;
        public static InteropValue Echo(InteropValue value) => value;
        public static int ReadMaybe(InteropValue? value) => value?.Value ?? -1;
        public static int Pick(InteropValue value) => value.Value;
        public static int Pick(string value) => -1;
        public static int ChangeCopy(InteropValue value)
        {
            value.SetValue(20);
            return value.Value;
        }
        public static void ChangeRef(ref InteropValue value) => value.SetValue(30);
    }

    public struct InteropEmpty
    {
        public int Value;
    }

    public struct InteropDefault
    {
        public int Value;
        public InteropDefault() => Value = 17;
    }

    public class InteropHolder
    {
        public InteropValue Field;
        public readonly InteropValue ReadOnlyField;
        public InteropValue Property { get; }

        public InteropHolder(int value)
        {
            Field = ReadOnlyField = Property = new InteropValue(value);
        }
    }

    /// <summary>
    /// Implements both <see cref="ObservableCollection{T}"/> and PHP's <see cref="Iterator"/>.
    /// </summary>
    public class ObservableCollection : ObservableCollection<object>, Iterator, ArrayAccess
    {
        private int _position = 0;

        public ObservableCollection() : base()
        {

        }

        public ObservableCollection(PhpArray phpArray)
        {
            if (phpArray.IntrinsicEnumerator == null)
            {
                return;
            }

            foreach (var item in phpArray)
            {
                Add(item.Value.Alias);
            }
        }

        public void SetAll(PhpArray phpArray)
        {
            if (phpArray.IntrinsicEnumerator == null)
            {
                return;
            }

            Clear();

            foreach (var item in phpArray)
            {
                Add(item.Value.Alias);
            }
        }

        public void rewind()
        {
            _position = 0;
        }

        public void next()
        {
            _position++;
        }

        public bool valid()
        {
            return _position >= 0 && _position < Count;
        }

        public PhpValue key()
        {
            return _position;
        }

        public PhpValue current()
        {
            return PhpValue.FromClr(this[_position]);
        }

        public PhpValue offsetGet(PhpValue offset)
        {
            return PhpValue.FromClr(this[offset.ToInt()]);
        }

        public void offsetSet(PhpValue offset, PhpValue value)
        {
            this[offset.ToInt()] = value.ToClr();
        }

        public void offsetUnset(PhpValue offset)
        {
            RemoveAt(offset.ToInt());
        }

        public bool offsetExists(PhpValue offset)
        {
            return offset.ToInt() >= 0 && offset.ToInt() < Count;
        }

        public PhpArray toArray()
        {
            return new PhpArray(this);
        }
    }

    class ClrEventTestClass
    {
        public event EventHandler e;
        public void fire() => e?.Invoke(this, EventArgs.Empty);
    }

    #endregion
}
