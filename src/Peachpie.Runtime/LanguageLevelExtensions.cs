#nullable enable

using System;
using System.Runtime.CompilerServices;
using Pchp.CodeAnalysis.Semantics;

namespace Pchp.Core
{
    /// <summary>
    /// What the PHP language level of a <see cref="Context"/> decides at run time, named by the kind of difference, never by a function.
    /// The only place in the runtime and the library that compares language versions.
    /// </summary>
    public static class LanguageLevelExtensions
    {
        static readonly Version s_php80 = new Version(8, 0);
        static readonly Version s_php81 = new Version(8, 1);

        /// <summary>
        /// The language level of <paramref name="ctx"/> (<see cref="Context.TargetPhpLanguage"/>), never <c>null</c>:
        /// the default level when none is set, or without a Context (a CLR method bound without one).
        /// To report or to pass on; decisions are the other members of this class.
        /// </summary>
        public static Version LanguageVersion(this Context? ctx) => ctx?.TargetPhpLanguage?.LanguageVersion ?? PhpLanguageLevel.Default;

        /// <summary>Whether an invalid argument of a library routine raises PHP 7's <c>E_WARNING</c> (the routine then returns <c>null</c>) instead of PHP 8's <c>TypeError</c> or <c>ValueError</c>.</summary>
        internal static bool ArgumentErrorsWarn(this Context? ctx) => ArgumentErrorsWarn(ctx.LanguageVersion());

        /// <summary>
        /// <see cref="ArgumentErrorsWarn(Context)"/> at the level <paramref name="language"/> of a module (the binder's calling module, or the range of a <c>[PhpLanguageVersion]</c> body);
        /// <c>null</c> is the default level.
        /// </summary>
        internal static bool ArgumentErrorsWarn(Version? language) => (language ?? PhpLanguageLevel.Default) < s_php80;

        /// <summary>
        /// Whether a declaration limited by <c>[PhpLanguageVersion]</c> (<paramref name="range"/>; <c>null</c>: not limited)
        /// exists in a module compiled at <paramref name="language"/> (<c>null</c>: the default level). Versions are compared as <c>major.minor</c>.
        /// </summary>
        internal static bool Includes(this PhpLanguageVersionAttribute? range, Version? language)
        {
            var level = language ?? PhpLanguageLevel.Default;
            var v = new Version(level.Major, Math.Max(level.Minor, 0));

            return range == null || ((range.Min == null || v >= range.Min) && (range.Max == null || v <= range.Max));
        }

        /// <summary>Whether an implicit conversion of a fractional float to int raises <c>E_DEPRECATED</c> (PHP 8.1).</summary>
        public static bool RaisesFloatToLongDeprecation(this Context? ctx) => ctx.LanguageVersion() >= s_php81;

        /// <summary>Whether a numeric string may end with whitespace, as in <c>is_numeric("1 ")</c> (PHP 8.0, saner numeric strings).</summary>
        public static bool NumericAllowsTrailingWhitespace(this Context? ctx) => ctx.LanguageVersion() >= s_php80;

        /// <summary>
        /// The loose comparison (<c>==</c>, <c>&lt;=&gt;</c>) of values inside library routines: <c>SORT_REGULAR</c> sorting, <c>in_array</c>, <c>array_search</c>, <c>max</c>, ...
        /// Today's rule at every level; PHP 8 compares a number with a non-numeric string differently (#1314).
        /// </summary>
        public static PhpComparer LooseComparer(this Context? ctx) => PhpComparer.Default;

        /// <summary>The loose comparison <c>&lt;=&gt;</c> of <see cref="LooseComparer"/>, for loops over values.</summary>
        /// <remarks>The values are passed by reference (<c>in</c>), so the .NET 6 JIT does not copy them into the inlined body on every iteration.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LooseCompare(this Context? ctx, in PhpValue x, in PhpValue y) => Comparison.Compare(x, y);

        /// <summary>The loose equality <c>==</c> of <see cref="LooseComparer"/>, for loops over values.</summary>
        /// <remarks>The values are passed by reference (<c>in</c>), as in <see cref="LooseCompare"/>.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool LooseEquals(this Context? ctx, in PhpValue x, in PhpValue y) => Comparison.Compare(x, y) == 0;
    }
}
