using System;

namespace Pchp.CodeAnalysis
{
    /// <summary>
    /// What the PHP language level of a compilation (<see cref="PhpCompilationOptions.LanguageVersion"/>) decides at compile time,
    /// named by the kind of difference, never by a function.
    /// The only place in the compiler that compares language versions; the runtime's counterpart is <c>Pchp.Core.LanguageLevelExtensions</c>.
    /// </summary>
    internal static class LanguageLevelExtensions
    {
        static readonly Version s_php72 = new Version(7, 2);
        static readonly Version s_php80 = new Version(8, 0);

        /// <summary>
        /// Whether an invalid argument of a library routine raises PHP 7's <c>E_WARNING</c> (the routine then returns <c>null</c>)
        /// instead of PHP 8's <c>TypeError</c>.
        /// </summary>
        public static bool ArgumentErrorsWarn(this PhpCompilation compilation) => compilation.Options.LanguageVersion < s_php80;

        /// <summary>
        /// Whether the arithmetic and bitwise operators (<c>+ - * / % ** &lt;&lt; &gt;&gt; &amp; | ^ ~</c>, unary <c>-</c> and <c>+</c>, <c>++</c>, <c>--</c>)
        /// treat an array operand as PHP 7 does (<c>Operators.*Php7</c>: <c>Error</c>, the <c>(int)</c> conversion, or the array unchanged)
        /// instead of PHP 8's <c>TypeError</c> (RFC "Stricter type checks for arithmetic/bitwise operators", PHP 8.0).
        /// </summary>
        public static bool LooseArrayOperands(this PhpCompilation compilation) => compilation.Options.LanguageVersion < s_php80;

        /// <summary>Whether declaring <c>__autoload()</c> is deprecated (PHP 7.2).</summary>
        public static bool AutoloadDeprecated(this PhpCompilation compilation) => compilation.Options.LanguageVersion >= s_php72;
    }
}
