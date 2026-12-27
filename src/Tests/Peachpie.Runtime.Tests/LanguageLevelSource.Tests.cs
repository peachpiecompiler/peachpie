using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// Language versions are compared only in the language level files (<c>LanguageLevelExtensions.cs</c>);
    /// elsewhere a version may be read to report it or to pass it on, never compared (rule R1).
    /// </summary>
    [TestClass]
    public class LanguageLevelSourceTests
    {
        /// <summary>Lines that compare a language version, or read the Context's level directly.</summary>
        static readonly Regex[] s_comparisons =
        {
            new Regex(@"\bIsPhp7\w*\b"),
            new Regex(@"\.(Major|Minor)\s*(<(?!<)|>(?!>)|==|!=)"),
            new Regex(@"\b\w*(LanguageVersion|LangVersion|language)\b(\(\))?\s*(<(?!<)|>(?!>)|==|!=)(?!\s*null)"),
            new Regex(@"\b(LanguageVersion|LangVersion)\b.*\bCompareTo\b"),
        };

        /// <summary><c>Context.TargetPhpLanguage</c>, allowed in the Context's own files.</summary>
        static readonly Regex s_targetPhpLanguage = new Regex(@"\bTargetPhpLanguage\b(?!Attribute)");

        /// <summary>The files where version comparisons live.</summary>
        static readonly string[] s_levelFiles = { "LanguageLevelExtensions.cs" };

        /// <summary>
        /// Comparisons not moved yet, with their number of lines. The list only shrinks: a site that moves lowers its count.
        /// </summary>
        static readonly Dictionary<string, int> s_allowed = new Dictionary<string, int>
        {
            // compiler level checks (B2)
            { "Peachpie.CodeAnalysis/CodeGen/CodeGenerator.ArgumentWarning.cs", 4 },
            { "Peachpie.CodeAnalysis/CodeGen/CodeGenerator.ConversionPlan.cs", 1 },
            { "Peachpie.CodeAnalysis/CodeGen/Graph/BoundExpression.cs", 16 },
            { "Peachpie.CodeAnalysis/FlowAnalysis/ExpressionAnalysis.cs", 3 },
            { "Peachpie.CodeAnalysis/FlowAnalysis/AnalysisFacts.cs", 2 },
            // binder checks of the calling module's level (B2)
            { "Peachpie.Runtime/Dynamic/ConvertExpression.cs", 3 },
            // PhpType(MinimumLangVersion) (B4)
            { "Peachpie.CodeAnalysis/Semantics/Model/GlobalSymbolProvider.cs", 1 },
            // parses and compares the option itself
            { "Peachpie.CodeAnalysis/CommandLine/PhpParseOptions.cs", 1 },
        };

        [TestMethod]
        public void VersionComparisonsOnlyInLanguageLevelFiles()
        {
            var found = FindComparisons(SourceDirectory());

            var unexpected = found
                .Where(f => !s_allowed.TryGetValue(f.Key, out var count) || f.Value.Count > count)
                .SelectMany(f => f.Value)
                .ToList();
            Assert.AreEqual(0, unexpected.Count, "Language version compared outside LanguageLevelExtensions.cs; add a member there instead:\n" + string.Join("\n", unexpected));

            var stale = s_allowed
                .Where(a => !found.TryGetValue(a.Key, out var lines) || lines.Count < a.Value)
                .Select(a => a.Key)
                .ToList();
            Assert.AreEqual(0, stale.Count, "Fewer comparisons than allowed; lower the count in the list:\n" + string.Join("\n", stale));
        }

        /// <summary>The comparison lines, by file path relative to <c>src/</c>.</summary>
        static Dictionary<string, List<string>> FindComparisons(string src)
        {
            var found = new Dictionary<string, List<string>>();

            foreach (var path in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
            {
                var file = Path.GetRelativePath(src, path).Replace('\\', '/');
                if (IsExcluded(file)) continue;

                var lines = File.ReadLines(path)
                    .Select((line, index) => (line, index))
                    .Where(l => IsComparison(file, l.line))
                    .Select(l => $"{file}:{l.index + 1}: {l.line.Trim()}")
                    .ToList();

                if (lines.Count != 0) found[file] = lines;
            }

            return found;
        }

        /// <summary>Tests, build output, the SDK (Composer versions) and the language level files.</summary>
        static bool IsExcluded(string file) =>
            file.StartsWith("Tests/") || file.StartsWith("Peachpie.NET.Sdk/") ||
            file.Contains("/bin/") || file.Contains("/obj/") ||
            s_levelFiles.Contains(Path.GetFileName(file));

        static bool IsComparison(string file, string line)
        {
            var text = line.TrimStart();
            if (text.StartsWith("//") || text.StartsWith("*")) return false;

            return s_comparisons.Any(r => r.IsMatch(line)) ||
                (s_targetPhpLanguage.IsMatch(line) && !Path.GetFileName(file).StartsWith("Context"));
        }

        static string SourceDirectory()
        {
            var dir = Directory.GetCurrentDirectory();
            while (!File.Exists(Path.Combine(dir, "Peachpie.sln")))
            {
                dir = Path.GetDirectoryName(dir) ?? throw new DirectoryNotFoundException("Peachpie.sln not found above " + Directory.GetCurrentDirectory());
            }

            return Path.Combine(dir, "src");
        }
    }
}
