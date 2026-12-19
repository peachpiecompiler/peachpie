using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.CodeAnalysis;
using Pchp.CodeAnalysis.CommandLine;
using Peachpie.NET.Sdk.Tools;

namespace Peachpie.NET.SdkTests
{
    [TestClass]
    public class BuildTaskTest
    {
        const BindingFlags StaticMethods = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly Func<string, bool, IEnumerable<string>> Split = (Func<string, bool, IEnumerable<string>>)typeof(CommandLineParser)
            .GetMethod("SplitCommandLineIntoArguments", StaticMethods).CreateDelegate(typeof(Func<string, bool, IEnumerable<string>>));

        static readonly Func<string, string> RemoveQuotes = (Func<string, string>)typeof(CommandLineParser)
            .GetMethod("RemoveQuotesAndSlashes", StaticMethods).CreateDelegate(typeof(Func<string, string>));

        [DataTestMethod]
        [DataRow("")]
        [DataRow("plain")]
        [DataRow("with space")]
        [DataRow(@"\Example\People")]
        [DataRow(@"C:\some folder\")]
        [DataRow(@"\\server\share\")]
        [DataRow("a\"b")]
        [DataRow("a\\\"b")]
        [DataRow("\\\\")]
        [DataRow("a\\\\\"b")]
        public void ResponseFileArgument(string argument)
        {
            Assert.AreEqual(argument, RemoveQuotes(Split(ResponseFileUtilities.QuoteArgument(argument), false).SingleOrDefault() ?? ""));
        }

        [TestMethod]
        public void ResponseFileArgumentRoundTrips()
        {
            var random = new Random(1022);
            const string alphabet = "abc\\\" #,";
            for (int i = 0; i < 1000; i++)
            {
                var chars = new char[random.Next(1, 80)];
                for (int j = 0; j < chars.Length; j++)
                {
                    chars[j] = alphabet[random.Next(alphabet.Length)];
                }
                ResponseFileArgument(new string(chars));
            }
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow(@"Example\")]
        [DataRow(@"Example\Nested\")]
        public void ComposerNamespacePrefix(string prefix)
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".rsp");
            try
            {
                File.WriteAllText(path, ResponseFileUtilities.QuoteArgument("/autoload:psr-4," + prefix + ",src with space/"));
                var args = PhpCommandLineParser.Default.Parse(new[] { "@" + path }, Directory.GetCurrentDirectory(), null, null);
                var map = ((PhpCompilationOptions)args.CompilationOptions).Autoload_PSR4.Single();
                Assert.AreEqual(prefix, map.prefix);
                Assert.AreEqual("src with space/", map.path);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
