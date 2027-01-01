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
        /// <inheritdoc cref="HashPhp8.hash"/>
        /// <returns>The message digest, or <c>FALSE</c> after PHP 7's warning if <paramref name="algo"/> is not a hashing algorithm.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpString hash(Context ctx, string algo, byte[] data, bool binary = false) => Hash(ctx, algo, data, binary);

        /// <inheritdoc cref="HashPhp8.hash_init"/>
        /// <returns>The hashing context, or <c>FALSE</c> after PHP 7's warning if <paramref name="algo"/> is not a hashing algorithm,
        /// or if HMAC is requested with a non-cryptographic algorithm or without <paramref name="key"/>.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static HashContext hash_init(Context ctx, string algo, HashInitOptions flags = HashInitOptions.HASH_DEFAULT, byte[] key = null) => HashInit(ctx, algo, flags, key);

        /// <inheritdoc cref="HashPhp8.hash_hmac"/>
        /// <returns>The message digest, or <c>FALSE</c> after PHP 7's warning if <paramref name="algo"/> is not a cryptographic hashing algorithm.</returns>
        [PhpLanguageVersion(null, "7.4")]
        [return: CastToFalse]
        public static PhpString hash_hmac(Context ctx, string algo, byte[] data, byte[] key, bool binary = false) => HashHmac(ctx, algo, data, key, binary);

        /// <inheritdoc cref="HashPhp8.hash_pbkdf2"/>
        /// <returns>The derived key, or <c>FALSE</c> after PHP 7's warning if <paramref name="algo"/> is not a cryptographic hashing algorithm,
        /// <paramref name="iterations"/> is not greater than 0, or <paramref name="length"/> is negative.</returns>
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
        /// <summary>
        /// Generates a hash value (message digest).
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="algo">The name of the hashing algorithm, see <see cref="PhpHash.hash_algos"/>.</param>
        /// <param name="data">The message to be hashed.</param>
        /// <param name="binary">Whether to return raw binary data instead of lowercase hexits.</param>
        /// <returns>The message digest.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash(Context ctx, string algo, byte[] data, bool binary = false) => Hash(ctx, algo, data, binary);

        /// <summary>
        /// Initializes an incremental hashing context.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="algo">The name of the hashing algorithm, see <see cref="PhpHash.hash_algos"/>.</param>
        /// <param name="flags">Optional settings; <see cref="HashInitOptions.HASH_HMAC"/> makes an HMAC.</param>
        /// <param name="key">The shared secret key of the HMAC.</param>
        /// <returns>The hashing context.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static HashContext hash_init(Context ctx, string algo, HashInitOptions flags = HashInitOptions.HASH_DEFAULT, byte[] key = null) => HashInit(ctx, algo, flags, key);

        /// <summary>
        /// Generates a keyed hash value using the HMAC method.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="algo">The name of the cryptographic hashing algorithm, see <see cref="PhpHash.hash_hmac_algos"/>.</param>
        /// <param name="data">The message to be hashed.</param>
        /// <param name="key">The shared secret key.</param>
        /// <param name="binary">Whether to return raw binary data instead of lowercase hexits.</param>
        /// <returns>The message digest.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash_hmac(Context ctx, string algo, byte[] data, byte[] key, bool binary = false) => HashHmac(ctx, algo, data, key, binary);

        /// <summary>
        /// Generate a PBKDF2 key derivation of a supplied password.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="algo">The name of the cryptographic hashing algorithm, see <see cref="PhpHash.hash_hmac_algos"/>.</param>
        /// <param name="password">The password to use for the derivation.</param>
        /// <param name="salt">The salt to use for the derivation.</param>
        /// <param name="iterations">The number of internal iterations to perform for the derivation.</param>
        /// <param name="length">The length of the output string; <c>0</c> is the length of the algorithm's output.</param>
        /// <param name="binary">Whether to return raw binary data instead of lowercase hexits.</param>
        /// <returns>The derived key.</returns>
        [PhpLanguageVersion("8.0", null)]
        public static PhpString hash_pbkdf2(Context ctx, string algo, byte[] password, byte[] salt, int iterations, int length = 0, bool binary = false) => HashPbkdf2(ctx, algo, password, salt, iterations, length, binary);
    }
}
