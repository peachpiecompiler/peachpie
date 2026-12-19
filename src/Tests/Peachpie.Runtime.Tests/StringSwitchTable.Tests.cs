using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class StringSwitchTableTests
    {
        [TestMethod]
        public void FirstNumericMatch()
        {
            var table = new Comparison.StringSwitchTable(new[]
            {
                "9007199254740993", "9007199254740992", "9.007199254740992e15", "01", "1", "1.0",
            });
            Assert.IsTrue(table.TryGetValue("9007199254740992", out var index));
            Assert.AreEqual(1, index);
            Assert.IsTrue(table.TryGetValue("9.007199254740992e15", out index));
            Assert.AreEqual(0, index);
            Assert.IsTrue(table.TryGetValue("1e0", out index));
            Assert.AreEqual(3, index);
        }

        [TestMethod]
        public void MatchesSequentialComparison()
        {
            var labels = new[]
            {
                "9007199254740993", "9007199254740992", "9.007199254740992e15",
                "0", "00", "0.0", "-0", "1", "01", "1.0", "1e0", "1 ", " 1", "0x10", "16",
                "9223372036854775807", "9223372036854775808", "9223372036854775809",
                "1e999", "2e999", "-1e999", "-2e999", "-9223372036854775809", "-9223372036854775810",
                "", "abc", "ABC", "a\0b", "日本語", "abc",
            };
            var values = labels.Concat(new[]
            {
                "1\t", "\v1", "+1", "1.00000000000000001", "1e-999", "0X10", "010", "00 ", "1f", "NaN", "INF", "missing", "\u00a01", "\u20031", "\t1", "\n1",
            }).ToArray();

            // Vary label order as well as the subject: equality need not be transitive.
            for (int offset = 0; offset < labels.Length; offset++)
            {
                var ordered = labels.Skip(offset).Concat(labels.Take(offset)).ToArray();
                var table = new Comparison.StringSwitchTable(ordered);
                foreach (var value in values)
                {
                    int expected = Array.FindIndex(ordered, label => Comparison.Ceq(value, label));
                    Assert.AreEqual(expected >= 0, table.TryGetValue(value, out var actual), value);
                    if (expected >= 0) Assert.AreEqual(expected, actual, value);
                }
            }
        }

        [TestMethod]
        public void OrdinalLabelsAndDuplicates()
        {
            var labels = new[] { "alpha", "ALPHA", "", "a\0b", "日本語", "alpha" };
            var table = new Comparison.StringSwitchTable(labels);
            labels[0] = "changed";
            Assert.IsTrue(table.TryGetValue("alpha", out var index));
            Assert.AreEqual(0, index);
            Assert.IsTrue(table.TryGetValue("ALPHA", out index));
            Assert.AreEqual(1, index);
            Assert.IsTrue(table.TryGetValue("", out index));
            Assert.AreEqual(2, index);
            Assert.IsFalse(table.TryGetValue(null, out _));
            Assert.IsFalse(table.TryGetValue("changed", out _));
            Assert.IsFalse(table.TryGetValue("missing", out _));
        }

        [TestMethod]
        public void ConcurrentLookups()
        {
            var table = new Comparison.StringSwitchTable(new[] { "01", "1.0", "alpha" });
            Parallel.For(0, 1000, i =>
            {
                Assert.IsTrue(table.TryGetValue("1e0", out var index));
                Assert.AreEqual(0, index);
                Assert.IsTrue(table.TryGetValue("alpha", out index));
                Assert.AreEqual(2, index);
            });
        }

        [TestMethod]
        public void InvalidLabels()
        {
            Assert.ThrowsException<ArgumentNullException>(() => new Comparison.StringSwitchTable(null));
            Assert.ThrowsException<ArgumentException>(() => new Comparison.StringSwitchTable(new string[] { null }));
            Assert.IsFalse(new Comparison.StringSwitchTable(Array.Empty<string>()).TryGetValue("", out _));
        }
    }
}
