using System;
using System.Collections.Generic;
using System.Text;

namespace ScriptsTest
{
    /// <summary>
    /// Line based unified diff for test failure messages.
    /// </summary>
    static class TextDiff
    {
        /// <summary>Lines of context around a change.</summary>
        const int Context = 3;

        /// <summary>Maximum number of diff lines put in the message.</summary>
        const int MaxLines = 200;

        /// <summary>Above this many cells (lines × lines) of the changed middle part, the middle is shown as removed and added as a whole.</summary>
        const long MaxCells = 4_000_000;

        enum Op { Same, Del, Ins }

        /// <summary>
        /// Gets a unified diff of <paramref name="expected"/> against <paramref name="actual"/>,
        /// capped at <see cref="MaxLines"/> lines, followed by the total count of differing lines.
        /// </summary>
        public static string Unified(string expected, string actual, string expectedName, string actualName)
        {
            var a = SplitLines(expected);
            var b = SplitLines(actual);
            var script = Diff(a, b);

            int removed = 0, added = 0;
            foreach (var (op, _) in script)
            {
                if (op == Op.Del) removed++;
                else if (op == Op.Ins) added++;
            }

            var lines = new List<string>
            {
                "--- " + expectedName,
                "+++ " + actualName,
            };

            // hunks: changes closer than 2*Context equal lines share a hunk
            var changes = new List<int>();
            for (int k = 0; k < script.Count; k++)
            {
                if (script[k].op != Op.Same) changes.Add(k);
            }

            for (int c = 0; c < changes.Count;)
            {
                int last = c;
                while (last + 1 < changes.Count && changes[last + 1] - changes[last] <= Context * 2 + 1) last++;

                int start = Math.Max(0, changes[c] - Context);
                int end = Math.Min(script.Count, changes[last] + Context + 1);

                // line numbers
                int aLine = 1, bLine = 1;
                for (int k = 0; k < start; k++)
                {
                    if (script[k].op != Op.Ins) aLine++;
                    if (script[k].op != Op.Del) bLine++;
                }
                int aCount = 0, bCount = 0;
                for (int k = start; k < end; k++)
                {
                    if (script[k].op != Op.Ins) aCount++;
                    if (script[k].op != Op.Del) bCount++;
                }

                lines.Add($"@@ -{(aCount == 0 ? aLine - 1 : aLine)},{aCount} +{(bCount == 0 ? bLine - 1 : bLine)},{bCount} @@");
                for (int k = start; k < end; k++)
                {
                    var (op, text) = script[k];
                    lines.Add((op == Op.Same ? " " : op == Op.Del ? "-" : "+") + text);
                }

                c = last + 1;
            }

            var sb = new StringBuilder();
            for (int k = 0; k < lines.Count && k < MaxLines; k++)
            {
                sb.Append(lines[k]).Append('\n');
            }
            if (lines.Count > MaxLines)
            {
                sb.Append($"... diff cut after {MaxLines} of {lines.Count} lines\n");
            }
            sb.Append($"{removed} line(s) expected and missing, {added} line(s) not expected ({removed + added} differing lines; {a.Length} expected, {b.Length} actual)");

            return sb.ToString();
        }

        static string[] SplitLines(string text)
        {
            if (text.Length == 0) return Array.Empty<string>();
            var lines = text.Split('\n');
            if (text.EndsWith("\n", StringComparison.Ordinal))
            {
                Array.Resize(ref lines, lines.Length - 1); // no empty line after the last '\n'
            }
            else
            {
                lines[lines.Length - 1] += "\\ (no newline at end)";
            }
            return lines;
        }

        static List<(Op op, string text)> Diff(string[] a, string[] b)
        {
            // common prefix and suffix
            int pre = 0;
            while (pre < a.Length && pre < b.Length && a[pre] == b[pre]) pre++;
            int suf = 0;
            while (suf < a.Length - pre && suf < b.Length - pre && a[a.Length - 1 - suf] == b[b.Length - 1 - suf]) suf++;

            var script = new List<(Op, string)>(a.Length + b.Length);
            for (int k = 0; k < pre; k++) script.Add((Op.Same, a[k]));

            int n = a.Length - pre - suf, m = b.Length - pre - suf;
            if ((long)(n + 1) * (m + 1) <= MaxCells)
            {
                // longest common subsequence of the middle part
                var lcs = new int[n + 1, m + 1];
                for (int x = n - 1; x >= 0; x--)
                    for (int y = m - 1; y >= 0; y--)
                        lcs[x, y] = a[pre + x] == b[pre + y] ? lcs[x + 1, y + 1] + 1 : Math.Max(lcs[x + 1, y], lcs[x, y + 1]);

                int i = 0, j = 0;
                while (i < n || j < m)
                {
                    if (i < n && j < m && a[pre + i] == b[pre + j]) { script.Add((Op.Same, a[pre + i])); i++; j++; }
                    else if (i < n && (j == m || lcs[i + 1, j] >= lcs[i, j + 1])) { script.Add((Op.Del, a[pre + i])); i++; }
                    else { script.Add((Op.Ins, b[pre + j])); j++; }
                }
            }
            else
            {
                for (int k = 0; k < n; k++) script.Add((Op.Del, a[pre + k]));
                for (int k = 0; k < m; k++) script.Add((Op.Ins, b[pre + k]));
            }

            for (int k = a.Length - suf; k < a.Length; k++) script.Add((Op.Same, a[k]));
            return script;
        }
    }
}
