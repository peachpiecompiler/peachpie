using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Pchp.CodeAnalysis;
using Pchp.CodeAnalysis.CommandLine;
using Pchp.Core;
using Xunit;

namespace Peachpie.AspNetCore.Web.Tests
{
    internal static class TestScripts
    {
        // Compile fixtures with the source compiler, without requiring published SDK packages.
        // /autoload:files is the compiler input produced for Composer's autoload.files.
        public static readonly string AssemblyName = Compile().GetName().Name!;

        static Assembly Compile()
        {
            var root = Path.Combine(AppContext.BaseDirectory, "Scripts");
            var arguments = PhpCommandLineParser.Default.Parse(new[]
            {
                "/target:library", "/optimize:1", "/autoload:files,autoload.php",
            }, root, sdkDirectory: null, additionalReferenceDirectories: null);
            var options = (PhpCompilationOptions)arguments.CompilationOptions;
            var trees = Directory.GetFiles(root, "*.php", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => PhpSyntaxTree.ParseCode(SourceText.From(File.ReadAllText(path), Encoding.UTF8),
                    PhpParseOptions.Default, PhpParseOptions.Default, path));
            var compilation = PhpCompilation.Create("Peachpie.ScriptRunner.TestScripts",
                options: options, syntaxTrees: trees,
                references: References().Select(assembly => MetadataReference.CreateFromFile(assembly.Location)));
            using var stream = new MemoryStream();
            var result = compilation.Emit(stream);
            Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
            stream.Position = 0;
            return AssemblyLoadContext.Default.LoadFromStream(stream);
        }

        static IEnumerable<Assembly> References()
        {
            var assemblies = new List<Assembly>
            {
                typeof(object).Assembly, typeof(Context).Assembly, typeof(Pchp.Library.Strings).Assembly,
                typeof(WorkerGate).Assembly,
            };
            var seen = new HashSet<Assembly>(assemblies);
            for (int i = 0; i < assemblies.Count; i++)
            {
                foreach (var name in assemblies[i].GetReferencedAssemblies())
                {
                    var assembly = Assembly.Load(name);
                    if (seen.Add(assembly)) assemblies.Add(assembly);
                }
            }
            return assemblies;
        }
    }
}
