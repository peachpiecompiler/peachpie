using Pchp.Core;
using static Pchp.Library.PhpHash;

namespace Pchp.Library
{
    /// <summary>
    /// The PHP 7 forms of the <c>hash</c> functions whose PHP 8 signature is narrower: PHP 7 returns <c>FALSE</c> for an invalid argument value, where PHP 8 throws <c>ValueError</c>.
    /// The runtime declares every public function of an imported container, so each level has a container of its own (<see cref="HashPhp8"/>).
    /// A form only calls the body, which makes the check.
    /// </summary>
    [PhpExtension("hash")]
    public static class HashPhp7
    {
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpString hash(Context ctx, string algo, byte[] data, bool binary = false) => Hash(ctx, algo, data, binary);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static HashContext hash_init(Context ctx, string algo, HashInitOptions flags = HashInitOptions.HASH_DEFAULT, byte[] key = null) => HashInit(ctx, algo, flags, key);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpString hash_hmac(Context ctx, string algo, byte[] data, byte[] key, bool binary = false) => HashHmac(ctx, algo, data, key, binary);

        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpString hash_pbkdf2(Context ctx, string algo, byte[] password, byte[] salt, int iterations, int length = 0, bool binary = false) => HashPbkdf2(ctx, algo, password, salt, iterations, length, binary);
    }

    /// <summary>
    /// The PHP 8 forms of the functions in <see cref="HashPhp7"/>, with the return type of PHP 8; the body has thrown <c>ValueError</c> where PHP 7 fails.
    /// </summary>
    [PhpExtension("hash")]
    public static class HashPhp8
    {
        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash(Context ctx, string algo, byte[] data, bool binary = false) => Hash(ctx, algo, data, binary);

        [PhpLanguageVersion("8.0", null)]
        public static HashContext hash_init(Context ctx, string algo, HashInitOptions flags = HashInitOptions.HASH_DEFAULT, byte[] key = null) => HashInit(ctx, algo, flags, key);

        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash_hmac(Context ctx, string algo, byte[] data, byte[] key, bool binary = false) => HashHmac(ctx, algo, data, key, binary);

        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash_pbkdf2(Context ctx, string algo, byte[] password, byte[] salt, int iterations, int length = 0, bool binary = false) => HashPbkdf2(ctx, algo, password, salt, iterations, length, binary);
    }
}
