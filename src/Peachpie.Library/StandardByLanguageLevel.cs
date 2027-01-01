using Pchp.Core;
using static Pchp.Core.PhpExtensionAttribute;

namespace Pchp.Library
{
    /// <summary>
    /// The PHP 7 forms of the <c>standard</c> functions whose PHP 8 signature is narrower: PHP 7 returns <c>FALSE</c> or <c>NULL</c> for an invalid argument value, where PHP 8 throws <c>ValueError</c>.
    /// The runtime declares every public function of an imported container, so each level has a container of its own (<see cref="StandardPhp8"/>).
    /// A form only calls the body, which makes the check.
    /// </summary>
    [PhpExtension(KnownExtensionNames.Standard)]
    public static class StandardPhp7
    {
        /// <inheritdoc cref="StandardPhp8.log"/>
        /// <returns>The logarithm of <paramref name="num"/> to <paramref name="base"/>, or <c>FALSE</c> after PHP 7's warning if <paramref name="base"/> is not greater than 0.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static double? log(Context ctx, double num, double @base) => PhpMath.Log(ctx, num, @base);

        /// <inheritdoc cref="StandardPhp8.mt_rand"/>
        /// <returns>A random integer between <paramref name="min"/> and <paramref name="max"/>, inclusive, or <c>FALSE</c> after PHP 7's warning if <paramref name="max"/> is smaller than <paramref name="min"/>.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int? mt_rand(Context ctx, int min, int max) => PhpMath.MtRand(ctx, min, max);

        /// <inheritdoc cref="StandardPhp8.base_convert"/>
        /// <returns><paramref name="num"/> converted to base <paramref name="to_base"/>, or <c>FALSE</c> after PHP 7's warning if <paramref name="from_base"/> or <paramref name="to_base"/> is not between 2 and 36.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string base_convert(Context ctx, string num, int from_base, int to_base) => PhpMath.BaseConvert(ctx, num, from_base, to_base);

        /// <inheritdoc cref="StandardPhp8.sleep"/>
        /// <returns><c>0</c>, or <c>FALSE</c> after PHP 7's warning if <paramref name="seconds"/> is negative.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int? sleep(Context ctx, long seconds) => Standard.Miscellaneous.Sleep(ctx, seconds);

        /// <inheritdoc cref="StandardPhp8.usleep"/>
        /// <returns><c>NULL</c>, or <c>FALSE</c> after PHP 7's warning if <paramref name="microseconds"/> is negative.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static PhpValue usleep(Context ctx, long microseconds) => Standard.Miscellaneous.USleep(ctx, microseconds) ? PhpValue.Null : PhpValue.False;

        /// <inheritdoc cref="StandardPhp8.version_compare"/>
        /// <returns>The result of the comparison, or <c>NULL</c> if <paramref name="operator"/> is not a comparison operator.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static bool? version_compare(Context ctx, string version1, string version2, string @operator) => Standard.Miscellaneous.VersionCompare(ctx, version1, version2, @operator);

        /// <inheritdoc cref="StandardPhp8.extract(Context, PhpArray, PhpArray, ExtractType)"/>
        /// <returns>The number of variables actually affected by the extraction, or <c>NULL</c> after PHP 7's warning if <paramref name="flags"/> is invalid or requires the prefix.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static int? extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags = ExtractType.Overwrite) => Variables.Extract(ctx, locals, array, flags, prefix: null);

        /// <inheritdoc cref="StandardPhp8.extract(Context, PhpArray, PhpArray, ExtractType, string)"/>
        /// <returns>The number of variables actually affected by the extraction, or <c>NULL</c> after PHP 7's warning if <paramref name="flags"/> is invalid.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static int? extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags, string prefix) => Variables.Extract(ctx, locals, array, flags, prefix ?? string.Empty);

        /// <inheritdoc cref="StandardPhp8.str_repeat"/>
        /// <returns>The string where <paramref name="string"/> is repeated <paramref name="times"/> times, or <c>NULL</c> after PHP 7's warning if <paramref name="times"/> is negative.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static PhpString? str_repeat(Context ctx, PhpString @string, int times) => Strings.StrRepeat(ctx, @string, times);

        /// <inheritdoc cref="StandardPhp8.explode"/>
        /// <returns>The array of strings, or <c>FALSE</c> after PHP 7's warning if <paramref name="separator"/> is empty.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray explode(Context ctx, string separator, string @string, int limit = int.MaxValue) => Strings.Explode(ctx, separator, @string, limit);

        /// <inheritdoc cref="StandardPhp8.substr_count"/>
        /// <returns>The number of <paramref name="needle"/> occurences in <paramref name="haystack"/>, or <c>FALSE</c> after PHP 7's warning if <paramref name="needle"/> is empty or <paramref name="offset"/> or <paramref name="length"/> is not contained in <paramref name="haystack"/>.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int substr_count(Context ctx, string haystack, string needle, int offset = 0, int length = int.MaxValue) => Strings.SubstrCount(ctx, haystack, needle, offset, length);

        /// <inheritdoc cref="StandardPhp8.str_split"/>
        /// <returns>An array with keys being chunk indexes and values being chunks of <paramref name="length"/> length,
        /// or <c>FALSE</c> after PHP 7's warning if <paramref name="length"/> is less than 1.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray str_split(Context ctx, PhpString @string, int length = 1) => Strings.StrSplit(ctx, @string, length);

        /// <inheritdoc cref="StandardPhp8.chunk_split"/>
        /// <returns>The chunked string, or <c>FALSE</c> after PHP 7's warning if <paramref name="length"/> is not greater than 0.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string chunk_split(Context ctx, string @string, int length = 76, string separator = "\r\n") => Strings.ChunkSplit(ctx, @string, length, separator);

        /// <inheritdoc cref="StandardPhp8.wordwrap"/>
        /// <returns>The word-wrapped string, or <c>FALSE</c> after PHP 7's warning if <paramref name="break"/> is empty, or if <paramref name="cut_long_words"/> is set and <paramref name="width"/> is 0.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string wordwrap(Context ctx, string @string, int width = 75, string @break = "\n", bool cut_long_words = false) => Strings.WordWrap(ctx, @string, width, @break, cut_long_words);

        /// <inheritdoc cref="StandardPhp8.array_fill"/>
        /// <returns>The array, or <c>FALSE</c> after PHP 7's warning if <paramref name="count"/> is negative.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray array_fill(Context ctx, int start_index, int count, PhpValue value) => Standard.Arrays.ArrayFill(ctx, start_index, count, value);

        /// <inheritdoc cref="StandardPhp8.array_pad"/>
        /// <returns>Padded array, or <c>FALSE</c> after PHP 7's warning if <paramref name="length"/> exceeds the maximum array size.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray array_pad(Context ctx, PhpArray array, long length, PhpValue value) => Standard.Arrays.ArrayPad(ctx, array, length, value);

        /// <inheritdoc cref="StandardPhp8.range"/>
        /// <returns>The array, or <c>FALSE</c> after PHP 7's warning if <paramref name="step"/> is 0 or exceeds the range.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray range(Context ctx, PhpValue start, PhpValue end, PhpValue step) => Standard.Arrays.Range(ctx, start, end, step);

        /// <inheritdoc cref="StandardPhp8.array_combine"/>
        /// <returns>An array with keys from <paramref name="keys"/> values and values from <paramref name="values"/> values,
        /// or <c>FALSE</c> after PHP 7's warning if their lengths differ.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray array_combine(Context ctx, PhpArray keys, PhpArray values) => Standard.Arrays.ArrayCombine(ctx, keys, values);
    }

    /// <summary>
    /// The PHP 8 forms of the functions in <see cref="StandardPhp7"/>, with the return type of PHP 8; the body has thrown <c>ValueError</c> where PHP 7 fails.
    /// </summary>
    [PhpExtension(KnownExtensionNames.Standard)]
    public static class StandardPhp8
    {
        /// <summary>
        /// Returns log(<paramref name="base"/>) <paramref name="num"/>.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="num">The value to calculate the logarithm for.</param>
        /// <param name="base">The logarithmic base.</param>
        /// <returns>The logarithm of <paramref name="num"/> to <paramref name="base"/>.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static double log(Context ctx, double num, double @base) => PhpMath.Log(ctx, num, @base).Value;

        /// <summary>
        /// Generates a random integer via the Mersenne Twister random number generator.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="min">The lowest value to return.</param>
        /// <param name="max">The highest value to return.</param>
        /// <returns>A random integer between <paramref name="min"/> and <paramref name="max"/>, inclusive.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static int mt_rand(Context ctx, int min, int max) => PhpMath.MtRand(ctx, min, max).Value;

        /// <summary>
        /// Convert a number between arbitrary bases.
        /// Returns a string containing number represented in base <paramref name="to_base"/>. The base in which number is given is specified in <paramref name="from_base"/>. Both <paramref name="from_base"/> and <paramref name="to_base"/> have to be between 2 and 36, inclusive. Digits in numbers with a base higher than 10 will be represented with the letters a-z, with a meaning 10, b meaning 11 and z meaning 35.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="num">The number to convert</param>
        /// <param name="from_base">The base <paramref name="num"/> is in.</param>
        /// <param name="to_base">The base to convert <paramref name="num"/> to</param>
        /// <returns><paramref name="num"/> converted to base <paramref name="to_base"/>.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static string base_convert(Context ctx, string num, int from_base, int to_base) => PhpMath.BaseConvert(ctx, num, from_base, to_base);

        /// <summary>
        /// Delay execution.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="seconds">The number of seconds to sleep; not negative.</param>
        /// <returns><c>0</c>.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static int sleep(Context ctx, long seconds) => Standard.Miscellaneous.Sleep(ctx, seconds).Value;

        /// <summary>
        /// Delay execution in microseconds.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="microseconds">The number of microseconds to sleep; not negative.</param>
        [PhpLanguageVersion("8.0", null)]
        public static void usleep(Context ctx, long microseconds) => Standard.Miscellaneous.USleep(ctx, microseconds);

        /// <summary>
        /// Compares two "PHP-standardized" version number strings.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="version1">The first version number.</param>
        /// <param name="version2">The second version number.</param>
        /// <param name="operator">The comparison operator, or <c>null</c> for the comparison as an <c>int</c>.</param>
        /// <returns>The <c>int</c> comparison if <paramref name="operator"/> is <c>null</c> (PHP 8's <c>?string $operator</c>), else the <c>bool</c> result of the operator.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpValue version_compare(Context ctx, string version1, string version2, string @operator) => @operator == null ? Standard.Miscellaneous.version_compare(version1, version2) : Standard.Miscellaneous.VersionCompare(ctx, version1, version2, @operator).Value;

        /// <summary>
        /// Import variables into the current variables table from an array.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="locals">The table of defined variables.</param>
        /// <param name="array">The <see cref="PhpArray"/> containing names of variables and values to be assigned to them.</param>
        /// <param name="flags">The type of the extraction.</param>
        /// <returns>The number of variables actually affected by the extraction.</returns>
        /// <exception cref="System.InvalidCastException">Some key of <paramref name="locals"/> is not type of <see cref="string"/>.</exception>
        [PhpLanguageVersion("8.0", null)]
        public static int extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags = ExtractType.Overwrite) => Variables.Extract(ctx, locals, array, flags, prefix: null).Value;

        /// <summary>
        /// Import variables into the current variables table from an array, prefixing their names as <paramref name="flags"/> says.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="locals">The table of defined variables.</param>
        /// <param name="array">The <see cref="PhpArray"/> containing names of variables and values to be assigned to them.</param>
        /// <param name="flags">The type of the extraction.</param>
        /// <param name="prefix">The prefix of variable names; <c>null</c> is the empty prefix.</param>
        /// <returns>The number of variables actually affected by the extraction.</returns>
        /// <exception cref="System.InvalidCastException">Some key of <paramref name="locals"/> is not type of <see cref="string"/>.</exception>
        [PhpLanguageVersion("8.0", null)]
        public static int extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags, string prefix) => Variables.Extract(ctx, locals, array, flags, prefix ?? string.Empty).Value;

        /// <summary>
        /// Repeats a string.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="string">The input string, can be both binary and unicode.</param>
        /// <param name="times">The number of times <paramref name="string"/> should be repeated.</param>
        /// <returns>The string where <paramref name="string"/> is repeated <paramref name="times"/> times.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpString str_repeat(Context ctx, PhpString @string, int times) => Strings.StrRepeat(ctx, @string, times).Value;

        /// <summary>
        /// Splits a string by string separators with limited resulting array size.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="separator">The substrings separator. Must not be empty.</param>
        /// <param name="string">The string to be split.</param>
        /// <param name="limit">
        /// The maximum number of elements in the resultant array. Zero value is treated in the same way as 1.
        /// If negative, then the number of separators found in the string + 1 is added to the limit.
        /// </param>
        /// <returns>The array of strings.</returns>
        /// <remarks>
        /// If <paramref name="string"/> is empty an array consisting of exactly one empty string is returned.
        /// If <paramref name="limit"/> is zero
        /// </remarks>
        /// <exception cref="PhpException">Thrown if the <paramref name="separator"/> is null or empty or if <paramref name="limit"/>is not positive nor -1.</exception>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray explode(Context ctx, string separator, string @string, int limit = int.MaxValue) => Strings.Explode(ctx, separator, @string, limit);

        /// <summary>
        /// Count the number of substring occurrences.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="haystack">The string.</param>
        /// <param name="needle">The substring.</param>
        /// <param name="offset">The relativized offset of the first item of the slice. Zero if missing in overloads</param>
        /// <param name="length">The relativized length of the slice. Infinity if missing in overloads.</param>
        /// <returns>The number of <paramref name="needle"/> occurences in <paramref name="haystack"/>.</returns>
        /// <example>"aba" has one occurence in "ababa".</example>
        /// <remarks>
        /// See <see cref="PhpMath.AbsolutizeRange"/> for details about <paramref name="offset"/> and <paramref name="length"/>.
        /// </remarks>
        [PhpLanguageVersion("8.0", null)]
        public static int substr_count(Context ctx, string haystack, string needle, int offset = 0, int length = int.MaxValue) => Strings.SubstrCount(ctx, haystack, needle, offset, length);

        /// <summary>
        /// Converts a string to an array.
        /// </summary>
        /// <param name="ctx">Current context. Cannot be <c>null</c>.</param>
        /// <param name="string">The string to split.</param>
        /// <param name="length">Length of chunks <paramref name="string"/> should be split into.</param>
        /// <returns>An array with keys being chunk indexes and values being chunks of <paramref name="length"/>
        /// length.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray str_split(Context ctx, PhpString @string, int length = 1) => Strings.StrSplit(ctx, @string, length);

        /// <summary>
        /// Splits a string into chunks of a specified length separated by a specified string.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="string">The string to split.</param>
        /// <param name="length">The chunk length.</param>
        /// <param name="separator">The chunk separator.</param>
        /// <returns>The chunked string; <paramref name="separator"/> is also appended after the last chunk.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static string chunk_split(Context ctx, string @string, int length = 76, string separator = "\r\n") => Strings.ChunkSplit(ctx, @string, length, separator);

        /// <summary>
        /// Wraps a string to a specified number of characters using a specified string as the break string.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="string">The string to word-wrap.</param>
        /// <param name="width">The desired line length.</param>
        /// <param name="break">The break string.</param>
        /// <param name="cut_long_words">If true, words longer than <paramref name="width"/> will be cut so that no line is longer
        /// than <paramref name="width"/>.</param>
        /// <returns>The word-wrapped string.</returns>
        /// <remarks>The only "break-point" character is space (' ').</remarks>
        [PhpLanguageVersion("8.0", null)]
        public static string wordwrap(Context ctx, string @string, int width = 75, string @break = "\n", bool cut_long_words = false) => Strings.WordWrap(ctx, @string, width, @break, cut_long_words);

        /// <summary>
        /// Creates a new array filled with a specified value.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="start_index">The value of the key of the first item in the array.</param>
        /// <param name="count">The number of items in the array.</param>
        /// <param name="value">The value copied to all items in the array.</param>
        /// <returns>The array.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_fill(Context ctx, int start_index, int count, PhpValue value) => Standard.Arrays.ArrayFill(ctx, start_index, count, value);

        /// <summary>
        /// Pads array to the specified length with a value.
        /// If the length is negative adds |length| elements at beginning otherwise adds elements at the end.
        /// Values with integer keys that are contained in the source array are inserted to the resulting one with new 
        /// integer keys counted from zero (or from |length| if length negative).
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="array">The source array.</param>
        /// <param name="length">The length of the resulting array.</param>
        /// <param name="value">The value to add in array.</param>
        /// <returns>Padded array.</returns>
        /// <exception cref="PhpException">The <paramref name="array"/> argument is a <B>null</B> reference.</exception>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_pad(Context ctx, PhpArray array, long length, PhpValue value) => Standard.Arrays.ArrayPad(ctx, array, length, value);

        /// <summary>
        /// Creates an array containing range of elements with arbitrary step.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="start">Lower bound of the interval.</param>
        /// <param name="end">Upper bound of the interval.</param>
        /// <param name="step">The step.</param>
        /// <returns>The array.</returns>
        /// <remarks>
        /// Implements PHP awful range function. The result depends on types and 
        /// content of parameters under the following rules:
        /// <list type="number">
        /// <item>
        ///   <description>
        ///   If at least one parameter (low, high or step) is of type double or is a string wholly representing 
        ///       double value (i.e. whole string is converted to a number and no chars remains, 
        ///       e.g. "1.5" is wholly representing but the value "1.5x" is not)
        ///    than
        ///       range of double values is generated with a step treated as a double value
        ///       (e.g. <c>range("1x","2.5x","0.5") = array(1.0, 1.5, 2.0, 2.5)</c> etc.)
        ///    otherwise 
        ///   </description>
        /// </item>
        /// <item>
        ///   <description>
        ///    if at least one bound (i.e. low or high parameter) is of type int or is a string wholly representing
        ///       integer value 
        ///    than 
        ///       range of integer values is generated with a step treated as integer value
        ///       (e.g. <c>range("1x","2","1.5") = array(1, 2, 3, 4)</c> etc.)
        ///    otherwise
        ///   </description>
        /// </item>
        /// <item>
        ///   <description>
        ///    low and high are both non-empty strings (otherwise one of the two previous conditions would be true),
        ///    so the first characters of these strings are taken and a sequence of characters is generated.
        ///   </description>     
        /// </item>
        /// </list>
        /// Moreover, if <paramref name="start"/> is greater than <paramref name="end"/> then descending sequence is generated 
        /// and ascending one otherwise. If <paramref name="step"/> is less than zero than an absolute value is used.
        /// </remarks>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray range(Context ctx, PhpValue start, PhpValue end, PhpValue step) => Standard.Arrays.Range(ctx, start, end, step);

        /// <summary>
        /// Creates an array using one array for its keys and the second for its values.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="keys">The keys of resulting array.</param>
        /// <param name="values">The values of resulting array.</param>
        /// <returns>An array with keys from <paramref name="keys"/> values and values 
        /// from <paramref name="values"/> values.</returns>
        /// <remarks>
        /// <paramref name="keys"/> and <paramref name="values"/> should have the same length (zero is 
        /// adminssible - an empty array is returned).
        /// Keys are converted using <see cref="PHP.Core.Convert.ObjectToArrayKey"/> before hashed to resulting array.
        /// If more keys has the same value after conversion the last one is used.
        /// If a key is not a legal array key it is skipped.
        /// </remarks>
        /// <exception cref="PhpException"><paramref name="keys"/> or <paramref name="values"/> is a <B>null</B> reference.</exception>
        /// <remarks>Doesn't dereference PHP references.</remarks>
        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_combine(Context ctx, PhpArray keys, PhpArray values) => Standard.Arrays.ArrayCombine(ctx, keys, values);
    }
}
