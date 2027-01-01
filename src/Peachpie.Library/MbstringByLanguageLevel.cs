using Pchp.Core;

namespace Pchp.Library
{
    /// <summary>
    /// The PHP 7 forms of the <c>mbstring</c> functions whose PHP 8 signature is narrower: PHP 7 returns <c>FALSE</c> for an invalid argument value, where PHP 8 throws <c>ValueError</c>.
    /// The runtime declares every public function of an imported container, so each level has a container of its own (<see cref="MbstringPhp8"/>).
    /// A form only calls the body, which makes the check.
    /// </summary>
    [PhpExtension(MultiByteString.ExtensionName)]
    public static class MbstringPhp7
    {
        /// <inheritdoc cref="MbstringPhp8.mb_substr_count"/>
        /// <returns>The number of <paramref name="needle"/> occurences in <paramref name="haystack"/>, or <c>FALSE</c> after PHP 7's warning if <paramref name="needle"/> is empty.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int mb_substr_count(Context ctx, string haystack, string needle, string encoding = null) => MultiByteString.MbSubstrCount(ctx, haystack, needle, encoding);

        /// <inheritdoc cref="MbstringPhp8.mb_str_split"/>
        /// <returns>An array of chunks of <paramref name="length"/> characters, or <c>FALSE</c> after PHP 7's warning if <paramref name="length"/> is less than 1.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray mb_str_split(Context ctx, PhpString @string, int length = 1, string encoding = null) => MultiByteString.MbStrSplit(ctx, @string, length, encoding);
    }

    /// <summary>
    /// The PHP 8 forms of the functions in <see cref="MbstringPhp7"/>, with the return type of PHP 8; the body has thrown <c>ValueError</c> where PHP 7 fails.
    /// </summary>
    [PhpExtension(MultiByteString.ExtensionName)]
    public static class MbstringPhp8
    {
        /// <summary>
        /// Alias to <see cref="StandardPhp8.substr_count(Context, string, string, int, int)"/>.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="haystack">The string.</param>
        /// <param name="needle">The substring.</param>
        /// <param name="encoding">The character encoding; ignored.</param>
        /// <returns>The number of <paramref name="needle"/> occurences in <paramref name="haystack"/>.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static int mb_substr_count(Context ctx, string haystack, string needle, string encoding = null) => MultiByteString.MbSubstrCount(ctx, haystack, needle, encoding);

        /// <summary>
        /// Performs string splitting to an array of defined size chunks.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="string">The string to split.</param>
        /// <param name="length">Length of chunks <paramref name="string"/> should be split into.</param>
        /// <param name="encoding">The character encoding; ignored.</param>
        /// <returns>An array of chunks of <paramref name="length"/> characters.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray mb_str_split(Context ctx, PhpString @string, int length = 1, string encoding = null) => MultiByteString.MbStrSplit(ctx, @string, length, encoding);
    }
}
