#nullable enable

using System;

// Shared by the compiler and the runtime; the file is linked into Peachpie.Runtime.

namespace Pchp.CodeAnalysis.Semantics
{
    /// <summary>
    /// The PHP language level used when none is specified.
    /// </summary>
    internal static class PhpLanguageLevel
    {
        /// <summary>The default language level: of a module compiled without one, and of a Context before a compiled module is loaded.</summary>
        public static Version Default { get; } = new Version(8, 4);
    }
}
