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
    /// <see cref="LevelVariable"/> limits the cases to one language level.
    /// </remarks>
    sealed class ScriptsListDataAttribute : DataAttribute
    {
        /// <summary>
        /// Environment variable that limits the cases to one language level: <c>X.Y</c> runs the <c>name.lang-X.Y.expect</c> files,
        /// <c>default</c> the <c>name.expect</c> files (and scripts without one). Not set: all of them.
        /// The functions and classes of a process are those imported by the modules loaded so far (by each module's level), so <c>build/test.sh</c> runs one process per level.
        /// </summary>
        public const string LevelVariable = "PEACHPIE_TEST_LEVEL";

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
                    if (!IsSelectedLevel(name, null)) continue;

                    // separate file name and path so we see the file name in Test Explorer
                    yield return new object[] { fname, subdir, null };
                }
                else
                {
                    foreach (var e in expects.Where(e => IsSelectedLevel(name, e)))
                    {
                        yield return new object[] { fname, subdir, e };
                    }
                }
            }
        }

        /// <summary>Whether the expected file <paramref name="expect"/> (<c>null</c>: none) is of the level <see cref="LevelVariable"/> selects.</summary>
        static bool IsSelectedLevel(string name, string expect)
        {
            var level = Environment.GetEnvironmentVariable(LevelVariable);
            if (string.IsNullOrEmpty(level)) return true;

            return expect != null && ExpectedOutput.TryGetLanguageVersion(name, expect, out var version)
                ? version.ToString(2) == level
                : level == "default";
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
