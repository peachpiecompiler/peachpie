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
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static double? log(Context ctx, double num, double @base) => PhpMath.Log(ctx, num, @base);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int? mt_rand(Context ctx, int min, int max) => PhpMath.MtRand(ctx, min, max);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string base_convert(Context ctx, string num, int from_base, int to_base) => PhpMath.BaseConvert(ctx, num, from_base, to_base);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int? sleep(Context ctx, long seconds) => Standard.Miscellaneous.Sleep(ctx, seconds);

        /// <returns><c>NULL</c>, or <c>FALSE</c> if <paramref name="microseconds"/> is negative.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static PhpValue usleep(Context ctx, long microseconds) => Standard.Miscellaneous.USleep(ctx, microseconds) ? PhpValue.Null : PhpValue.False;

        /// <returns>The result of the comparison, or <c>NULL</c> if <paramref name="operator"/> is not a comparison operator.</returns>
        [PhpLanguageVersion(null, "7.4")]
        public static bool? version_compare(Context ctx, string version1, string version2, string @operator) => Standard.Miscellaneous.VersionCompare(ctx, version1, version2, @operator);

        [PhpLanguageVersion(null, "7.4")]
        public static int? extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags = ExtractType.Overwrite) => Variables.Extract(ctx, locals, array, flags, prefix: null);

        /// <param name="prefix">The prefix of variable names; <c>null</c> is the empty prefix.</param>
        [PhpLanguageVersion(null, "7.4")]
        public static int? extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags, string prefix) => Variables.Extract(ctx, locals, array, flags, prefix ?? string.Empty);
        [PhpLanguageVersion(null, "7.4")]
        public static PhpString? str_repeat(Context ctx, PhpString @string, int times) => Strings.StrRepeat(ctx, @string, times);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray explode(Context ctx, string separator, string @string, int limit = int.MaxValue) => Strings.Explode(ctx, separator, @string, limit);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static int substr_count(Context ctx, string haystack, string needle, int offset = 0, int length = int.MaxValue) => Strings.SubstrCount(ctx, haystack, needle, offset, length);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray str_split(Context ctx, PhpString @string, int length = 1) => Strings.StrSplit(ctx, @string, length);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string chunk_split(Context ctx, string @string, int length = 76, string separator = "\r\n") => Strings.ChunkSplit(ctx, @string, length, separator);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static string wordwrap(Context ctx, string @string, int width = 75, string @break = "\n", bool cut_long_words = false) => Strings.WordWrap(ctx, @string, width, @break, cut_long_words);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray array_fill(Context ctx, int start_index, int count, PhpValue value) => Standard.Arrays.ArrayFill(ctx, start_index, count, value);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray array_pad(Context ctx, PhpArray array, long length, PhpValue value) => Standard.Arrays.ArrayPad(ctx, array, length, value);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpArray range(Context ctx, PhpValue start, PhpValue end, PhpValue step) => Standard.Arrays.Range(ctx, start, end, step);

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
        [PhpLanguageVersion("8.0", null)]
        public static double log(Context ctx, double num, double @base) => PhpMath.Log(ctx, num, @base).Value;

        [PhpLanguageVersion("8.0", null)]
        public static int mt_rand(Context ctx, int min, int max) => PhpMath.MtRand(ctx, min, max).Value;

        [PhpLanguageVersion("8.0", null)]
        public static string base_convert(Context ctx, string num, int from_base, int to_base) => PhpMath.BaseConvert(ctx, num, from_base, to_base);

        [PhpLanguageVersion("8.0", null)]
        public static int sleep(Context ctx, long seconds) => Standard.Miscellaneous.Sleep(ctx, seconds).Value;

        [PhpLanguageVersion("8.0", null)]
        public static void usleep(Context ctx, long microseconds) => Standard.Miscellaneous.USleep(ctx, microseconds);

        /// <returns>The <c>int</c> comparison if <paramref name="operator"/> is <c>null</c> (PHP 8's <c>?string $operator</c>), else the <c>bool</c> result of the operator.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpValue version_compare(Context ctx, string version1, string version2, string @operator) => @operator == null ? Standard.Miscellaneous.version_compare(version1, version2) : Standard.Miscellaneous.VersionCompare(ctx, version1, version2, @operator).Value;

        [PhpLanguageVersion("8.0", null)]
        public static int extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags = ExtractType.Overwrite) => Variables.Extract(ctx, locals, array, flags, prefix: null).Value;

        /// <param name="prefix">The prefix of variable names; <c>null</c> is the empty prefix.</param>
        [PhpLanguageVersion("8.0", null)]
        public static int extract(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.Locals)] PhpArray locals, PhpArray array, ExtractType flags, string prefix) => Variables.Extract(ctx, locals, array, flags, prefix ?? string.Empty).Value;
        [PhpLanguageVersion("8.0", null)]
        public static PhpString str_repeat(Context ctx, PhpString @string, int times) => Strings.StrRepeat(ctx, @string, times).Value;

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray explode(Context ctx, string separator, string @string, int limit = int.MaxValue) => Strings.Explode(ctx, separator, @string, limit);

        [PhpLanguageVersion("8.0", null)]
        public static int substr_count(Context ctx, string haystack, string needle, int offset = 0, int length = int.MaxValue) => Strings.SubstrCount(ctx, haystack, needle, offset, length);

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray str_split(Context ctx, PhpString @string, int length = 1) => Strings.StrSplit(ctx, @string, length);

        [PhpLanguageVersion("8.0", null)]
        public static string chunk_split(Context ctx, string @string, int length = 76, string separator = "\r\n") => Strings.ChunkSplit(ctx, @string, length, separator);

        [PhpLanguageVersion("8.0", null)]
        public static string wordwrap(Context ctx, string @string, int width = 75, string @break = "\n", bool cut_long_words = false) => Strings.WordWrap(ctx, @string, width, @break, cut_long_words);

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_fill(Context ctx, int start_index, int count, PhpValue value) => Standard.Arrays.ArrayFill(ctx, start_index, count, value);

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_pad(Context ctx, PhpArray array, long length, PhpValue value) => Standard.Arrays.ArrayPad(ctx, array, length, value);

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray range(Context ctx, PhpValue start, PhpValue end, PhpValue step) => Standard.Arrays.Range(ctx, start, end, step);

        [PhpLanguageVersion("8.0", null)]
        public static PhpArray array_combine(Context ctx, PhpArray keys, PhpArray values) => Standard.Arrays.ArrayCombine(ctx, keys, values);
    }
}
