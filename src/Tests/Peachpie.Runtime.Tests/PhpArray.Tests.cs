using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class PhpArrayTest
    {
        static long Current(PhpArray array) => ((IPhpEnumerator)array).CurrentValue.ToLong();

        static bool Next(PhpArray array) => ((IPhpEnumerator)array).MoveNext();

        [TestMethod]
        public void WrittenCopyOfExhaustedArrayStartsAtFirstElement()
        {
            var a = PhpArray.New(1, 2);
            while (Next(a)) { }

            var copy = a.DeepCopy();
            Assert.IsTrue(((IPhpEnumerator)copy).AtEnd);

            copy.Add(3);
            Assert.AreEqual(1, Current(copy));
            Assert.IsTrue(((IPhpEnumerator)a).AtEnd);
        }

        [TestMethod]
        public void CopyKeepsInternalPointer()
        {
            var a = PhpArray.New(1, 2, 3);
            Next(a);

            var copy = a.DeepCopy();
            var constructed = new PhpArray(a);
            var clone = (PhpArray)a.Clone();

            Assert.AreEqual(2, Current(copy));
            Assert.AreEqual(2, Current(constructed));
            Assert.AreEqual(2, Current(clone));

            // the pointers move independently
            Next(copy);
            Assert.AreEqual(3, Current(copy));
            Assert.AreEqual(2, Current(a));

            // writing to the copy separates the shared table and keeps the position
            constructed.Add(4);
            Assert.AreEqual(2, Current(constructed));
            Assert.AreEqual(2, Current(a));
        }
    }
}
