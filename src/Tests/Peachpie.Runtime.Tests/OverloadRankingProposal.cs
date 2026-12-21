using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core;
using Pchp.Core.Dynamic;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// Reference model of the overload ranking proposed for stage 4b (see the stage 4b report), applied to the calls of
    /// <see cref="OverloadRankingTest"/>. It is not used by PeachPie; it only computes which calls would choose a different overload.
    /// </summary>
    /// <remarks>
    /// Proposed ranking, per candidate:
    /// 1. per argument, <c>ConversionRank</c> from the shared resolver (<c>CoerceInternal</c>, the mode of library parameters) of the
    ///    argument's CLR type (for a <c>PhpValue</c>, the CLR type of its type code; an alias by its value) to the parameter type,
    ///    lowered to <c>None</c> where PHP rejects every value of that type (array or object to a scalar, a scalar to an array or class,
    ///    null to an array, class or callable);
    /// 2. arity first: the argument count fits the PHP parameters (mandatory..all, or a params array) &lt; too many arguments &lt; missing mandatory arguments
    ///    (PHP reports a wrong count as ArgumentCountError and a wrong type as TypeError, so a fitting count wins even when a conversion would fail);
    /// 3. then candidates whose arguments all rank below <c>None</c>; then the worst argument rank; then how many arguments have it;
    /// 4. then not expanding a params array, then fewer default values used, then fewer PHP parameters, then declaration order (metadata token).
    /// The choice does not depend on strict_types; the conversion after it does.
    /// The shared resolver has no plan for <c>IPhpCallable</c> and <c>byte[]</c> parameters, nor for a class instance to <c>PhpValue</c>, today; the model assumes ranks for them (see <see cref="Rank"/>).
    /// </remarks>
    [TestClass]
    public class OverloadRankingProposalTest
    {
        static bool IsScalar(Type t) =>
            t == typeof(bool) || t == typeof(long) || t == typeof(int) || t == typeof(double) || t == typeof(string) ||
            t == typeof(PhpString) || t == typeof(PhpNumber) || t == typeof(byte[]);

        /// <summary>Rank of an argument of CLR type <paramref name="arg"/> (<c>null</c>: PHP null) passed to <paramref name="p"/>.</summary>
        internal static ConversionRank Rank(Type arg, ParameterInfo p)
        {
            var t = p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType;
            if (p.IsDefined(typeof(ParamArrayAttribute))) t = t.GetElementType();
            if (t.IsEnum) t = typeof(long);

            if (arg == null)
            {
                if (t == typeof(PhpValue) || t == typeof(PhpAlias) || Nullable.GetUnderlyingType(t) != null) return ConversionRank.Identity;
                if (IsScalar(t)) return ConversionRank.Coercive;    // PHP 8.1+: deprecated, converted (internal functions)
                return ConversionRank.None;                         // array, class, callable: TypeError
            }

            if (arg == typeof(PhpArray) && IsScalar(t)) return ConversionRank.None;
            if (arg.IsClass && !IsScalar(arg) && arg != typeof(PhpArray) && arg != typeof(PhpAlias) && arg != typeof(object) && IsScalar(t)) return ConversionRank.None;  // object without __toString
            if (IsScalar(arg) && (t == typeof(PhpArray) || (t.IsClass && !IsScalar(t) && t != typeof(object) && !(t == typeof(IPhpCallable) && (arg == typeof(string) || arg == typeof(PhpString))))))
                return ConversionRank.None;
            if (IsScalar(arg) && t.IsInterface && t != typeof(IPhpCallable)) return ConversionRank.None;
            if (IsScalar(arg) && t == typeof(IPhpCallable) && arg != typeof(string) && arg != typeof(PhpString)) return ConversionRank.None;

            var argIsObject = arg.IsClass && !IsScalar(arg) && arg != typeof(PhpArray) && arg != typeof(PhpAlias) && arg != typeof(object);
            if (argIsObject && (t.IsClass || t.IsInterface) && t != typeof(object) && !t.IsAssignableFrom(arg)) return ConversionRank.None;

            if (arg == typeof(object)) arg = typeof(PhpValue);  // unknown static type

            // Targets the shared resolver has no plan for today (the runtime binder converts them itself); assumed ranks:
            if (t == typeof(PhpValue)) return arg == typeof(PhpValue) ? ConversionRank.Identity : ConversionRank.Lossless;   // any value boxes
            if (t == typeof(IPhpCallable))
            {
                // a callable string or array, or a callable object; decided by the value
                return arg == typeof(string) || arg == typeof(PhpString) || arg == typeof(PhpArray) || arg == typeof(PhpValue) || arg == typeof(PhpAlias) ? ConversionRank.Coercive : ConversionRank.None;
            }
            if (t == typeof(byte[]))
            {
                // the bytes of the string
                return arg == typeof(PhpString) ? ConversionRank.Lossless : IsScalar(arg) || arg == typeof(PhpValue) || arg == typeof(PhpAlias) ? ConversionRank.Coercive : ConversionRank.None;
            }

            var plan = ConversionResolver<Type, MethodInfo>.Resolve(arg, new TargetType<Type>(t, !t.IsValueType), ConversionMode.CoerceInternal, null, RuntimeTypeFacts.Instance);
            return plan.Rank;
        }

        sealed class Score
        {
            public int Arity; public bool AllConvert; public ConversionRank Worst; public int WorstCount; public bool Expanded; public int Defaults, Params, Token;
        }

        static Score Evaluate(MethodInfo m, Type[] args)
        {
            var ps = OverloadRankingTest.PhpParams(m);
            var hasparams = ps.Length != 0 && ps[^1].IsDefined(typeof(ParamArrayAttribute));
            var nfixed = hasparams ? ps.Length - 1 : ps.Length;
            var nmandatory = ps.Take(nfixed).Count(p => !p.HasDefaultValue && !p.IsOptional);

            var s = new Score { Params = ps.Length, Token = m.MetadataToken };
            s.Arity = args.Length < nmandatory ? 2 : (!hasparams && args.Length > ps.Length) ? 1 : 0;

            var ranks = new List<ConversionRank>();
            for (int i = 0; i < args.Length; i++)
            {
                if (i < nfixed) ranks.Add(Rank(args[i], ps[i]));
                else if (hasparams) { ranks.Add(Rank(args[i], ps[^1])); s.Expanded = true; }
            }
            s.Defaults = Math.Max(0, nfixed - args.Length);
            s.AllConvert = ranks.All(r => r != ConversionRank.None);
            s.Worst = ranks.Count == 0 ? ConversionRank.Identity : ranks.Max();
            s.WorstCount = ranks.Count(r => r == s.Worst);
            return s;
        }

        /// <summary>Index of the overload the proposed ranking chooses.</summary>
        internal static int Choose(MethodInfo[] ms, Type[] args) =>
            Enumerable.Range(0, ms.Length)
                .Select(i => (i, s: Evaluate(ms[i], args)))
                .OrderBy(x => x.s.Arity).ThenBy(x => x.s.AllConvert ? 0 : 1).ThenBy(x => x.s.Worst).ThenBy(x => x.s.WorstCount)
                .ThenBy(x => x.s.Expanded ? 1 : 0).ThenBy(x => x.s.Defaults).ThenBy(x => x.s.Params).ThenBy(x => x.s.Token)
                .First().i;

        /// <summary>PHP side of <see cref="OverloadRankingTest"/>'s rendering of a result.</summary>
        const string PhpPrelude = @"error_reporting(0);
function render($v, $depth = 0) {
    if (is_null($v)) return 'null';
    if (is_bool($v)) return $v ? 'true' : 'false';
    if (is_int($v)) return 'int(' . $v . ')';
    if (is_float($v)) return 'float(' . $v . ')';
    if (is_string($v)) return 'string(""' . str_replace(""\0"", '\\0', $v) . '"")';
    if (is_array($v)) {
        if ($depth > 1) return 'array#' . count($v);
        $items = [];
        foreach ($v as $k => $e) { if (count($items) >= 8) break; $items[] = $k . '=>' . render($e, $depth + 1); }
        return '[' . implode(', ', $items) . (count($v) > 8 ? ', ...' : '') . ']';
    }
    if (is_object($v)) return 'object(' . get_class($v) . ')';
    return gettype($v);
}
function row($id, $fn) {
    try { $r = render($fn()); } catch (\Throwable $e) { $r = 'throws ' . get_class($e); }
    echo $id, ""\t"", str_replace([""\n"", ""\t""], [' ', ' '], $r), ""\n"";
}
";

        static string Cell(string s) => s.Replace("|", "\\|").Length > 80 ? s.Replace("|", "\\|").Substring(0, 77) + "..." : s.Replace("|", "\\|");

        /// <summary>
        /// Writes the calls whose overload would change under the proposed ranking to <c>overload-proposal.md</c> next to the test assembly.
        /// Checks only that the model chooses an overload whose arguments all convert whenever one exists.
        /// </summary>
        /// <summary>Environment variable that enables <see cref="ProposedRankingReport"/>; normal runs and CI skip it.</summary>
        const string ReportVariable = "PEACHPIE_OVERLOAD_REPORT";

        [TestMethod, TestCategory("Report")]
        public void ProposedRankingReport()
        {
            // a reference model that runs library functions and writes report files, not a test of PeachPie:
            // run it explicitly with PEACHPIE_OVERLOAD_REPORT=1 dotnet test --filter TestCategory=Report
            if (Environment.GetEnvironmentVariable(ReportVariable) != "1")
            {
                Assert.Inconclusive($"Report generator; set {ReportVariable}=1 to run it.");
            }

            var sb = new StringBuilder();
            var tsv = new StringBuilder();
            var php = new StringBuilder("<?php\n// Calls of the stage 4b proposal report (OverloadRankingProposalTest), for real PHP. Output: id => result, rendered as the test renders it.\n");
            php.Append(PhpPrelude);
            int rows = 0, valueChanged = 0, typedChanged = 0, valueFromThrow = 0, typedFromThrow = 0;
            int sameResult = 0, otherResult = 0, notRun = 0;
            var perRoutine = new SortedDictionary<string, int[]>(StringComparer.Ordinal); // changed, same result, other result, not run

            sb.AppendLine("| Routine | Args | Pos | Kind | Path | Today | Proposed | Result today | Result proposed |");
            sb.AppendLine("|---|---:|---:|---|---|---|---|---|---|");

            foreach (var r in OverloadRankingTest.Rows())
            {
                rows++;
                foreach (var (path, args, today, todayText, run) in new[] { ("value", r.ValueArgs, r.Value, r.ValueText, r.RunValue), ("typed", r.TypedArgs, r.Typed, r.TypedText, r.RunTyped) })
                {
                    var proposed = Choose(r.Methods, args);
                    var best = Evaluate(r.Methods[proposed], args);
                    if (!best.AllConvert)
                    {
                        Assert.IsFalse(r.Methods.Any(m => { var e = Evaluate(m, args); return e.AllConvert && e.Arity <= best.Arity; }), $"{r.Name}: an overload of the same arity whose arguments all convert was not chosen");
                    }

                    if (proposed != today)
                    {
                        if (path == "value") { valueChanged++; if (today < 0) valueFromThrow++; } else { typedChanged++; if (today < 0) typedFromThrow++; }
                        if (!perRoutine.TryGetValue(r.Name, out var counts)) perRoutine[r.Name] = counts = new int[4];
                        counts[0]++;

                        string resToday = "(not run)", resProposed = "(not run)";
                        if (run != null)
                        {
                            resToday = run(-1);
                            resProposed = run(proposed);
                            if (resToday == resProposed) { sameResult++; counts[1]++; } else { otherResult++; counts[2]++; }
                        }
                        else { notRun++; counts[3]++; }

                        var id = valueChanged + typedChanged;
                        tsv.AppendLine(string.Join("\t", id, r.Name, r.Argc, r.Pos + 1, r.Kind, path, todayText, OverloadRankingTest.Sig(r.Methods[proposed]), best.AllConvert ? "1" : "0", resToday, resProposed));
                        if (r.PhpCall != null) php.AppendLine($"row({id}, function () {{ $m = \"ab\"; $m .= \"c\"; $x = 5; $r = &$x; return {r.PhpCall}; }});");
                        sb.AppendLine($"| {r.Name} | {r.Argc} | {r.Pos + 1} | {r.Kind} | {path} | {todayText} | {OverloadRankingTest.Sig(r.Methods[proposed])}{(best.AllConvert ? "" : " (no overload converts)")} | {Cell(resToday)} | {Cell(resProposed)} |");
                    }
                }
            }

            var summary = new StringBuilder();
            summary.AppendLine($"Calls: {rows} (each on two paths). Would change: value path {valueChanged} (of them {valueFromThrow} throw at bind time today), typed path {typedChanged} (of them {typedFromThrow} throw at bind time today).");
            summary.AppendLine($"Of the changed calls of static routines, run with today's binder given all overloads and given only the proposed one: same result {sameResult}, different result {otherResult}; instance methods not run: {notRun}.");
            summary.AppendLine();
            summary.AppendLine("| Routine | Changed | Same result | Different result | Not run |");
            summary.AppendLine("|---|---:|---:|---:|---:|");
            foreach (var kv in perRoutine) summary.AppendLine($"| {kv.Key} | {kv.Value[0]} | {kv.Value[1]} | {kv.Value[2]} | {kv.Value[3]} |");
            summary.AppendLine();

            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "overload-proposal.md"), summary.ToString() + sb.ToString());
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "overload-proposal.tsv"), tsv.ToString());
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "overload-proposal.php"), php.ToString());
        }
    }
}
