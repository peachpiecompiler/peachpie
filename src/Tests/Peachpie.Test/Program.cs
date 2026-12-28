using System;
using System.IO;
using Pchp.Core;

namespace Peachpie.Test
{
    public class Program
    {
        const string ScriptPath = "index.php";

        const string Usage = "usage: Peachpie.Test [<script.php> [--lang X.Y]]";

        static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                // no arguments: compile and run index.php as a console application (debugging profile)
                RunIndex(args);
                return 0;
            }

            // <script.php> [--lang X.Y]: compile and run one script as Peachpie.ScriptTests does and print its output
            string path = null;
            Version languageVersion = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--lang" && i + 1 < args.Length && Version.TryParse(args[i + 1], out var v))
                {
                    languageVersion = v;
                    i++;
                }
                else if (path == null && !args[i].StartsWith("-"))
                {
                    path = args[i];
                }
                else
                {
                    Console.Error.WriteLine(Usage);
                    return 2;
                }
            }

            return RunScript(Path.GetFullPath(path), languageVersion);
        }

        static int RunScript(string fullpath, Version languageVersion)
        {
            if (!File.Exists(fullpath))
            {
                Console.Error.WriteLine($"file not found: {fullpath}");
                return 2;
            }

            var output = new MemoryStream();
            Exception error = null;
            try
            {
                ScriptsTest.ScriptRunner.CompileAndRun(fullpath, languageVersion, output);
            }
            catch (Exception ex)
            {
                error = ex;
            }

            // the bytes Peachpie.ScriptTests compares with the expected file
            using (var stdout = Console.OpenStandardOutput())
            {
                var bytes = output.ToArray();
                stdout.Write(bytes, 0, bytes.Length);
            }

            if (error != null)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine($"Uncaught .NET exception {error.GetType().FullName}: {error.Message}");
                Console.Error.WriteLine(error.StackTrace);
                return 1;
            }

            return 0;
        }

        static void RunIndex(string[] args)
        {
            // bootstrapper that compiles, loads and runs our script file

            var fullpath = Path.GetFullPath(ScriptPath);

            using (var ctx = Context.CreateConsole(string.Empty, args))
            {
                //
                var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions()
                {
                    Context = ctx,
                    Location = new Location(fullpath, 0, 0),
                    EmitDebugInformation = true,
                    IsSubmission = false,
                    AdditionalReferences = new string[] {
                        typeof(Program).Assembly.Location,
                        typeof(Library.XmlDom.DOMDocument).Assembly.Location,
                        typeof(Library.Graphics.PhpImage).Assembly.Location,
                        typeof(Library.MySql.MySql).Assembly.Location,
                        typeof(Library.Network.CURLFunctions).Assembly.Location,
                    },
                }, File.ReadAllText(fullpath));

                //
                script.Evaluate(ctx, ctx.Globals, null);
            }
        }
    }
}
