// Overload inventory for stage 4b (overload ranking) of the conversions redesign.
//
// Lists every routine visible to PHP code that has more than one CLR overload:
//  - global functions: public static methods of the public top-level static classes in assemblies marked [PhpExtension]
//    (the compiler's ExtensionContainers + IsFunction rule, and the runtime's ImportPhpFunctions rule), grouped by name, case-insensitive;
//  - methods of PHP classes: public top-level types marked [PhpType] in those assemblies and in Peachpie.Runtime,
//    taken from the runtime's own method table (PhpTypeInfo.RuntimeMethods), which is what the runtime binder uses.
//
// Leading implicit parameters (Context, [ImportValue], late static type, ...) are not PHP parameters and are left out,
// with a copy of the runtime's BinderHelpers.IsImplicitParameter (internal there).
//
// Usage: dotnet run -f net6.0 -- [output.md]

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Pchp.Core;
using Pchp.Core.Reflection;

static class Program
{
    sealed class OverloadSet
    {
        public string Kind;          // "function" | "method"
        public string PhpName;       // "strlen" | "Class::method"
        public List<string> SharedBy = new List<string>(); // other PHP classes with the same set (inherited)
        public MethodInfo[] Methods;
    }

    static readonly Type[] s_anchors =
    {
        typeof(Context),                                   // Peachpie.Runtime
        typeof(Pchp.Library.Strings),                      // Peachpie.Library
        typeof(Peachpie.Library.Graphics.PhpGd2),          // Peachpie.Library.Graphics
        typeof(Peachpie.Library.MsSql.MsSql),              // Peachpie.Library.MsSql
        typeof(Peachpie.Library.MySql.MySql),              // Peachpie.Library.MySql
        typeof(Peachpie.Library.Network.CURLFunctions),    // Peachpie.Library.Network
        typeof(Peachpie.Library.Scripting.Standard),       // Peachpie.Library.Scripting
        typeof(Peachpie.Library.XmlDom.DOMDocument),       // Peachpie.Library.XmlDom
        typeof(Peachpie.Library.PDO.PDO),                  // Peachpie.Library.PDO
        typeof(Peachpie.Library.PDO.Firebird.PDOFirebirdDriver),
        typeof(Peachpie.Library.PDO.MySQL.PDOMySQLDriver),
        typeof(Peachpie.Library.PDO.PgSQL.PDONpgsqlDriver),
        typeof(Peachpie.Library.PDO.Sqlite.PDOSqliteDriver),
        typeof(Peachpie.Library.PDO.SqlSrv.PDOSqlServerDriver),
    };

    static bool IsPhpHidden(MemberInfo m) => m.IsDefined(typeof(PhpHiddenAttribute), false);

    static ParameterInfo[] PhpParameters(MethodInfo m)
    {
        var ps = m.GetParameters();
        return ps.SkipWhile(IsImplicitParameter).ToArray();
    }

    // copy of Pchp.Core.Dynamic.BinderHelpers.IsImplicitParameter (internal)
    static bool IsImplicitParameter(ParameterInfo p) =>
        (p.Position == 0 && p.ParameterType == typeof(Context) && (p.Name == "ctx" || p.Name == "<ctx>" || p.Name == "context" || p.Name == ".ctx")) ||
        p.IsDefined(typeof(ImportValueAttribute), false) ||
        p.ParameterType.Name == "DummyFieldsOnlyCtor" ||
        (p.ParameterType == typeof(PhpTypeInfo) && p.Name == "<static>") ||
        (p.ParameterType == typeof(Closure) && p.Name == "<closure>");

    static string TypeName(Type t)
    {
        if (t.IsByRef) return "ref " + TypeName(t.GetElementType());
        if (t.IsArray) return TypeName(t.GetElementType()) + "[]";
        if (t.IsGenericType)
        {
            var name = t.Name.Substring(0, t.Name.IndexOf('`'));
            if (name == "Nullable") return TypeName(t.GetGenericArguments()[0]) + "?";
            return name + "<" + string.Join(",", t.GetGenericArguments().Select(TypeName)) + ">";
        }
        switch (Type.GetTypeCode(t))
        {
            case TypeCode.Boolean: return "bool";
            case TypeCode.Char: return "char";
            case TypeCode.Byte: return "byte";
            case TypeCode.Int16: return "short";
            case TypeCode.Int32: return t.IsEnum ? t.Name : "int";
            case TypeCode.Int64: return t.IsEnum ? t.Name : "long";
            case TypeCode.Double: return "double";
            case TypeCode.Single: return "float";
            case TypeCode.String: return "string";
        }
        if (t == typeof(object)) return "object";
        if (t == typeof(void)) return "void";
        return t.Name;
    }

    static string ParamKey(ParameterInfo p)
    {
        var t = TypeName(p.ParameterType);
        if (p.IsDefined(typeof(ParamArrayAttribute), false)) t = "params " + t;
        return t;
    }

    static string Signature(MethodInfo m)
    {
        var sb = new StringBuilder();
        sb.Append(m.IsStatic ? "static " : "");
        sb.Append(TypeName(m.ReturnType)).Append(' ');
        sb.Append(m.DeclaringType.Name).Append('.').Append(m.Name).Append('(');
        var all = m.GetParameters();
        var nimplicit = all.Length - PhpParameters(m).Length;
        for (int i = 0; i < all.Length; i++)
        {
            var p = all[i];
            if (i != 0) sb.Append(", ");
            if (i < nimplicit) { sb.Append('{').Append(TypeName(p.ParameterType)).Append('}'); continue; }
            sb.Append(ParamKey(p)).Append(' ').Append(p.Name);
            if (p.HasDefaultValue || p.IsOptional) sb.Append(" = ").Append(p.HasDefaultValue ? (p.DefaultValue is string s ? "\"" + s + "\"" : (p.DefaultValue ?? "null").ToString()) : "?");
        }
        sb.Append(')');
        if (m.DeclaredAccessibilityString() != "public") sb.Insert(0, m.DeclaredAccessibilityString() + " ");
        return sb.ToString();
    }

    static string DeclaredAccessibilityString(this MethodInfo m) =>
        m.IsPublic ? "public" : m.IsFamily ? "protected" : m.IsPrivate ? "private" : m.IsFamilyOrAssembly ? "protected internal" : "internal";

    /// <summary>PHP parameter positions (0-based, after implicit parameters) where the overloads differ in CLR type, by-ref-ness or presence.</summary>
    static (List<int> typeDiff, bool countDiff) Differences(MethodInfo[] methods)
    {
        var pss = methods.Select(PhpParameters).ToArray();
        var max = pss.Max(p => p.Length);
        var typeDiff = new List<int>();
        for (int i = 0; i < max; i++)
        {
            var keys = pss.Where(p => p.Length > i).Select(p => ParamKey(p[i])).Distinct().Count();
            if (keys > 1) typeDiff.Add(i);
        }
        var countDiff = pss.Select(p => p.Length).Distinct().Count() > 1;
        return (typeDiff, countDiff);
    }

    static int Main(string[] args)
    {
        var output = args.Length > 0 ? args[0] : "overloads.md";
        var assemblies = s_anchors.Select(t => t.Assembly).Distinct().ToList();

        // ---- global functions
        var functions = new Dictionary<string, List<MethodInfo>>(StringComparer.OrdinalIgnoreCase);
        foreach (var ass in assemblies)
        {
            if (!ass.IsDefined(typeof(PhpExtensionAttribute), false)) continue; // not an extension library (e.g. Peachpie.Runtime)

            foreach (var container in ass.GetExportedTypes())
            {
                if (container.DeclaringType != null || !(container.IsAbstract && container.IsSealed) || IsPhpHidden(container)) continue;

                foreach (var m in container.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (m.IsSpecialName || IsPhpHidden(m)) continue;
                    if (!functions.TryGetValue(m.Name, out var list)) functions[m.Name] = list = new List<MethodInfo>();
                    list.Add(m);
                }
            }
        }

        var sets = new List<OverloadSet>();
        int totalFunctions = functions.Count;
        foreach (var f in functions.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (f.Value.Count > 1)
                sets.Add(new OverloadSet { Kind = "function", PhpName = f.Key, Methods = f.Value.ToArray() });
        }

        // ---- methods of PHP classes
        int totalTypes = 0, totalMethods = 0;
        var byMethods = new Dictionary<string, OverloadSet>();
        foreach (var ass in assemblies)
        {
            var isext = ass.IsDefined(typeof(PhpExtensionAttribute), false) || ass == typeof(Context).Assembly;
            if (!isext) continue;

            foreach (var t in ass.GetExportedTypes().Where(t => t.DeclaringType == null && t.IsDefined(typeof(PhpTypeAttribute), false)).OrderBy(t => t.FullName))
            {
                PhpTypeInfo tinfo;
                try { tinfo = t.GetPhpTypeInfo(); }
                catch (Exception ex) { Console.Error.WriteLine($"skip {t.FullName}: {ex.GetType().Name}: {ex.Message}"); continue; }

                totalTypes++;
                foreach (var r in tinfo.RuntimeMethods)
                {
                    totalMethods++;
                    var ms = r.Methods;
                    if (ms == null || ms.Length < 2) continue;

                    var key = string.Join(";", ms.Select(m => m.Module.Name + ":" + m.MetadataToken).OrderBy(k => k));
                    var phpname = tinfo.Name + "::" + r.Name;
                    if (byMethods.TryGetValue(key, out var existing))
                    {
                        existing.SharedBy.Add(phpname);
                    }
                    else
                    {
                        byMethods[key] = new OverloadSet { Kind = "method", PhpName = phpname, Methods = ms };
                    }
                }
            }
        }
        // report each distinct set once, under the class that declares its overloads (the most derived declaring type)
        foreach (var s in byMethods.Values)
        {
            var declaring = s.Methods.Select(m => m.DeclaringType).OrderByDescending(d => Depth(d)).First();
            var all = new[] { s.PhpName }.Concat(s.SharedBy).ToList();
            var owner = all.FirstOrDefault(n => string.Equals(n.Substring(0, n.IndexOf("::")), declaring.GetPhpTypeInfo().Name, StringComparison.OrdinalIgnoreCase)) ?? all.OrderBy(n => n.Length).First();
            s.SharedBy = all.Where(n => n != owner).OrderBy(n => n).ToList();
            s.PhpName = owner;
            sets.Add(s);
        }

        // ---- report
        var sb = new StringBuilder();
        var fsets = sets.Where(s => s.Kind == "function").ToList();
        var msets = sets.Where(s => s.Kind == "method").OrderBy(s => s.PhpName, StringComparer.OrdinalIgnoreCase).ToList();
        var typed = sets.Where(s => Differences(s.Methods).typeDiff.Count != 0).ToList();
        var pairCounts = new Dictionary<string, int>();
        foreach (var s in typed)
        {
            var pss = s.Methods.Select(PhpParameters).ToArray();
            foreach (var i in Differences(s.Methods).typeDiff)
            {
                var pair = string.Join(" | ", pss.Select(p => p.Length > i ? ParamKey(p[i]) : "(none)").Distinct().OrderBy(x => x, StringComparer.Ordinal));
                pairCounts[pair] = pairCounts.TryGetValue(pair, out var c) ? c + 1 : 1;
            }
        }

        sb.AppendLine("# CLR overloads of PHP-visible routines");
        sb.AppendLine();
        sb.AppendLine("Generated by `tools/OverloadInventory`. Assemblies: " + string.Join(", ", assemblies.Select(a => a.GetName().Name)) + ".");
        sb.AppendLine();
        sb.AppendLine("## Counts");
        sb.AppendLine();
        sb.AppendLine($"- Global functions: {totalFunctions}; with more than one CLR overload: {fsets.Count} " +
            $"({fsets.Count(s => Differences(s.Methods).typeDiff.Count != 0)} differ in a parameter type, {fsets.Count(s => Differences(s.Methods).typeDiff.Count == 0)} only in the number of parameters).");
        sb.AppendLine($"- PHP classes: {totalTypes}; class methods: {totalMethods}; distinct overload sets: {msets.Count} " +
            $"({msets.Count(s => Differences(s.Methods).typeDiff.Count != 0)} differ in a parameter type, {msets.Count(s => Differences(s.Methods).typeDiff.Count == 0)} only in the number of parameters); " +
            $"with inherited copies: {msets.Sum(s => 1 + s.SharedBy.Count)} class::method names.");
        sb.AppendLine();
        sb.AppendLine("## CLR types at the differing positions");
        sb.AppendLine();
        sb.AppendLine("| Types at one position | Positions |");
        sb.AppendLine("|---|---:|");
        foreach (var kv in pairCounts.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal))
            sb.AppendLine($"| `{kv.Key}` | {kv.Value} |");
        sb.AppendLine();

        void Write(string title, List<OverloadSet> list)
        {
            sb.AppendLine("## " + title);
            sb.AppendLine();
            foreach (var s in list)
            {
                var (typeDiff, countDiff) = Differences(s.Methods);
                var diff = typeDiff.Count != 0
                    ? "type differs at PHP parameter " + string.Join(", ", typeDiff.Select(i => "#" + (i + 1))) + (countDiff ? "; count differs" : "")
                    : "count only";
                sb.AppendLine($"### {s.PhpName}");
                sb.AppendLine();
                sb.AppendLine($"{diff}{(s.SharedBy.Count != 0 ? "; also as " + string.Join(", ", s.SharedBy) : "")}");
                sb.AppendLine();
                foreach (var m in s.Methods.OrderBy(m => PhpParameters(m).Length).ThenBy(Signature, StringComparer.Ordinal))
                    sb.AppendLine("- `" + Signature(m) + "`");
                sb.AppendLine();
            }
        }

        Write("Functions", fsets);
        Write("Class methods", msets);

        File.WriteAllText(output, sb.ToString());

        Console.WriteLine($"functions: {totalFunctions}, overloaded: {fsets.Count} (type: {fsets.Count(s => Differences(s.Methods).typeDiff.Count != 0)})");
        Console.WriteLine($"classes: {totalTypes}, methods: {totalMethods}, overload sets: {msets.Count} (type: {msets.Count(s => Differences(s.Methods).typeDiff.Count != 0)}), names incl. inherited: {msets.Sum(s => 1 + s.SharedBy.Count)}");
        Console.WriteLine("written " + Path.GetFullPath(output));
        return 0;
    }

    static int Depth(Type t) { int d = 0; for (; t != null; t = t.BaseType) d++; return d; }
}
