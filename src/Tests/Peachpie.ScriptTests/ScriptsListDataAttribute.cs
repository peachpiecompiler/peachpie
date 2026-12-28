using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Xunit;
using Xunit.Sdk;

namespace ScriptsTest
{
    /// <summary>
    /// Provides enumeration of php test files to be used by xUnit.
    /// </summary>
    /// <remarks>
    /// Each script is run once per expected-output file next to it:
    /// <c>name.expect</c> (default language version) and <c>name.lang-X.Y.expect</c> (language version X.Y).
    /// A script without any expected file is still listed (with <c>expect</c> set to <c>null</c>), so the test fails.
    /// </remarks>
    sealed class ScriptsListDataAttribute : DataAttribute
    {
        static string GetRootDirectory()
        {
            var d = Directory.GetCurrentDirectory();
            while (!File.Exists(Path.Combine(d, "Peachpie.sln")))
            {
                d = Path.GetDirectoryName(d);
            }

            return d;
        }

        /// <summary>
        /// Full path of the <c>tests</c> directory.
        /// </summary>
        public static string TestsDirectory => Path.Combine(GetRootDirectory(), "tests");

        public override IEnumerable<object[]> GetData(MethodInfo testMethod)
        {
            var testspath = TestsDirectory;
            Assert.True(Directory.Exists(testspath), $"Tests directory '{testspath}' cannot be found.");

            var files = Directory.GetFiles(testspath, "*.php", SearchOption.AllDirectories);
            Assert.NotEmpty(files);

            foreach (var f in files)
            {
                var fname = Path.GetFileName(f);
                var dir = Path.GetDirectoryName(f);
                var subdir = dir.Substring(testspath.Length + 1).Replace(Path.DirectorySeparatorChar, '/'); // the same name on every OS
                var name = Path.GetFileNameWithoutExtension(f);

                // name.expect, name.lang-X.Y.expect
                var expects = Directory.GetFiles(dir, name + ".*expect")
                    .Select(Path.GetFileName)
                    .Where(e => e == name + ExpectedOutput.Extension || ExpectedOutput.TryGetLanguageVersion(name, e, out _))
                    .OrderBy(e => e, StringComparer.Ordinal)
                    .ToList();

                if (expects.Count == 0)
                {
                    // separate file name and path so we see the file name in Test Explorer
                    yield return new object[] { fname, subdir, null };
                }
                else
                {
                    foreach (var e in expects)
                    {
                        yield return new object[] { fname, subdir, e };
                    }
                }
            }
        }
    }

    /// <summary>
    /// Naming of the expected-output files.
    /// </summary>
    static class ExpectedOutput
    {
        public const string Extension = ".expect";

        const string LangPrefix = ".lang-";

        /// <summary>
        /// Gets the language version from <c>name.lang-X.Y.expect</c>.
        /// </summary>
        public static bool TryGetLanguageVersion(string scriptName, string expectFile, out Version version)
        {
            version = null;

            var prefix = scriptName + LangPrefix;
            if (expectFile.StartsWith(prefix, StringComparison.Ordinal) && expectFile.EndsWith(Extension, StringComparison.Ordinal))
            {
                var v = expectFile.Substring(prefix.Length, expectFile.Length - prefix.Length - Extension.Length);
                return Version.TryParse(v, out version);
            }

            return false;
        }
    }
}
