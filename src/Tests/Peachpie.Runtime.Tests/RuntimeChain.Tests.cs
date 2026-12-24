using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq.Expressions;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Dynamic.RuntimeChain;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class RuntimeChainTest
    {
        readonly Context _context = Context.CreateEmpty();

        public class X : stdClass
        {
            // NOTE: stdClass has runtime fields

            public PhpValue prop = PhpValue.Null;
        }

        [TestMethod]
        public void TestProperties()
        {
            var value = new X()
            {
                prop = PhpValue.FromClass(new X()
                {
                    prop = 666,
                }),
            };

            // Construct the chain:
            // (new X)->prop->prop

            var chain1 = new Value<Property<Property<ChainEnd>>>();
            chain1.Next.Name = "prop";
            chain1.Next.Next.Name = "prop";

            //
            //var expression = chain1.BindRead(
            //    receiver: new DynamicMetaObject(Expression.Constant(value), BindingRestrictions.Empty, value),
            //    self: Expression.Constant(chain1),
            //    classContext: null,
            //    context: new DynamicMetaObject(Expression.Constant(_context), BindingRestrictions.Empty, _context));

            //// test the expression
            //var lambda = Expression.Lambda(expression.Expression);
            //var result = lambda.Compile().DynamicInvoke();

            // READ

            var result = chain1.GetValue(PhpValue.FromClass(value), _context, null);
            Assert.AreEqual(result.ToLong(), 666);

            // ENSURE $$->prop->prop = 123

            var alias = PhpValue.CreateAlias(PhpValue.Null);
            var propertyref = chain1.GetAlias(ref alias, _context, null);
            propertyref.Value = 123;

            //
            Assert.IsNotNull(alias.Object);
            result = chain1.GetValue(alias, _context, null);
            Assert.AreEqual(result.ToLong(), 123);
        }

        [TestMethod]
        public void TestArrayItem()
        {
            var value = new PhpArray() { 666 };

            // Construct the chain:
            // (array)[0]

            var chain1 = new Value<ArrayItem<ChainEnd>>();
            chain1.Next.Key = 0;

            //
            // READ

            var result = chain1.GetValue(value, _context, null);
            Assert.AreEqual(result.ToLong(), 666);

            // ENSURE $$[0] = 666

            var alias = PhpValue.CreateAlias(PhpValue.Null);
            var itemref = chain1.GetAlias(ref alias, _context, null);
            itemref.Value = 666;

            //
            Assert.IsNotNull(alias.Object);
            result = chain1.GetValue(alias, _context, null);
            Assert.AreEqual(result.ToLong(), 666);
        }

        public class ClrStorage
        {
            public int Field = 4;
            public static int StaticField = 4;
            public static int StaticReads, StaticWrites;
            static int _staticValue;
            public static int StaticProperty { get { StaticReads++; return _staticValue; } set { StaticWrites++; _staticValue = value; } }
            public static int StaticPeek() => _staticValue;
            public static void StaticOut(out int n) { n = 19; }
            PhpValue _phpValue = 4;
            PhpAlias _aliasValue = PhpAlias.Create(4);
            public int ValueReads, ValueWrites, AliasReads, AliasWrites;
            public PhpValue ValueProperty { get { ValueReads++; return _phpValue; } set { ValueWrites++; _phpValue = value; } }
            public PhpAlias AliasProperty { get { AliasReads++; return _aliasValue; } set { AliasWrites++; _aliasValue = value; } }
            public long ValuePeek() => _phpValue.ToLong();
            public long AliasPeek() => _aliasValue.Value.ToLong();
            public object ObjectField = 4;
            public object ObjectProperty { get; set; } = 4;
            public int Reads, Writes;
            int _value = 4;
            public int Property { get { Reads++; return _value; } set { Writes++; _value = value; } }
            public int WriteOnly { get { throw new InvalidOperationException("out must not read"); } set { _value = value; } }
            public int Peek() => _value;
            public readonly int ReadOnly = 4;
        }

        [TestMethod]
        public void ClrFieldReferenceWritesThrough()
        {
            var storage = new ClrStorage();
            var value = PhpValue.FromClass(storage);
            var chain = new Property<ChainEnd> { Name = nameof(ClrStorage.Field) };
            var alias = chain.GetAlias(ref value, _context, null);
            alias.Value = alias.Value.ToLong() + 3;
            Assert.AreEqual(7, storage.Field);
            storage.Field = 9;
            Assert.AreEqual(9L, alias.Value.ToLong());
        }

        [TestMethod]
        public void ClrPropertyOutDoesNotRead()
        {
            var storage = new ClrStorage();
            var value = PhpValue.FromClass(storage);
            var chain = new Property<ChainEnd> { Name = nameof(ClrStorage.Property) };
            var alias = chain.GetAlias(ref value, _context, null);
            Assert.AreEqual(0, storage.Reads);
            alias.Value = 19;
            Assert.AreEqual(19, storage.Peek());
            Assert.AreEqual(0, storage.Reads);
            Assert.AreEqual(1, storage.Writes);
            chain.Name = nameof(ClrStorage.WriteOnly);
            chain.GetAlias(ref value, _context, null).Value = 23;
            Assert.AreEqual(23, storage.Peek());
        }

        [TestMethod]
        public void ClrArrayAndListReferencesKeepTheirStorage()
        {
            var array = new[] { 4 };
            var value = PhpValue.FromClass(array);
            var chain = new Value<ArrayItem<ChainEnd>>();
            chain.Next.Key = 0;
            var alias = chain.GetAlias(ref value, _context, null);
            alias.Value = alias.Value.ToLong() + 3;
            Assert.AreEqual(7, array[0]);
            Assert.AreSame(array, value.Object);
            var list = new List<int> { 4 };
            value = PhpValue.FromClass(list);
            chain.GetAlias(ref value, _context, null).Value = 19;
            Assert.AreEqual(19, list[0]);
            Assert.AreSame(list, value.Object);
        }

        [TestMethod]
        public void ClrAppendReferenceWritesThrough()
        {
            var list = new List<int> { 4 };
            var value = PhpValue.FromClass(list);
            var chain = new ArrayNewItem<ChainEnd>();
            chain.GetAlias(ref value, _context, null).Value = 19;
            CollectionAssert.AreEqual(new[] { 4, 19 }, list);
        }

        [TestMethod]
        public void ClrObjectSlotsPreserveScalars()
        {
            var storage = new ClrStorage();
            var value = PhpValue.FromClass(storage);
            var property = new Property<ChainEnd> { Name = nameof(ClrStorage.ObjectField) };
            property.GetAlias(ref value, _context, null).Value = 7;
            Assert.AreEqual(7L, storage.ObjectField);
            property.Name = nameof(ClrStorage.ObjectProperty);
            property.GetAlias(ref value, _context, null).Value = 19;
            Assert.AreEqual(19L, storage.ObjectProperty);
            var array = new object[] { 4 };
            value = PhpValue.FromClass(array);
            var item = new ArrayItem<ChainEnd> { Key = 0 };
            item.GetAlias(ref value, _context, null).Value = 23;
            Assert.AreEqual(23L, array[0]);
        }

        [TestMethod]
        public void ClrStaticStorageDoesNotReadOut()
        {
            var type = Pchp.Core.Reflection.PhpTypeInfoExtension.GetPhpTypeInfo(typeof(ClrStorage));
            var root = PhpValue.FromClass(type);
            var chain = new StaticProperty<ChainEnd> { Name = nameof(ClrStorage.StaticField) };
            chain.CaptureValue(_context, type, default);
            chain.GetAlias(ref root, _context, null).Value = 7;
            Assert.AreEqual(7, ClrStorage.StaticField);
            ClrStorage.StaticReads = ClrStorage.StaticWrites = 0;
            chain.Name = nameof(ClrStorage.StaticProperty);
            chain.CaptureValue(_context, type, default);
            chain.GetAlias(ref root, _context, null).Value = 19;
            Assert.AreEqual(0, ClrStorage.StaticReads);
            Assert.AreEqual(1, ClrStorage.StaticWrites);
            Assert.AreEqual(19, ClrStorage.StaticPeek());
        }

        [TestMethod]
        public void ClrPhpValueAndAliasPropertiesWriteThrough()
        {
            var storage = new ClrStorage();
            var value = PhpValue.FromClass(storage);
            var chain = new Property<ChainEnd> { Name = nameof(ClrStorage.ValueProperty) };
            chain.GetAlias(ref value, _context, null).Value = 19;
            Assert.AreEqual(0, storage.ValueReads);
            Assert.AreEqual(1, storage.ValueWrites);
            Assert.AreEqual(19L, storage.ValuePeek());
            chain.Name = nameof(ClrStorage.AliasProperty);
            chain.GetAlias(ref value, _context, null).Value = 23;
            Assert.AreEqual(0, storage.AliasReads);
            Assert.AreEqual(1, storage.AliasWrites);
            Assert.AreEqual(23L, storage.AliasPeek());
        }

        [TestMethod]
        public void ClrReadOnlyReferenceIsRejected()
        {
            var value = PhpValue.FromClass(new ClrStorage());
            var chain = new Property<ChainEnd> { Name = nameof(ClrStorage.ReadOnly) };
            try
            {
                chain.GetAlias(ref value, _context, null);
                Assert.Fail("A readonly CLR field cannot be passed by reference.");
            }
            catch (Pchp.Library.Spl.Error) { }
        }
    }
}
