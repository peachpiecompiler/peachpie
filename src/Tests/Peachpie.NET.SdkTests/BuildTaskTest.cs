using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Peachpie.NET.SdkTests
{
    [TestClass]
    public class BuildTaskTest
    {
        [DataTestMethod]
        [DataRow("success", 0, false, false)]
        [DataRow("silent1", 1, false, false)]
        [DataRow("silent137", 137, false, false)]
        [DataRow("plainout", 134, false, false)]
        [DataRow("plainerr", 134, false, false)]
        [DataRow("warning", 1, false, true)]
        [DataRow("warning-success", 0, false, true)]
        [DataRow("errorout", 1, true, false)]
        [DataRow("errorerr", 1, true, false)]
        [DataRow("drain", 1, true, false)]
        public async Task CompilerExitTest(string mode, int exitCode, bool compilerError, bool warning)
        {
            var result = await RunCompiler(mode);
            Assert.AreEqual(exitCode == 0, result.Success, result.Output);
            Assert.IsFalse(result.Output.Contains("MSB4181"), result.Output);

            if (exitCode != 0 && !compilerError)
            {
                AssertExitError(result.Output, exitCode);
            }
            else
            {
                Assert.IsFalse(result.Output.Contains("PeachPie compiler exited with code "), result.Output);
            }

            if (compilerError)
            {
                StringAssert.Contains(result.Output, "error PHP1000: ");
            }
            if (warning)
            {
                StringAssert.Contains(result.Output, "warning PHP5000: test warning");
            }
            if (mode == "plainout" || mode == "plainerr")
            {
                StringAssert.Contains(result.Output, "Out of memory.");
            }
            if (mode == "drain")
            {
                StringAssert.Contains(result.Output, "output 255");
                StringAssert.Contains(result.Output, "stderr 255");
                StringAssert.Contains(result.Output, "error PHP1000: final error");
            }
        }

        [DataTestMethod]
        [DataRow("kill", 137)]
        [DataRow("oom", 134)]
        public async Task TerminatedCompilerTest(string mode, int exitCode)
        {
            RequireUnix();
            var result = await RunCompiler(mode);
            Assert.IsFalse(result.Success, result.Output);
            Assert.IsFalse(result.Output.Contains("MSB4181"), result.Output);
            AssertExitError(result.Output, exitCode);
        }

        [TestMethod]
        public async Task CancelledCompilerTest()
        {
            RequireUnix();
            var result = await RunCompiler("wait", cancel: true);
            Assert.IsFalse(result.Success, result.Output);
            StringAssert.Contains(result.Output, "Cancelled by user");
            Assert.IsFalse(result.Output.Contains("PeachPie compiler exited with code "), result.Output);
        }

        static void RequireUnix()
        {
            if (Environment.OSVersion.Platform != PlatformID.Unix)
            {
                Assert.Inconclusive("This test uses Unix termination and signal conventions.");
            }
        }

        static void AssertExitError(string output, int exitCode)
        {
            var reason = exitCode == 137 && Environment.OSVersion.Platform == PlatformID.Unix
                ? " (killed, possibly out of memory)"
                : string.Empty;
            StringAssert.Contains(output, $"error : PeachPie compiler exited with code {exitCode}{reason}.");
        }

        static async Task<(bool Success, string Output)> RunCompiler(string mode, bool cancel = false)
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "compiler-output", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var start = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
            foreach (var arg in new[]
            {
                "msbuild", Path.Combine(AppContext.BaseDirectory, "CompilerTask.proj"),
                "-nologo", "-v:n", "-m:1", "-nr:false",
                "-p:TaskAssembly=" + Path.Combine(AppContext.BaseDirectory, "Peachpie.NET.Sdk.dll"),
                "-p:CompilerStub=" + Path.Combine(AppContext.BaseDirectory,
                    Environment.OSVersion.Platform == PlatformID.Win32NT ? "CompilerStub.exe" : "CompilerStub"),
                "-p:OutDir=" + directory, "-p:Mode=" + mode,
            })
            {
                start.ArgumentList.Add(arg);
            }

            var output = new ConcurrentQueue<string>();
            var ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            DataReceivedEventHandler receive = (sender, e) =>
            {
                if (e.Data != null)
                {
                    output.Enqueue(e.Data);
                    if (e.Data.Contains("COMPILER_READY")) ready.TrySetResult(true);
                }
            };

            using (var process = new Process { StartInfo = start })
            {
                process.OutputDataReceived += receive;
                process.ErrorDataReceived += receive;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                try
                {
                    if (cancel)
                    {
                        await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));
                        // Signal only the MSBuild process started by this test.
                        using (var signal = Process.Start("/bin/sh", "-c \"kill -INT " + process.Id + "\""))
                        {
                            await signal.WaitForExitAsync();
                            Assert.AreEqual(0, signal.ExitCode);
                        }
                    }

                    await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60));
                    return (process.ExitCode == 0, string.Join(Environment.NewLine, output));
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                        await process.WaitForExitAsync();
                    }
                    Directory.Delete(directory, recursive: true);
                }
            }
        }
    }
}
