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
        public void ScriptRunTest(string fname, string subdir, string testsdir, string expect)
        {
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

            if (!expected.AsSpan().SequenceEqual(result))
            {
                // show the difference as text
                var expectedText = Encoding.UTF8.GetString(expected);
                var resultText = Encoding.UTF8.GetString(result);
                Assert.Equal(expectedText, resultText);

                // texts are equal, bytes are not (e.g. invalid UTF-8 sequences)
                Assert.True(false, $"Output differs from {expect} in bytes that are not valid UTF-8.\nExpected: {System.Convert.ToHexString(expected)}\nActual:   {System.Convert.ToHexString(result)}");
            }
        }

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

        static byte[] CompileAndRun(string path, Version languageVersion)
        {
            var outputStream = new MemoryStream();
            ScriptRunner.CompileAndRun(path, languageVersion, outputStream);
            return outputStream.ToArray();
        }
    }
}
