using System;
using BenchmarkDotNet.Running;

namespace Benchmarks
{
    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                var summary = BenchmarkRunner.Run<PhpArrayBenchmark>();
            }
            else
            {
                // dotnet run -c Release -- --filter *DeclaredType*
                BenchmarkSwitcher.FromTypes(new[] { typeof(PhpArrayBenchmark), typeof(DeclaredTypeBenchmark), typeof(OperatorBenchmark), typeof(CoerceToIntBenchmark), typeof(Php7NumericStringBenchmark), typeof(Php7LibraryParamBenchmark), typeof(Php7ArrayOperandBenchmark), typeof(ParamsElementsBenchmark), typeof(LooseComparerBenchmark) }).Run(args);
            }

            //var b = new PhpArrayBenchmark { Index = 47, };
            //for (int i = 0; i < 219200000; i++)
            //{
            //    b.ReadArrayItemsByStringKey();
            //}
        }
    }
}
