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
    }
}
