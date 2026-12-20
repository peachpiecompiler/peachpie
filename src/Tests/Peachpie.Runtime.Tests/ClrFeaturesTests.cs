using System;
using System.Collections.Generic;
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
        string CompileAndRun(string code)
        {
            using (var ctx = Context.CreateEmpty())
            {
                return CompileAndRun(ctx, code);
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

        [DataTestMethod]
        [DataRow("$target->GetDictionary($d); echo $d['a'];", "b")]
        [DataRow("function run($t) { $t->GetDictionary($d); return $d['a']; } echo run($target);", "b")]
        [DataRow("$target->GetDictionary($storage->Data); echo $storage->Data['a'];", "b")]
        [DataRow("$target->Increment($storage->Field); echo $storage->Field;", "7")]
        [DataRow("$target->Increment($storage->Property); echo $storage->Peek(), ':', $storage->Reads, ':', $storage->Writes;", "7:1:1")]
        [DataRow("$target->Put($storage->Throwing); echo $storage->Peek(), ':', $storage->Reads, ':', $storage->Writes;", "19:0:1")]
        [DataRow("$target->Put($storage->ValueProperty); echo $storage->ValuePeek(), ':', $storage->Reads, ':', $storage->Writes;", "19:0:1")]
        [DataRow("$target->Put($storage->AliasProperty); echo $storage->AliasPeek(), ':', $storage->Reads, ':', $storage->Writes;", "19:0:1")]
        [DataRow("$target->Increment($storage->Values[0]); echo $storage->Values[0];", "7")]
        [DataRow("$target->Increment($storage->Items[0]); echo $storage->Items[0];", "7")]
        [DataRow("$target->Put($storage->Items[]); echo $storage->Items[1];", "19")]
        [DataRow("$target->Put($storage->Jagged[0][0]); echo $storage->Jagged[0][0];", "19")]
        [DataRow("$target->Increment($storage->Map['n']); echo $storage->Map['n'];", "7")]
        [DataRow("$target->Put($storage->Map['new']); echo $storage->Map['new'];", "19")]
        [DataRow("$target->Put($storage[0]); echo $storage->Peek(), ':', $storage->Reads, ':', $storage->Writes;", "19:0:1")]
        [DataRow("$target->IncrementObject($storage->Boxed); echo $storage->Boxed;", "7")]
        [DataRow("$target->IncrementObject($storage->Objects[0]); echo $storage->Objects[0];", "7")]
        [DataRow("$target->Text($storage->Text); echo $storage->Text;", "hi!")]
        [DataRow("$target->Wide($storage->Wide); echo $storage->Wide;", "2147483652")]
        [DataRow("$target->Real($storage->Real); echo $storage->Real;", "1.5")]
        [DataRow("$target->Flag($storage->Flag); echo $storage->Flag;", "1")]
        [DataRow("$target->Nullable($storage->Nullable); echo $storage->Nullable;", "10")]
        [DataRow("function &slot($s) { return $s->Field; } $r =& slot($storage); $r = 23; echo $storage->Field;", "23")]
        [DataRow("$method = 'Increment'; $target->$method($storage->Field); echo $storage->Field;", "7")]
        [DataRow("$target->Pair($storage->Field, $storage->Data); echo $storage->Field, ':', $storage->Data['a'];", "7:b")]
        [DataRow("$target->GetDictionary(); $target->Increment(); echo 'ok';", "ok")]
        [DataRow("$callee::StaticPut($storage->Throwing); echo $storage->Peek(), ':', $storage->Reads, ':', $storage->Writes;", "23:0:1")]
        public void DynamicClrByRef(string statement, string expected)
        {
            using (var ctx = Context.CreateEmpty())
            {
                ctx.Globals["target"] = PhpValue.FromClass(new ByRefTarget());
                ctx.Globals["storage"] = PhpValue.FromClass(new ByRefStorage());
                ctx.DeclareType<ByRefTarget>();
                ctx.Globals["callee"] = typeof(ByRefTarget).GetPhpTypeInfo().Name;

                Assert.AreEqual(expected, CompileAndRun(ctx, "<?php " + statement));
            }
        }

        [TestMethod]
        public void DynamicClrStaticByRef()
        {
            using (var ctx = Context.CreateEmpty())
            {
                ByRefStorage.StaticField = 4;
                ByRefStorage.StaticReads = ByRefStorage.StaticWrites = 0;
                ctx.DeclareType<ByRefStorage>();
                ctx.Globals["target"] = PhpValue.FromClass(new ByRefTarget());
                ctx.Globals["type"] = typeof(ByRefStorage).GetPhpTypeInfo().Name;

                var output = CompileAndRun(ctx, @"<?php
$target->Increment($type::$StaticField);
$target->Put($type::$StaticThrowing);
echo $type::$StaticField;
", new[] { typeof(ByRefStorage).Assembly.Location });

                Assert.AreEqual("7", output);
                Assert.AreEqual(19, ByRefStorage.StaticPeek());
                Assert.AreEqual(0, ByRefStorage.StaticReads);
                Assert.AreEqual(1, ByRefStorage.StaticWrites);
            }
        }

        [TestMethod]
        public void DynamicClrOutGlobal()
        {
            using (var ctx = Context.CreateEmpty())
            {
                ctx.Globals["target"] = PhpValue.FromClass(new ByRefTarget());
                Assert.AreEqual("b", CompileAndRun(ctx, @"<?php
function run($target) {
    global $dictionary;
    $target->GetDictionary($dictionary);
    return $dictionary['a'];
}
echo run($target);
"));
                var dictionary = (Dictionary<string, string>)ctx.Globals["dictionary"].AsObject();
                Assert.AreEqual("b", dictionary["a"]);
            }
        }

        [TestMethod]
        public void DynamicByRefKeepsPhpReferences()
        {
            Assert.AreEqual("7:7:4:9:9", CompileAndRun(@"<?php
function run($f) {
    $a = [4];
    $b = $a;
    $r =& $a[0];
    $f($a[0]);
    echo $a[0], ':', $r, ':', $b[0];
    $o = (object)['n' => 4];
    $p =& $o->n;
    $f($o->n);
    $p = 9;
    echo ':', $o->n, ':', $p;
}
run(function (&$n) { $n += 3; });
"));
        }

        [TestMethod]
        public void DynamicStaticArgumentsKeepEvaluationOrder()
        {
            Assert.AreEqual("4:7", CompileAndRun(@"<?php
class StaticArguments {
    private static $values = [4];
    static function change() { self::$values[0] = 7; return 0; }
    static function run($f) {
        $f->view(self::$values, self::change());
        echo ':', self::$values[0];
    }
}
class StaticViewer {
    function view($values, $unused) { echo $values[0]; }
}
StaticArguments::run(new StaticViewer);
"));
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

    public class ByRefTarget
    {
        public void GetDictionary(out Dictionary<string, string> value)
        {
            value = new Dictionary<string, string> { { "a", "b" } };
        }

        public void Increment(ref int value) => value += 3;
        public void Put(out int value) => value = 19;
        public static void StaticPut(out int value) => value = 23;
        public void IncrementObject(ref object value) => value = System.Convert.ToInt64(value) + 3;
        public void Text(ref string value) => value += "!";
        public void Wide(ref long value) => value += 2147483648L;
        public void Real(ref double value) => value += 0.5;
        public void Flag(ref bool value) => value = !value;
        public void Nullable(ref int? value) => value = (value ?? 7) + 3;

        public void Pair(ref int value, out Dictionary<string, string> dictionary)
        {
            Increment(ref value);
            GetDictionary(out dictionary);
        }
    }

    public class ByRefStorage
    {
        int _value = 4;
        PhpValue _phpValue = 4;
        PhpAlias _phpAlias = PhpAlias.Create(4);
        static int s_value;

        public int Field = 4;
        public object Boxed = 4;
        public string Text = "hi";
        public long Wide = 4;
        public double Real = 1.0;
        public bool Flag;
        public int? Nullable;
        public int[] Values = { 4 };
        public object[] Objects = { 4 };
        public int[][] Jagged = { new[] { 4 } };
        public List<int> Items = new List<int> { 4 };
        public Dictionary<string, string> Data;
        public Dictionary<string, int> Map = new Dictionary<string, int> { { "n", 4 } };
        public int Reads, Writes;
        public static int StaticField = 4;
        public static int StaticReads, StaticWrites;

        public int Property { get { Reads++; return _value; } set { Writes++; _value = value; } }
        public int Throwing { get { throw new InvalidOperationException("An out argument must not read its getter."); } set { Writes++; _value = value; } }
        public PhpValue ValueProperty { get { Reads++; return _phpValue; } set { Writes++; _phpValue = value; } }
        public PhpAlias AliasProperty { get { Reads++; return _phpAlias; } set { Writes++; _phpAlias = value; } }
        public int this[int key] { get { Reads++; return _value; } set { Writes++; _value = value; } }
        public static int StaticThrowing { get { StaticReads++; throw new InvalidOperationException("An out argument must not read its getter."); } set { StaticWrites++; s_value = value; } }
        public int Peek() => _value;
        public long ValuePeek() => _phpValue.ToLong();
        public long AliasPeek() => _phpAlias.Value.ToLong();
        public static int StaticPeek() => s_value;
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
