using System;
using Pchp.Core;
using Pchp.Library.Resources;
using Pchp.Library.Streams;
using static Pchp.Core.PhpExtensionAttribute;

namespace Pchp.Library
{
    /// <summary>
    /// Functions of the <c>standard</c> extension removed in PHP 8.0.
    /// They have a container of their own, so a module compiled for PHP 8 does not import them.
    /// </summary>
    [PhpExtension(KnownExtensionNames.Standard)]
    public static class StandardRemovedInPhp8
    {
        /// <summary>
        /// Not supported.
        /// </summary>
        [Obsolete]
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string money_format(string format, double number)
        {
            throw new NotImplementedException();
        }

        #region convert_cyr_string

        #region cyrWin1251 (1251), cyrCp866 (20866), cyrIso88595 (28595), cyrMac (10007) conversion tables

        private static class CyrTables
        {
            /// <summary>
            /// Returns a Cyrillic translation table for a specified character set,
            /// </summary>
            /// <param name="code">The character set code. Can be one of 'k', 'w', 'i', 'a', 'd', 'm'.</param>
            /// <returns>The translation table or null if no table is associated with given charset code.</returns>
            public static byte[] GetCyrTableInternal(char code)
            {
                switch (char.ToUpperInvariant(code))
                {
                    case 'W':
                        return cyrWin1251;

                    case 'A':
                    case 'D':
                        return cyrCp866;

                    case 'I':
                        return cyrIso88595;

                    case 'M':
                        return cyrMac;

                    case 'K':
                        return null;

                    default:
                        return Array.Empty<byte>();
                }
            }

            /// <summary>
            /// Cyrillic translation table for Windows CP1251 character set.
            /// </summary>
            public static readonly byte[] cyrWin1251 = new byte[]
            {
                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                46,46,46,46,46,46,46,46,46,46,46,46,46,46,46,46,
                46,46,46,46,46,46,46,46,46,46,46,46,46,46,46,46,
                154,174,190,46,159,189,46,46,179,191,180,157,46,46,156,183,
                46,46,182,166,173,46,46,158,163,152,164,155,46,46,46,167,
                225,226,247,231,228,229,246,250,233,234,235,236,237,238,239,240,
                242,243,244,245,230,232,227,254,251,253,255,249,248,252,224,241,
                193,194,215,199,196,197,214,218,201,202,203,204,205,206,207,208,
                210,211,212,213,198,200,195,222,219,221,223,217,216,220,192,209,

                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,184,186,32,179,191,32,32,32,32,32,180,162,32,
                32,32,32,168,170,32,178,175,32,32,32,32,32,165,161,169,
                254,224,225,246,228,229,244,227,245,232,233,234,235,236,237,238,
                239,255,240,241,242,243,230,226,252,251,231,248,253,249,247,250,
                222,192,193,214,196,197,212,195,213,200,201,202,203,204,205,206,
                207,223,208,209,210,211,198,194,220,219,199,216,221,217,215,218,
            };

            /// <summary>
            /// Cyrillic translation table for CP866 character set.
            /// </summary>
            public static readonly byte[] cyrCp866 = new byte[]
            {
                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                225,226,247,231,228,229,246,250,233,234,235,236,237,238,239,240,
                242,243,244,245,230,232,227,254,251,253,255,249,248,252,224,241,
                193,194,215,199,196,197,214,218,201,202,203,204,205,206,207,208,
                35,35,35,124,124,124,124,43,43,124,124,43,43,43,43,43,
                43,45,45,124,45,43,124,124,43,43,45,45,124,45,43,45,
                45,45,45,43,43,43,43,43,43,43,43,35,35,124,124,35,
                210,211,212,213,198,200,195,222,219,221,223,217,216,220,192,209,
                179,163,180,164,183,167,190,174,32,149,158,32,152,159,148,154,

                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                205,186,213,241,243,201,32,245,187,212,211,200,190,32,247,198,
                199,204,181,240,242,185,32,244,203,207,208,202,216,32,246,32,
                238,160,161,230,164,165,228,163,229,168,169,170,171,172,173,174,
                175,239,224,225,226,227,166,162,236,235,167,232,237,233,231,234,
                158,128,129,150,132,133,148,131,149,136,137,138,139,140,141,142,
                143,159,144,145,146,147,134,130,156,155,135,152,157,153,151,154,
            };

            /// <summary>
            /// Cyrillic translation table for ISO88595 character set.
            /// </summary>
            public static readonly byte[] cyrIso88595 = new byte[]
            {
                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,179,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                225,226,247,231,228,229,246,250,233,234,235,236,237,238,239,240,
                242,243,244,245,230,232,227,254,251,253,255,249,248,252,224,241,
                193,194,215,199,196,197,214,218,201,202,203,204,205,206,207,208,
                210,211,212,213,198,200,195,222,219,221,223,217,216,220,192,209,
                32,163,32,32,32,32,32,32,32,32,32,32,32,32,32,32,

                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,241,32,32,32,32,32,32,32,32,32,32,32,32,
                32,32,32,161,32,32,32,32,32,32,32,32,32,32,32,32,
                238,208,209,230,212,213,228,211,229,216,217,218,219,220,221,222,
                223,239,224,225,226,227,214,210,236,235,215,232,237,233,231,234,
                206,176,177,198,180,181,196,179,197,184,185,186,187,188,189,190,
                191,207,192,193,194,195,182,178,204,203,183,200,205,201,199,202,
            };

            /// <summary>
            /// Cyrillic translation table for Mac character set.
            /// </summary>
            public static readonly byte[] cyrMac = new byte[]
            {
                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                225,226,247,231,228,229,246,250,233,234,235,236,237,238,239,240,
                242,243,244,245,230,232,227,254,251,253,255,249,248,252,224,241,
                160,161,162,163,164,165,166,167,168,169,170,171,172,173,174,175,
                176,177,178,179,180,181,182,183,184,185,186,187,188,189,190,191,
                128,129,130,131,132,133,134,135,136,137,138,139,140,141,142,143,
                144,145,146,147,148,149,150,151,152,153,154,155,156,179,163,209,
                193,194,215,199,196,197,214,218,201,202,203,204,205,206,207,208,
                210,211,212,213,198,200,195,222,219,221,223,217,216,220,192,255,

                0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,
                16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,
                32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,
                48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,
                64,65,66,67,68,69,70,71,72,73,74,75,76,77,78,79,
                80,81,82,83,84,85,86,87,88,89,90,91,92,93,94,95,
                96,97,98,99,100,101,102,103,104,105,106,107,108,109,110,111,
                112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,

                192,193,194,195,196,197,198,199,200,201,202,203,204,205,206,207,
                208,209,210,211,212,213,214,215,216,217,218,219,220,221,222,223,
                160,161,162,222,164,165,166,167,168,169,170,171,172,173,174,175,
                176,177,178,221,180,181,182,183,184,185,186,187,188,189,190,191,
                254,224,225,246,228,229,244,227,245,232,233,234,235,236,237,238,
                239,223,240,241,242,243,230,226,252,251,231,248,253,249,247,250,
                158,128,129,150,132,133,148,131,149,136,137,138,139,140,141,142,
                143,159,144,145,146,147,134,130,156,155,135,152,157,153,151,154,
            };
        }

        #endregion

        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static PhpString convert_cyr_string(byte[] bytes, string srcCharset, string dstCharset)
        {
            if (bytes == null) return default(PhpString);
            if (bytes.Length == 0) return new PhpString();

            // checks srcCharset argument:
            if (srcCharset == null || srcCharset == String.Empty)
            {
                PhpException.InvalidArgument(nameof(srcCharset), LibResources.arg_null_or_empty);
                return new PhpString();
            }

            // checks dstCharset argument:
            if (dstCharset == null || dstCharset == String.Empty)
            {
                PhpException.InvalidArgument(nameof(dstCharset), LibResources.arg_null_or_empty);
                return new PhpString();
            }

            // get and check source charset table:
            byte[] fromTable = CyrTables.GetCyrTableInternal(srcCharset[0]);
            if (fromTable != null && fromTable.Length < 256)
            {
                PhpException.Throw(PhpError.Warning, LibResources.invalid_src_charset);
                return new PhpString();
            }

            // get and check destination charset table:
            byte[] toTable = CyrTables.GetCyrTableInternal(dstCharset[0]);
            if (toTable != null && toTable.Length < 256)
            {
                PhpException.Throw(PhpError.Warning, LibResources.invalid_dst_charset);
                return new PhpString();
            }

            byte[] data = bytes;
            byte[] result = new byte[data.Length];

            // perform conversion:
            if (fromTable == null)
            {
                if (toTable != null)
                {
                    for (int i = 0; i < data.Length; i++) result[i] = toTable[data[i] + 256];
                }
            }
            else
            {
                if (toTable == null)
                {
                    for (int i = 0; i < data.Length; i++) result[i] = fromTable[data[i]];
                }
                else
                {
                    for (int i = 0; i < data.Length; i++) result[i] = toTable[fromTable[data[i]] + 256];
                }
            }

            return new PhpString(result);
        }

        #endregion

        /// <summary>
        /// Converts logical Hebrew text to visual text and also converts new lines '\n' to "&lt;br/&gt;".
        /// </summary>
        /// <param name="str">The string to convert.</param>
        /// <returns>The converted string.</returns>
        /// <remarks>Although PHP returns false if <paramref name="str"/> is null or empty there is no reason to do so.</remarks>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string hebrevc(string str)
        {
            return Strings.HebrewReverseInternal(str, 0, true);
        }

        /// <summary>
        /// Converts logical Hebrew text to visual text and also converts new lines '\n' to "&lt;br/&gt;".
        /// </summary>
        /// <param name="str">The string to convert.</param>
        /// <param name="maxCharactersPerLine">Maximum number of characters per line.</param>
        /// <returns>The converted string.</returns>
        /// <remarks>Although PHP returns false if <paramref name="str"/> is null or empty there is no reason to do so.</remarks>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string hebrevc(string str, int maxCharactersPerLine)
        {
            return Strings.HebrewReverseInternal(str, maxCharactersPerLine, true);
        }

        /// <summary>
        /// Gets the current configuration setting of magic_quotes_gpc.
        /// Always returns <c>false</c>.
        /// </summary>
        /// <returns>Always <c>false</c>.</returns>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static bool get_magic_quotes_gpc() => false;

        /// <summary>
        /// Returns the current active configuration setting of <c>magic_quotes_runtime</c>.
        /// Always <c>false</c>.
        /// </summary>
        /// <returns>Always <c>false</c>.</returns>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static bool get_magic_quotes_runtime() => false;

        /// <summary>
        /// Gets a whole line from file pointer and strips HTML tags.
        /// </summary>
        [return: CastToFalse]
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string fgetss(PhpResource handle)
        {
            return ReadLineStripTagsInternal(handle, -1, null);
        }

        /// <summary>
        /// Gets one line from file pointer and strips HTML tags.
        /// </summary>
        /// <param name="handle"></param>
        /// <param name="length"></param>
        /// <param name="allowableTags"></param>
        /// <returns></returns>
        [return: CastToFalse]
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string fgetss(PhpResource handle, int length, string allowableTags = null)
        {
            if (length <= 0 && length != -1)
            {
                //PhpException.Throw(PhpError.Warning, LibResources.GetString("arg_negative", "Length"));
                //return null;
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            return ReadLineStripTagsInternal(handle, length, allowableTags);
        }

        static string ReadLineStripTagsInternal(PhpResource handle, int length, string allowableTags)
        {
            var stream = PhpStream.GetValid(handle);
            if (stream == null)
            {
                return null;
            }

            var line = stream.ReadLine(length, null);
            if (line != null)
            {
                int state = stream.StripTagsState;
                line = Strings.StripTags(line, new Strings.TagsHelper(allowableTags), ref state);
                stream.StripTagsState = state;
            }

            return line;
        }

        /// <summary>
        /// Counts hash value needed by EZMLM.
        /// </summary>
        /// <param name="addr">Mail address for which is hash value calculating.</param>
        /// <returns>Calculated hash value.</returns>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static int ezmlm_hash(string addr)
        {
            // this algorithm is assumed from PHP source code

            uint h = 5381; // must be 32-bit unsigned
            addr = addr.ToLower();

            unchecked // overflow may occur, this is OK.
            {
                for (int j = 0; j < addr.Length; j++)
                {
                    h = (h + (h << 5)) ^ (uint)addr[j];
                }
            }

            h = (h % 53);

            return (int)h;
        }

        /// <summary>
        /// Checks whether a dereferenced variable is double.
        /// Alias for is_float().
        /// </summary>
        /// <param name="variable">The variable.</param>
        /// <returns>Whether <paramref name="variable"/> is double.</returns>
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static bool is_real(PhpValue variable) => Variables.is_double(variable);
    }

    /// <summary>
    /// Functions of the <c>zlib</c> extension removed in PHP 8.0.
    /// They have a container of their own, so a module compiled for PHP 8 does not import them.
    /// </summary>
    [PhpExtension("zlib")]
    public static class ZlibRemovedInPhp8
    {
        /// <summary>
        /// Identical to gzgets(), except that gzgetss() attempts to strip any HTML and PHP tags from the text it reads.
        /// </summary>
        /// <param name="zp">The gz-file pointer. It must be valid, and must point to a file successfully opened by gzopen().</param>
        /// <param name="length">The length of data to get.</param>
        /// /// <param name="allowable_tags">You can use this optional parameter to specify tags which should not be stripped.</param>
        /// <returns>The uncompressed and striped string, or FALSE on error.</returns>
        [return: CastToFalse]
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static string gzgetss(PhpResource zp, int length = -1, string allowable_tags = null)
        {
            return length < 0
                ? StandardRemovedInPhp8.fgetss(zp)
                : StandardRemovedInPhp8.fgetss(zp, length, allowable_tags);
        }
    }
}
