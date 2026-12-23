using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Pchp.Core;
using Xunit;
using Xunit.Abstractions;

namespace ScriptsTest
{
    public class ScriptsTest
    {
        /// <summary>
        /// If the test returns this string, skip it.
        /// </summary>
        const string SkippedTestReturn = "***SKIP***";

        static readonly string[] AdditionalReferences = new[]
        {
            typeof(Peachpie.Library.Graphics.PhpGd2).Assembly.Location,
            typeof(Peachpie.Library.PDO.PDO).Assembly.Location,
            typeof(Peachpie.Library.PDO.Sqlite.PDOSqliteDriver).Assembly.Location,
            typeof(Peachpie.Library.Scripting.Standard).Assembly.Location,
            typeof(Peachpie.Library.XmlDom.XmlDom).Assembly.Location,
            typeof(Peachpie.Library.Network.CURLFunctions).Assembly.Location,
        };

        static readonly Context.IScriptingProvider _provider = Context.DefaultScriptingProvider; // use IScriptingProvider singleton 

        private readonly ITestOutputHelper _output;

        public ScriptsTest(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>
        /// Compiles and runs the script and compares its output, byte by byte, with the checked-in expected file
        /// (<c>name.expect</c>, or <c>name.lang-X.Y.expect</c> which also sets the language version the script is compiled with).
        /// Expected files are produced by real PHP, see <c>tests/readme.md</c>; PHP is not needed to run the tests.
        /// </summary>
        [SkippableTheory]
        [ScriptsListData]
        public void ScriptRunTest(string fname, string subdir, string expect)
        {
            // the test case is identified by "subdir/fname" (subdir uses '/') and the expected file name; see tests/known-failures.txt
            var testsdir = ScriptsListDataAttribute.TestsDirectory;
            var path = Path.Combine(testsdir, subdir, fname);
            var isSkipTest = new Regex(@"^skip(\([^)]*\))?_.*$"); // matches either skip_<smth>.php or skip(<reason>)_<smth>.php
            Skip.If(isSkipTest.IsMatch(fname));

            Assert.True(expect != null, $"Missing expected output '{Path.GetFileNameWithoutExtension(fname)}{ExpectedOutput.Extension}' for {Path.Combine(subdir, fname)}. Generate it with real PHP, see tests/readme.md.");

            ExpectedOutput.TryGetLanguageVersion(Path.GetFileNameWithoutExtension(fname), expect, out var languageVersion);

            _output.WriteLine("Testing {0} with {1} ...", fname, expect);

            // in-process FTP server for tests/ftp, started once; it replaces any PEACHPIE_FTP_TEST_* set outside
            FtpTestServer.EnsureStarted();

            // test script compilation and run it
            var result = CompileAndRun(path, languageVersion);

            // Skip if Peachpie wants it to
            Skip.If(Encoding.UTF8.GetString(result) == SkippedTestReturn);

            var expected = File.ReadAllBytes(Path.Combine(testsdir, subdir, expect));

            if (Environment.NewLine != "\n" && !expected.AsSpan().SequenceEqual(result))
            {
                // expected files are generated with PHP_EOL = "\n";
                // on Windows, PHP_EOL is "\r\n", so compare with CRLF turned to LF.
                // Only when the output differs as it is, so a script that prints "\r\n" itself (e.g. nl2br) is compared unchanged.
                result = CrLfToLf(result);
            }

            if (expected.AsSpan().SequenceEqual(result))
            {
                // passed: remove the output of an earlier failed run
                var actualPath = ActualOutputPath(subdir, expect);
                if (File.Exists(actualPath)) File.Delete(actualPath);
            }
            else
            {
                // keep PeachPie's output next to the test assembly, e.g. bin/Debug/net6.0/actual/operators/div_001.lang-7.4.actual
                var actualPath = WriteActualOutput(subdir, expect, result);

                // show the difference as text
                var expectedText = Encoding.UTF8.GetString(expected);
                var resultText = Encoding.UTF8.GetString(result);
                if (expectedText != resultText)
                {
                    throw new Xunit.Sdk.XunitException($"Output differs from {subdir}/{expect}. PeachPie's output: {actualPath}\n{TextDiff.Unified(expectedText, resultText, expect, "actual")}");
                }

                // texts are equal, bytes are not (e.g. invalid UTF-8 sequences)
                Assert.True(false, $"Output differs from {expect} in bytes that are not valid UTF-8.\nExpected: {System.Convert.ToHexString(expected)}\nActual:   {System.Convert.ToHexString(result)}");
            }
        }

        /// <summary>
        /// Writes the output of a failed test to <c>actual/subdir/name[.lang-X.Y].actual</c> in the test output folder (not in <c>tests/</c>).
        /// </summary>
        static string WriteActualOutput(string subdir, string expect, byte[] result)
        {
            var path = ActualOutputPath(subdir, expect);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, result);
            return path;
        }

        static string ActualOutputPath(string subdir, string expect) => Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "actual", subdir,
            expect.Substring(0, expect.Length - ExpectedOutput.Extension.Length) + ".actual"));

        static byte[] CrLfToLf(byte[] bytes)
        {
            var result = new List<byte>(bytes.Length);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n')
                {
                    continue;
                }

                result.Add(bytes[i]);
            }

            return result.ToArray();
        }

        byte[] CompileAndRun(string path, Version languageVersion)
        {
            var outputStream = new MemoryStream();

            using (var ctx = Context.CreateEmpty())
            {
                // mimic the execution in the given folder
                ctx.RootPath = ctx.WorkingDirectory = Path.GetDirectoryName(path);

                // redirect text output, no BOM
                ctx.Output = new StreamWriter(outputStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true };
                ctx.OutputStream = outputStream;

                // Compile and load 
                var script = _provider.CreateScript(new Context.ScriptOptions
                {
                    Context = ctx,
                    IsSubmission = false,
                    EmitDebugInformation = true,
                    Location = new Location(path, 0, 0),
                    AdditionalReferences = AdditionalReferences,
                    LanguageVersion = languageVersion,
                }, File.ReadAllText(path));

                // run
                try
                {
                    script.Evaluate(ctx, ctx.Globals, null);
                }
                catch (ScriptDiedException ex)
                {
                    ex.ProcessStatus(ctx);
                }
            }

            //
            return outputStream.ToArray();
        }
    }
}
