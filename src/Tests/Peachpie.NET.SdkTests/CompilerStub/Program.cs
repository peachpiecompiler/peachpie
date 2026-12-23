using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace Peachpie.NET.SdkTests.CompilerStub
{
    static class Program
    {
        static int Main(string[] args)
        {
            var mode = args.Single(arg => arg.StartsWith("/output-name:", StringComparison.Ordinal)).Substring(13);
            switch (mode)
            {
                case "success": return 0;
                case "silent1": return 1;
                case "silent137": return 137;
                case "plainout": Console.WriteLine("Out of memory."); return 134;
                case "plainerr": Console.Error.WriteLine("Out of memory."); return 134;
                case "warning":
                case "warning-success":
                    Console.Error.WriteLine("main.php(1,1): warning PHP5000: test warning");
                    return mode == "warning" ? 1 : 0;
                case "errorout":
                    Console.WriteLine("main.php(1,1): error PHP1000: test error");
                    return 1;
                case "errorerr":
                    Console.Error.WriteLine("main.php(1,1): error PHP1000: test error");
                    return 1;
                case "drain":
                    for (var i = 0; i < 256; i++)
                    {
                        Console.WriteLine("output " + i);
                        Console.Error.WriteLine("stderr " + i);
                    }
                    Console.Error.WriteLine("main.php(1,1): error PHP1000: final error");
                    return 1;
                case "kill":
                    Process.GetCurrentProcess().Kill();
                    Thread.Sleep(Timeout.Infinite);
                    return 1;
                case "wait":
                    Console.WriteLine("COMPILER_READY");
                    Thread.Sleep(Timeout.Infinite);
                    return 1;
                case "oom":
                    // Only this child's heap is limited by its runtimeconfig.
                    GC.KeepAlive(new byte[128 * 1024 * 1024]);
                    return 1;
                default: throw new ArgumentException("Unknown compiler mode: " + mode);
            }
        }
    }
}
