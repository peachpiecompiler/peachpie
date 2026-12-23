using System;
using System.IO;
using System.Text;
using Pchp.Core;

namespace ScriptsTest
{
    /// <summary>
    /// Compiles and runs one test script the way <c>Peachpie.ScriptTests</c> does.
    /// Also compiled into <c>Peachpie.Test</c> (single-script runner), so both run scripts the same way.
    /// </summary>
    public static class ScriptRunner
    {
        /// <summary>
        /// Libraries referenced by the compiled scripts, besides the default ones.
        /// </summary>
        public static readonly string[] AdditionalReferences = new[]
        {
            typeof(Peachpie.Library.Graphics.PhpGd2).Assembly.Location,
            typeof(Peachpie.Library.PDO.PDO).Assembly.Location,
            typeof(Peachpie.Library.PDO.Sqlite.PDOSqliteDriver).Assembly.Location,
            typeof(Peachpie.Library.Scripting.Standard).Assembly.Location,
            typeof(Peachpie.Library.XmlDom.XmlDom).Assembly.Location,
            typeof(Peachpie.Library.Network.CURLFunctions).Assembly.Location,
        };

        static readonly Context.IScriptingProvider _provider = Context.DefaultScriptingProvider; // use IScriptingProvider singleton 

        /// <summary>
        /// Compiles the script at <paramref name="path"/> for <paramref name="languageVersion"/> (<c>null</c>: the default),
        /// runs it in its folder and writes its output to <paramref name="outputStream"/>.
        /// An uncaught .NET exception propagates; the output written so far stays in the stream.
        /// </summary>
        public static void CompileAndRun(string path, Version languageVersion, Stream outputStream)
        {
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
        }
    }
}
