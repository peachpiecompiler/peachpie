using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Core.Dynamic;
using Pchp.Core.Reflection;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// Characterization of the runtime overload choice (<c>OverloadBinder</c>) as it is today, before stage 4b changes it.
    /// Not derived from PHP: PHP has no overloads. The expected table records PeachPie's current choice so that any change is visible.
    /// </summary>
    /// <remarks>
    /// For every PHP-visible routine of Peachpie.Runtime and Peachpie.Library whose public CLR overloads differ in a parameter type
    /// (see <see cref="OverloadSets"/>), the binder is asked to bind a call with one argument varied over
    /// the argument kinds, and the method it would call is recorded. The bound call is never executed: each candidate call is replaced
    /// by a marker before the expression is compiled, so only the cost expressions run.
    ///
    /// Two binder entry points are recorded:
    /// - <c>value</c>: arguments as a span of <c>PhpValue</c> (<c>ArgsSpanBinder</c>): <c>$f()</c>, <c>call_user_func</c>, callbacks.
    /// - <c>typed</c>: arguments as expressions of a CLR type (<c>ArgsBinder</c>): a direct call the compiler could not resolve,
    ///   emitted as a call site with the argument's compile-time CLR type (literal <c>null</c> is <c>object</c>).
    /// The cost does not read the call site's strict flag (<c>ArgumentsBinder.BindCostOf</c>), so strict call sites choose the same overload.
    /// </remarks>
    [TestClass]
    public partial class OverloadRankingTest
    {
        /// <summary>
        /// Argument kinds: name, value for the span path and the CLR type of its type code (alias unwrapped, <c>null</c> for PHP null),
        /// CLR type and value for the typed path.
        /// </summary>
        internal static readonly (string Name, Func<PhpValue> Value, Type ValueClr, Type ClrType, Func<object> Clr)[] s_kinds =
        {
            ("null", () => PhpValue.Null, null, typeof(object), () => null),
            ("bool", () => PhpValue.True, typeof(bool), typeof(bool), () => true),
            ("int", () => 5, typeof(long), typeof(long), () => 5L),
            ("float", () => 5.5, typeof(double), typeof(double), () => 5.5),
            ("numeric-string", () => "5", typeof(string), typeof(string), () => "5"),
            ("string", () => "abc", typeof(string), typeof(string), () => "abc"),
            ("mutable-string", () => PhpValue.Create(new PhpString(new PhpString.Blob("abc"))), typeof(PhpString), typeof(PhpString), () => new PhpString(new PhpString.Blob("abc"))),
            ("array", () => new PhpArray { 1, 2 }, typeof(PhpArray), typeof(PhpArray), () => new PhpArray { 1, 2 }),
            ("object", () => PhpValue.FromClass(new stdClass()), typeof(stdClass), typeof(stdClass), () => new stdClass()),
            ("reference", () => PhpValue.Create(PhpAlias.Create(5)), typeof(long), typeof(PhpAlias), () => PhpAlias.Create(5)),
        };

        /// <summary>One bound call: the overload set, argument count, varied position and kind, the CLR types of the arguments, and today's choice (index into Methods, or -1).</summary>
        internal sealed class Row
        {
            public string Name; public MethodInfo[] Methods; public int Argc, Pos; public string Kind;
            public Type[] ValueArgs, TypedArgs;   // CLR type per argument; null = PHP null (value path) / literal null (typed path)
            public int Value, Typed;              // today's choice
            public string ValueText, TypedText;
            /// <summary>Runs the call with the binder given only the overload at the index (or all of them for -1) and renders the result; <c>null</c> for instance methods, which are not run.</summary>
            public Func<int, string> RunValue, RunTyped;
            /// <summary>The same call as PHP code: the callee and the argument expressions (with <c>$m</c> a mutable string and <c>$r</c> a reference set up before).</summary>
            public string PhpCall;
        }

        internal static bool IsImplicit(ParameterInfo p) => BinderHelpers.IsImplicitParameter(p);

        internal static ParameterInfo[] PhpParams(MethodInfo m) => m.GetParameters().SkipWhile(IsImplicit).ToArray();

        internal static string TypeName(Type t)
        {
            if (t.IsByRef) return "ref " + TypeName(t.GetElementType());
            if (t.IsArray) return TypeName(t.GetElementType()) + "[]";
            if (t == typeof(long)) return "long";
            if (t == typeof(int)) return "int";
            if (t == typeof(double)) return "double";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(string)) return "string";
            if (t == typeof(object)) return "object";
            return t.Name;
        }

        static string ParamKey(ParameterInfo p) => (p.IsDefined(typeof(ParamArrayAttribute)) ? "params " : "") + TypeName(p.ParameterType);

        internal static string Sig(MethodInfo m) => m.Name + "(" + string.Join(", ", PhpParams(m).Select(p => ParamKey(p) + (p.HasDefaultValue ? "=" : ""))) + ")";

        /// <summary>
        /// Routines visible to PHP whose public CLR overloads differ in the type of a PHP parameter at the same position:
        /// library functions grouped by name (case-insensitive, not hidden), and methods of PHP classes declared in Peachpie assemblies.
        /// </summary>
        static IEnumerable<(string Name, MethodInfo[] Methods)> OverloadSets()
        {
            var assemblies = new[] { typeof(Context).Assembly, typeof(Pchp.Library.Strings).Assembly };

            static bool TypeDiffers(MethodInfo[] ms)
            {
                var pss = ms.Select(PhpParams).ToArray();
                var max = pss.Max(p => p.Length);
                for (int i = 0; i < max; i++)
                    if (pss.Where(p => p.Length > i).Select(p => ParamKey(p[i])).Distinct().Count() > 1) return true;
                return false;
            }

            // The ranking is within one language level: a form limited to earlier levels ([PhpLanguageVersion] with a Max)
            // has a twin with the same PHP parameters in the later level's container, and is ranked once, as that twin.
            static bool IsEarlierLevelTwin(MethodInfo m, IEnumerable<MethodInfo> group)
                => m.GetCustomAttribute<PhpLanguageVersionAttribute>()?.Max != null && group.Any(o => o != m && Sig(o) == Sig(m));

            // functions
            var lib = typeof(Pchp.Library.Strings).Assembly;
            var functions = lib.GetExportedTypes()
                .Where(t => t.DeclaringType == null && t.IsAbstract && t.IsSealed && !t.IsDefined(typeof(PhpHiddenAttribute), false))
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Where(m => !m.IsSpecialName && !m.IsDefined(typeof(PhpHiddenAttribute), false))
                .GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var g in functions.OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var ms = g.Where(m => !IsEarlierLevelTwin(m, g)).ToArray();
                if (ms.Length > 1 && TypeDiffers(ms)) yield return (g.Key, ms);
            }

            // class methods, public overloads declared in Peachpie assemblies; each set once
            var seen = new HashSet<string>();
            foreach (var t in assemblies.SelectMany(a => a.GetExportedTypes()).Where(t => t.DeclaringType == null && t.IsDefined(typeof(PhpTypeAttribute), false)).OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                var tinfo = t.GetPhpTypeInfo();
                foreach (var r in tinfo.RuntimeMethods.OrderBy(r => r.Name, StringComparer.Ordinal))
                {
                    var ms = r.Methods.Where(m => m.IsPublic && assemblies.Contains(m.DeclaringType.Assembly)).ToArray();
                    if (ms.Length < 2 || !TypeDiffers(ms)) continue;
                    var key = string.Join(";", ms.Select(m => m.MetadataToken).OrderBy(k => k));
                    if (seen.Add(key)) yield return (ms.Select(m => m.DeclaringType).OrderByDescending(d => d.GetPhpTypeInfo().Name.Length).First().GetPhpTypeInfo().Name + "::" + r.Name, ms);
                }
            }
        }

        /// <summary>Replaces each call of a candidate method with a marker assignment.</summary>
        sealed class MarkCalls : ExpressionVisitor
        {
            readonly MethodInfo[] _methods;
            readonly StrongBox<int> _chosen;
            public MarkCalls(MethodInfo[] methods, StrongBox<int> chosen) { _methods = methods; _chosen = chosen; }

            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                var i = Array.IndexOf(_methods, node.Method);
                if (i >= 0)
                {
                    return Expression.Block(
                        Expression.Assign(Expression.Field(Expression.Constant(_chosen), nameof(StrongBox<int>.Value)), Expression.Constant(i)),
                        Expression.Default(node.Type));
                }
                return base.VisitMethodCall(node);
            }
        }

        /// <summary>Filler for a position that is not varied: a value of the parameter's type in the overload with the most parameters.</summary>
        static (PhpValue Value, Type ValueClr, Type ClrType, object Clr) Filler(MethodInfo[] ms, int pos)
        {
            var p = ms.Select(PhpParams).Where(ps => ps.Length > pos).OrderByDescending(ps => ps.Length).First()[pos];
            var t = p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType;
            if (p.IsDefined(typeof(ParamArrayAttribute))) t = t.GetElementType();
            if (t == typeof(long) || t == typeof(int)) return (5, typeof(long), typeof(long), 5L);
            if (t == typeof(double)) return (5.5, typeof(double), typeof(double), 5.5);
            if (t == typeof(bool)) return (PhpValue.True, typeof(bool), typeof(bool), true);
            if (t == typeof(string) || t == typeof(PhpString)) return ("x", typeof(string), typeof(string), "x");
            if (t == typeof(PhpArray)) return (new PhpArray(), typeof(PhpArray), typeof(PhpArray), new PhpArray());
            if (t == typeof(IPhpCallable)) return ("strlen", typeof(string), typeof(string), "strlen");
            return (PhpValue.Null, null, typeof(PhpValue), PhpValue.Null);
        }

        static string PhpLiteral(string kind) => kind switch
        {
            "null" => "null", "bool" => "true", "int" => "5", "float" => "5.5", "numeric-string" => "\"5\"", "string" => "\"abc\"",
            "mutable-string" => "$m", "array" => "[1, 2]", "object" => "new \\stdClass", "reference" => "$r",
            _ => throw new ArgumentException(kind),
        };

        static string PhpFiller(MethodInfo[] ms, int pos)
        {
            var (_, valueClr, _, clr) = Filler(ms, pos);
            if (valueClr == null) return "null";
            if (valueClr == typeof(long)) return "5";
            if (valueClr == typeof(double)) return "5.5";
            if (valueClr == typeof(bool)) return "true";
            if (valueClr == typeof(PhpArray)) return "[]";
            return "\"" + clr + "\"";
        }

        static (int, string) Choose(MethodInfo[] ms, Func<ParameterExpression, StrongBox<int>, (LambdaExpression, Func<Delegate, Context, object>)> bind)
        {
            var chosen = new StrongBox<int>(-1);
            var ctx = Expression.Parameter(typeof(Context), "ctx");
            try
            {
                var (lambda, invoke) = bind(ctx, chosen);
                var marked = (LambdaExpression)new MarkCalls(ms, chosen).Visit(lambda);
                using (var context = Context.CreateEmpty())
                {
                    invoke(marked.Compile(), context);
                }
                return (chosen.Value, chosen.Value >= 0 ? Sig(ms[chosen.Value]) : "(none)");
            }
            catch (Exception ex)
            {
                var e = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                return (-1, "throws " + e.GetType().Name);
            }
        }

        /// <summary>Binds with the given candidates, runs the call in an empty context and renders the result (or the exception type).</summary>
        static string Run(MethodInfo[] cands, Func<ParameterExpression, MethodInfo[], (LambdaExpression, Func<Delegate, Context, object>)> bind)
        {
            ThrowingAssertListener.Install();
            var ctx = Expression.Parameter(typeof(Context), "ctx");
            try
            {
                var (lambda, invoke) = bind(ctx, cands);
                using (var context = Context.CreateEmpty())
                {
                    var r = invoke(lambda.Compile(), context);
                    return Render(r is PhpValue v ? v : PhpValue.FromClr(r), 0);
                }
            }
            catch (Exception ex)
            {
                var e = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                return "throws " + e.GetType().Name;
            }
        }

        /// <summary>Turns a failed <c>Debug.Assert</c> of a Debug build of the libraries into an exception, so it ends the call instead of the test host.</summary>
        sealed class ThrowingAssertListener : System.Diagnostics.TraceListener
        {
            public sealed class AssertFailedException : Exception { public AssertFailedException(string m) : base(m) { } }
            static bool s_installed;
            public static void Install()
            {
                if (s_installed) return;
                s_installed = true;
                System.Diagnostics.Trace.Listeners.Clear();
                System.Diagnostics.Trace.Listeners.Add(new ThrowingAssertListener());
            }
            public override void Fail(string message, string detailMessage) => throw new AssertFailedException(message);
            public override void Write(string message) { }
            public override void WriteLine(string message) { }
        }

        static string Render(PhpValue v, int depth)
        {
            switch (v.TypeCode)
            {
                case PhpTypeCode.Null: return "null";
                case PhpTypeCode.Boolean: return v.Boolean ? "true" : "false";
                case PhpTypeCode.Long: return "int(" + v.Long + ")";
                case PhpTypeCode.Double: return "float(" + v.Double.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ")";
                case PhpTypeCode.String:
                case PhpTypeCode.MutableString: return "string(\"" + v.ToString().Replace("\0", "\\0") + "\")";
                case PhpTypeCode.PhpArray:
                    if (depth > 1) return "array#" + v.Array.Count;
                    var items = new List<string>();
                    var e = v.Array.GetFastEnumerator();
                    while (e.MoveNext() && items.Count < 8) items.Add(e.CurrentKey.ToString() + "=>" + Render(e.CurrentValue, depth + 1));
                    return "[" + string.Join(", ", items) + (v.Array.Count > 8 ? ", ..." : "") + "]";
                case PhpTypeCode.Alias: return Render(v.Alias.Value, depth);
                case PhpTypeCode.Object: return "object(" + v.Object.GetPhpTypeInfo().Name + ")";
                default: return v.TypeCode.ToString();
            }
        }

        internal static IEnumerable<Row> Rows()
        {
            foreach (var (name, ms) in OverloadSets())
            {
                var pss = ms.Select(PhpParams).ToArray();
                var max = pss.Max(p => p.Length);
                var differing = Enumerable.Range(0, max).Where(i => pss.Where(p => p.Length > i).Select(p => ParamKey(p[i])).Distinct().Count() > 1).ToArray();

                // argument counts accepted by some overload
                var counts = new SortedSet<int>();
                foreach (var m in ms)
                {
                    var ps = PhpParams(m);
                    var nmandatory = ps.Count(p => !p.HasDefaultValue && !p.IsOptional && !p.IsDefined(typeof(ParamArrayAttribute)));
                    var hasparams = ps.Length != 0 && ps[^1].IsDefined(typeof(ParamArrayAttribute));
                    counts.Add(Math.Max(nmandatory, 1));
                    counts.Add(hasparams ? Math.Max(nmandatory, ps.Length - 1) + 1 : Math.Max(ps.Length, 1));
                }

                var isStatic = ms.All(m => m.IsStatic);
                var tdecl = ms.Where(m => !m.IsStatic).Select(m => m.DeclaringType).OrderByDescending(d => d.IsAbstract ? 0 : 1).FirstOrDefault();

                foreach (var argc in counts)
                {
                    foreach (var pos in differing.Where(i => i < argc))
                    {
                        foreach (var kind in s_kinds)
                        {
                            // span of PhpValue path
                            var (value, valueText) = Choose(ms, (ctx, _) =>
                            {
                                var argv = Expression.Parameter(typeof(ReadOnlySpan<PhpValue>), "argv");
                                var target = isStatic ? null : Expression.Constant(null, tdecl);
                                var body = OverloadBinder.BindOverloadCall(typeof(PhpValue), target, ms, ctx, argv, false);
                                var args = Enumerable.Range(0, argc).Select(i => i == pos ? kind.Value() : Filler(ms, i).Value).ToArray();
                                return (Expression.Lambda<PhpCallable>(body, ctx, argv),
                                        (d, c) => ((PhpCallable)d)(c, args));
                            });

                            // typed path
                            var (typed, typedText) = Choose(ms, (ctx, _) =>
                            {
                                var ps = Enumerable.Range(0, argc).Select(i => Expression.Parameter(i == pos ? kind.ClrType : Filler(ms, i).ClrType, "a" + i)).ToArray();
                                var target = isStatic ? null : Expression.Constant(null, tdecl);
                                var body = OverloadBinder.BindOverloadCall(typeof(PhpValue), target, ms, ctx, ps.Cast<Expression>().ToArray(), false);
                                var values = Enumerable.Range(0, argc).Select(i => i == pos ? kind.Clr() : Filler(ms, i).Clr).ToArray();
                                return (Expression.Lambda(body, new[] { ctx }.Concat(ps)),
                                        (d, c) => d.DynamicInvoke(new object[] { c }.Concat(values).ToArray()));
                            });

                            yield return new Row
                            {
                                Name = name, Methods = ms, Argc = argc, Pos = pos, Kind = kind.Name,
                                PhpCall = !isStatic ? null : "\\" + name + "(" + string.Join(", ", Enumerable.Range(0, argc).Select(i => i == pos ? PhpLiteral(kind.Name) : PhpFiller(ms, i))) + ")",
                                ValueArgs = Enumerable.Range(0, argc).Select(i => i == pos ? kind.ValueClr : Filler(ms, i).ValueClr).ToArray(),
                                TypedArgs = Enumerable.Range(0, argc).Select(i => i == pos ? (kind.Name == "null" ? null : kind.ClrType) : Filler(ms, i).ClrType).ToArray(),
                                Value = value, ValueText = valueText, Typed = typed, TypedText = typedText,
                                RunValue = !isStatic ? null : idx => Run(idx < 0 ? ms : new[] { ms[idx] }, (ctx, cands) =>
                                {
                                    var argv = Expression.Parameter(typeof(ReadOnlySpan<PhpValue>), "argv");
                                    var body = OverloadBinder.BindOverloadCall(typeof(PhpValue), null, cands, ctx, argv, false);
                                    var args = Enumerable.Range(0, argc).Select(i => i == pos ? kind.Value() : Filler(ms, i).Value).ToArray();
                                    return (Expression.Lambda<PhpCallable>(body, ctx, argv), (d, c) => ((PhpCallable)d)(c, args));
                                }),
                                RunTyped = !isStatic ? null : idx => Run(idx < 0 ? ms : new[] { ms[idx] }, (ctx, cands) =>
                                {
                                    var ps = Enumerable.Range(0, argc).Select(i => Expression.Parameter(i == pos ? kind.ClrType : Filler(ms, i).ClrType, "a" + i)).ToArray();
                                    var body = OverloadBinder.BindOverloadCall(typeof(PhpValue), null, cands, ctx, ps.Cast<Expression>().ToArray(), false);
                                    var values = Enumerable.Range(0, argc).Select(i => i == pos ? kind.Clr() : Filler(ms, i).Clr).ToArray();
                                    return (Expression.Lambda(body, new[] { ctx }.Concat(ps)), (d, c) => d.DynamicInvoke(new object[] { c }.Concat(values).ToArray()));
                                }),
                            };
                        }
                    }
                }
            }
        }

        static string BuildTable()
        {
            var sb = new StringBuilder();
            string current = null;

            foreach (var r in Rows())
            {
                if (r.Name != current)
                {
                    current = r.Name;
                    sb.Append("## ").Append(r.Name).Append(": ").Append(string.Join(" | ", r.Methods.Select(Sig).OrderBy(s => s, StringComparer.Ordinal))).Append('\n');
                }

                var kindType = s_kinds.First(k => k.Name == r.Kind).ClrType;
                sb.Append(r.Argc).Append(" args, #").Append(r.Pos + 1).Append(' ').Append(r.Kind)
                  .Append(": value ").Append(r.ValueText)
                  .Append("; typed ").Append(TypeName(kindType)).Append(' ').Append(r.TypedText)
                  .Append('\n');
            }

            return sb.ToString();
        }

        [TestMethod]
        public void OverloadChoiceToday()
        {
            var actual = BuildTable().TrimEnd('\n');
            var expected = ExpectedChoice.Replace("\r\n", "\n").TrimEnd('\n');
            if (actual != expected)
            {
                var a = actual.Split('\n');
                var e = expected.Split('\n');
                var diff = a.Zip(e, (x, y) => (x, y)).Where(p => p.x != p.y).Take(20).Select(p => "- " + p.y + "\n+ " + p.x);
                Assert.Fail($"Overload choice differs from ExpectedChoice ({a.Length} vs {e.Length} lines); first differing lines:\n" + string.Join("\n", diff) + "\n\nActual:\n" + actual + "\n");
            }
        }
    }
}
