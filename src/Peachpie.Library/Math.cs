using Pchp.Core;
using Pchp.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pchp.Library
{
    /// <summary>
	/// Implements PHP mathematical functions and constants.
	/// </summary>
	/// <threadsafety static="true"/>
	[PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Standard)]
    public static class PhpMath
    {
        #region Per-request Random Number Generators

        // since 7.1: rand() aliases to mt_rand() and corr.
        /// <summary>
        /// Gets an initialized random number generator associated with the current thread.
        /// </summary>
        internal static Random Generator => MTGenerator;
        //readonly static ThreadLocal<Random> _generator = new ThreadLocal<Random>(
        //    () => new Random(unchecked((int)System.DateTime.UtcNow.ToFileTimeUtc())));

        /// <summary>
		/// Gets an initialized Mersenne Twister random number generator associated with the current thread.
		/// </summary>
		internal static MersenneTwister MTGenerator => _mtGenerator.Value;   // lazily creates the value using the factory method once
        readonly static ThreadLocal<MersenneTwister> _mtGenerator = new ThreadLocal<MersenneTwister>(
            () => new MersenneTwister(unchecked((uint)System.DateTime.UtcNow.ToFileTimeUtc())));

        #endregion

        #region Constants

        public const double M_PI = Math.PI;
        public const double M_E = Math.E;
        public const double M_LOG2E = 1.4426950408889634074;
        public const double M_LOG10E = 0.43429448190325182765;
        public const double M_LN2 = 0.69314718055994530942;
        public const double M_LN10 = 2.30258509299404568402;
        public const double M_PI_2 = 1.57079632679489661923;
        public const double M_PI_4 = 0.78539816339744830962;
        public const double M_1_PI = 0.31830988618379067154;
        public const double M_2_PI = 0.63661977236758134308;
        public const double M_SQRTPI = 1.77245385090551602729;
        public const double M_2_SQRTPI = 1.12837916709551257390;
        /// <summary>sqrt(2)</summary>
        public const double M_SQRT2 = 1.41421356237309504880;
        public const double M_SQRT3 = 1.73205080756887729352;
        public const double M_SQRT1_2 = 0.70710678118654752440;
        public const double M_LNPI = 1.14472988584940017414;
        public const double M_EULER = 0.57721566490153286061;
        public const double NAN = double.NaN;
        public const double INF = double.PositiveInfinity;

        public const int MT_RAND_MT19937 = 0;
        public const int MT_RAND_PHP = 1;

        #endregion

        #region Absolutize Range

        /// <summary>
        /// Absolutizes range specified by an offset and a length relatively to a dimension of an array.
        /// </summary>
        /// <param name="count">The number of items in array. Should be non-negative.</param>
        /// <param name="offset">
        /// The offset of the range relative to the beginning (if non-negative) or the end of the array (if negative).
        /// If the offset underflows or overflows the length is shortened appropriately.
        /// </param>
        /// <param name="length">
        /// The length of the range if non-negative. Otherwise, its absolute value is the number of items
        /// which will not be included in the range from the end of the array. In the latter case 
        /// the range ends with the |<paramref name="length"/>|-th item from the end of the array (counting from zero).
        /// </param>
        /// <remarks>
        /// Ensures that <c>[offset,offset + length]</c> is subrange of <c>[0,count]</c>.
        /// </remarks>
        /// <returns>Value indicating whether the offset is within a valid range, otherwise the caller should return <c>FALSE</c>.</returns>
        internal static bool AbsolutizeRange(ref int offset, ref int length, int count)
        {
            Debug.Assert(count >= 0);

            // prevents overflows:
            if (offset >= count || count == 0)
            {
                length = 0;

                if (offset == count)
                {
                    return true;
                }
                else
                {
                    offset = count;
                    return false;
                }
            }

            // negative offset => offset is relative to the end of the string:
            if (offset < 0)
            {
                offset += count;
                if (offset < 0)
                {
                    offset = 0;
                }
            }

            Debug.Assert(offset >= 0 && offset < count);

            if (length < 0)
            {
                // there is count-offset items from offset to the end of array,
                // the last |length| items is taken away:
                length = count - offset + length;
                if (length < 0) length = 0;
            }
            else if ((long)offset + length > count)
            {
                // interval ends on the end of array:
                length = count - offset;
            }

            Debug.Assert(length >= 0 && offset + length <= count);

            return true;
        }

        #endregion

        #region rand, srand, getrandmax, uniqid, lcg_value, random_int, random_bytes

        /// <summary>
        /// Seed the random number generator. No return value.
        /// </summary>
        public static void srand() => mt_srand();

        /// <summary>
        /// Seed the random number generator. No return value.
        /// </summary>
        /// <param name="seed">Optional seed value.</param>
        public static void srand(int seed) => mt_srand(seed);

        /// <summary>
        /// Show largest possible random value.
        /// </summary>
        /// <returns>The largest possible random value returned by rand().</returns>
		public static int getrandmax() => mt_getrandmax();

        /// <summary>
        /// Generate a random integer.
        /// </summary>
        /// <returns>A pseudo random value between 0 and getrandmax(), inclusive.</returns>
        public static int rand() => mt_rand();

        /// <summary>
        /// Generate a random integer.
        /// </summary>
        /// <param name="min">The lowest value to return.</param>
        /// <param name="max">The highest value to return.</param>
        /// <returns>A pseudo random value between min and max, inclusive. </returns>
        public static int rand(int min, int max) => (min < max) ? MTGenerator.Next(min, max) : MTGenerator.Next(max, min);

        /// <summary>
        /// Generate a unique ID.
        /// </summary>
        /// <remarks>
        /// With an empty prefix, the returned string will be 14 characters long. If more_entropy is TRUE, it will be 23 characters.
        /// </remarks>
        /// <param name="prefix">Use the specified prefix.</param>
        /// <param name="more_entropy">Use LCG to generate a random postfix.</param>
        /// <returns>A pseudo-random string composed from the given prefix, current time and a random postfix.</returns>
        public static string uniqid(string prefix = "", bool more_entropy = false)
        {
            // Note that Ticks specify time in 100nanoseconds but it is raised each 100144 
            // ticks which is around 10 times a second (the same for Milliseconds).

            const int tickslength = 14;

            // 14 digits, hexadecimal, lowercased
            var ticks = ((ulong)(System.DateTime.UtcNow.Ticks + MTGenerator.Next()))
                .ToString("x" /*x14*/, CultureInfo.InvariantCulture);

            if (ticks.Length > tickslength)
                ticks = ticks.Remove(tickslength);
            else if (ticks.Length < tickslength)
                ticks = ticks.PadLeft(tickslength, '0');

            if (more_entropy)
            {
                // 8 digits from the lcg:
                var rnd = ((ulong)(lcg_value() * 100_000_000)).ToString("d8", CultureInfo.InvariantCulture);
                return prefix + ticks + "." + rnd;
            }
            else
            {
                return prefix + ticks;
            }
        }

        /// <summary>
        /// Generates a pseudo-random number using linear congruential generator in the range of (0,1).
        /// </summary>
        /// <remarks>
        /// This method uses the Framwork <see cref="rand()"/> generator
        /// which may or may not be the same generator as the PHP one (L(CG(2^31 - 85),CG(2^31 - 249))).
        /// </remarks>
        /// <returns></returns>
        public static double lcg_value() => MTGenerator.NextDouble();

        /// <summary>
        /// Generates cryptographically secure pseudo-random integers.
        /// </summary>
        /// <param name="min">The lowest value to be returned, which must be <see cref="Environment.PHP_INT_MIN"/> or higher.</param>
        /// <param name="max">The highest value to be returned, which must be less than or equal to <see cref="Environment.PHP_INT_MAX"/>.</param>
        /// <returns>Returns a cryptographically secure random integer in the range <paramref name="min"/> to <paramref name="max"/>, inclusive.</returns>
        public static long random_int(long min, long max)
        {
            if (max < min)
            {
                throw new Spl.Error(Resources.LibResources.min_must_be_less_or_equal_to_max);
            }
            else if (max == min)
            {
                return min;
            }

            Span<byte> bytes = stackalloc byte[sizeof(long)];

            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }

            var value = (decimal)BitConverter.ToUInt64(bytes);

            // adjust to min/max
            var length = (decimal)max - min + 1;
            value = min + (value % length);
            return (long)value;
        }

        /// <summary>
        /// Generates cryptographically secure pseudo-random bytes.
        /// </summary>
        public static PhpString random_bytes(int length)
        {
            if (length <= 0)
            {
                throw new Spl.Error(string.Format(Resources.LibResources.arg_negative_or_zero, nameof(length)));
            }

            var bytes = new byte[length];

            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }

            return new PhpString(bytes);
        }

        #endregion

        #region mt_getrandmax, mt_rand, mt_srand

        public static int mt_getrandmax()
        {
            return Int32.MaxValue;
        }

        public static int mt_rand()
        {
            return MTGenerator.Next();
        }

        /// <summary>
        /// The body of the two-argument <c>mt_rand</c> (<see cref="StandardPhp7.mt_rand"/>, <see cref="StandardPhp8.mt_rand"/>):
        /// a random value between <paramref name="min"/> and <paramref name="max"/>, or <c>null</c> after PHP 7's warning if <paramref name="max"/> is smaller.
        /// </summary>
        internal static int? MtRand(Context ctx, int min, int max) // TODO: long min, long max, mt_getrandmax
        {
            if (max < min) { ctx.ArgumentValueError(nameof(mt_rand), 2, nameof(max), "must be greater than or equal to argument #1 ($min)", $"max({max}) is smaller than min({min})"); return null; }
            return MTGenerator.Next(min, max);
        }

        /// <summary>
        /// <see cref="mt_srand(int, MtMode)"/> mode.
        /// </summary>
        public enum MtMode : int
        {
            MT19937 = MT_RAND_MT19937,
            PHP = MT_RAND_PHP,
        }

        /// <summary>
        /// Seed the better random number generator.
        /// No return value.
        /// </summary>
        public static void mt_srand()
        {
            mt_srand(unchecked((int)System.DateTime.UtcNow.Ticks));
        }

        /// <summary>
        /// Seed the better random number generator.
        /// No return value.
        /// </summary>
        /// <param name="seed">Optional seed value.</param>
        public static void mt_srand(int seed)
        {
            MTGenerator.Seed(unchecked((uint)seed));
        }

        /// <summary>
        /// Seed the better random number generator.
        /// No return value.
        /// </summary>
        /// <param name="seed">Optional seed value.</param>
        /// <param name="mode">Seed algorithm implementation.</param>
        public static void mt_srand(int seed, MtMode mode = MtMode.MT19937)
        {
            if (mode != MtMode.MT19937)
            {
                PhpException.ArgumentValueNotSupported(nameof(mode), mode.ToString());
            }

            mt_srand(seed);
        }

        #endregion

        #region is_nan,is_finite,is_infinite

        public static bool is_nan(double val)
        {
            return Double.IsNaN(val);
        }

        public static bool is_finite(double val)
        {
            return !Double.IsInfinity(val);
        }

        public static bool is_infinite(double val)
        {
            return Double.IsInfinity(val);
        }

        #endregion

        #region decbin, bindec, decoct, octdec, dechex, hexdec, base_convert

        /// <summary>
        /// Converts the given number to int64 (if the number is whole and fits into the int64's range).
        /// </summary>
        /// <param name="number">The number.</param>
        /// <returns><c>long</c> representation of number if possible, otherwise a <c>double</c> representation.</returns>
        private static PhpNumber ConvertToLong(double number)
        {
            if ((Math.Round(number) == number) && (number <= long.MaxValue) && (number >= long.MinValue))
            {
                return PhpNumber.Create((long)number);
            }
            return PhpNumber.Create(number);
        }

        /// <summary>
        /// Converts the lowest 32 bits of the given number to a binary string.
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        public static string decbin(double number)
        {
            // Trim the number to the lower 32 binary digits.
            uint temp = unchecked((uint)number);
            return DoubleToBase(temp, 2) ?? "0";
        }

        ///// <summary>
        ///// Converts the lowest 32 bits of the given number to a binary string.
        ///// </summary>
        ///// <param name="number"></param>
        ///// <returns></returns>
        //public static string decbin_unicode(double number)
        //{
        //    // Trim the number to the lower 32 binary digits.
        //    uint temp = unchecked((uint)number);
        //    return DoubleToBaseUnicode(temp, 2);
        //}

        /// <summary>
        /// Returns the decimal equivalent of the binary number represented by the binary_string argument.
        /// bindec() converts a binary number to an integer or, if needed for size reasons, double.
        /// </summary>
        /// <param name="binary_number">The binary string to convert.</param>
        /// <returns>The decimal value of <paramref name="binary_number"/>.</returns>
        public static PhpNumber bindec(string binary_number)
        {
            if (binary_number == null)
                return PhpNumber.Default;

            return ConvertToLong(BaseToDouble(binary_number, 2));
        }


        //[ImplementsFunction("bindec_unicode")]
        //public static object bindec_unicode(string str)
        //{
        //    if (str == null) return 0;
        //    return ConvertToInt(BaseToDoubleUnicode(str, 2));
        //}

        /// <summary>
        /// Returns a string containing an octal representation of the given number argument.
        /// </summary>
        /// <param name="decimal_number">Decimal value to convert.</param>
        /// <returns>Octal string representation of <paramref name="decimal_number"/>.</returns>
        public static string decoct(int decimal_number)
        {
            return System.Convert.ToString(decimal_number, 8);
        }

        /// <summary>
        /// Returns the decimal equivalent of the octal number represented by the <paramref name="octal_number"/> argument.
        /// </summary>
        /// <param name="octal_number">The octal string to convert.</param>
        /// <returns>The decimal representation of <paramref name="octal_number"/>.</returns>
        public static PhpNumber octdec(string octal_number)
        {
            if (octal_number == null)
                return PhpNumber.Default;

            return ConvertToLong(BaseToDouble(octal_number, 8));
        }

        //public static object octdec_unicode(string str)
        //{
        //    if (str == null) return 0;
        //    return ConvertToInt(BaseToDoubleUnicode(str, 8));
        //}

        /// <summary>
        /// Returns a string containing a hexadecimal representation of the given number argument.
        /// </summary>
        /// <param name="decimal_number">Decimal value to convert.</param>
        /// <returns>Hexadecimal string representation of <paramref name="decimal_number"/>.</returns>
        public static string dechex(long decimal_number)
        {
            return System.Convert.ToString(decimal_number, 16);
        }

        //public static string dechex_unicode(int number)
        //{
        //    return System.Convert.ToString(number, 16);
        //}

        /// <summary>
        /// Hexadecimal to decimal.
        /// Returns the decimal equivalent of the hexadecimal number represented by the hex_string argument. hexdec() converts a hexadecimal string to a decimal number.
        /// hexdec() will ignore any non-hexadecimal characters it encounters.
        /// </summary>
        /// <param name="hexadecimal_number">The hexadecimal string to convert.</param>
        /// <returns>The decimal representation of <paramref name="hexadecimal_number"/>.</returns>
        public static PhpNumber hexdec(string hexadecimal_number)
        {
            if (hexadecimal_number == null)
                return PhpNumber.Default;

            return ConvertToLong(BaseToDouble(hexadecimal_number, 16));
        }

        //public static object hexdec_unicode(string str)
        //{
        //    if (str == null) return 0;
        //    return ConvertToInt(BaseToDoubleUnicode(str, 16));
        //}

        private static double BaseToDouble(string number, int fromBase)
        {
            if (number == null)
            {
                PhpException.ArgumentNull(nameof(number));
                return 0.0;
            }

            double fnum = 0;
            for (int i = 0; i < number.Length; i++)
            {
                int digit = Core.Convert.AlphaNumericToDigit(number[i]);
                if (digit < fromBase)
                {
                    fnum = fnum * fromBase + digit;
                }
                else
                {
                    // Warning ?
                }
            }

            return fnum;
        }

        //private static double BaseToDoubleUnicode(string number, int fromBase)
        //{
        //    if (number == null)
        //    {
        //        throw new NotImplementedException();
        //        //PhpException.ArgumentNull("number");
        //        //return 0.0;
        //    }

        //    if (fromBase < 2 || fromBase > 36)
        //    {
        //        throw new NotImplementedException();
        //        //PhpException.InvalidArgument("toBase", LibResources.GetString("arg_out_of_bounds"));
        //        //return 0.0;
        //    }

        //    double fnum = 0;
        //    for (int i = 0; i < number.Length; i++)
        //    {
        //        int digit = Pchp.Core.Convert.AlphaNumericToDigit(number[i]);
        //        if (digit < fromBase)
        //            fnum = fnum * fromBase + digit;
        //    }

        //    return fnum;
        //}

        private const string digitsUnicode = "0123456789abcdefghijklmnopqrstuvwxyz";
        private static byte[] digits = new byte[] {(byte)'0',(byte)'1',(byte)'2',(byte)'3',(byte)'4',(byte)'5',(byte)'6',(byte)'7',(byte)'8',(byte)'9',
            (byte)'a',(byte)'b',(byte)'c',(byte)'d',(byte)'e',(byte)'f',(byte)'g',(byte)'h',(byte)'i',(byte)'j',(byte)'k',(byte)'l',(byte)'m',(byte)'n',
            (byte)'o',(byte)'p',(byte)'q',(byte)'r',(byte)'s',(byte)'t',(byte)'u',(byte)'v',(byte)'w',(byte)'x',(byte)'y',(byte)'z' };

        private static string DoubleToBase(double number, int toBase)
        {
            // Don't try to convert infinity or NaN:
            if (double.IsInfinity(number) || double.IsNaN(number))
            {
                PhpException.InvalidArgument(nameof(number), Resources.LibResources.arg_out_of_bounds);
                return null; // FALSE
            }

            double fvalue = Math.Floor(number); /* floor it just in case */
            if (Math.Abs(fvalue) < 1)
            {
                return "0";
            }

            var sb = ObjectPools.GetStringBuilder();

            while (Math.Abs(fvalue) >= 1)
            {
                double mod = fmod(fvalue, toBase);
                int i = (int)mod;
                char c = digitsUnicode[i];
                //sb.Append(digits[(int) fmod(fvalue, toBase)]);
                sb.Append(c);
                fvalue /= toBase;
            }

            return Core.Utilities.StringUtils.Reverse(ObjectPools.GetStringAndReturn(sb));
        }

        /// <summary>
        /// The body of <c>base_convert</c> (<see cref="StandardPhp7.base_convert"/>, <see cref="StandardPhp8.base_convert"/>):
        /// <paramref name="num"/> in base <paramref name="from_base"/> converted to base <paramref name="to_base"/>,
        /// or <c>null</c> after PHP 7's warning if a base is not between 2 and 36.
        /// </summary>
        internal static string BaseConvert(Context ctx, string num, int from_base, int to_base)
        {
            if (from_base < 2 || from_base > 36) { ctx.ArgumentValueError(nameof(StandardPhp8.base_convert), 2, nameof(from_base), "must be between 2 and 36 (inclusive)", $"Invalid `from base' ({from_base})"); return null; }
            if (to_base < 2 || to_base > 36) { ctx.ArgumentValueError(nameof(StandardPhp8.base_convert), 3, nameof(to_base), "must be between 2 and 36 (inclusive)", $"Invalid `to base' ({to_base})"); return null; }

            if (num == null)
            {
                return "0";
            }

            return DoubleToBase(BaseToDouble(num, from_base), to_base);
        }

        #endregion

        #region deg2rad, pi, cos, sin, tan, acos, asin, atan, atan2

        /// <summary>
        /// Degrees to radians.
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        public static double deg2rad(double number)
        {
            return number / 180 * Math.PI;
        }

        /// <summary>
        /// Radians to degrees.
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        public static double rad2deg(double number)
        {
            return number / Math.PI * 180;
        }

        /// <summary>
        /// Returns an approximation of pi.
        /// </summary>
        /// <returns>The value of pi as <c>double</c>.</returns>
		public static double pi()
        {
            return Math.PI;
        }

        /// <summary>
        /// Returns the arc cosine of arg in radians.
        /// acos() is the complementary function of cos(), which means that <paramref name="number"/>==cos(acos(<paramref name="number"/>)) for every value of a that is within acos()' range.
        /// </summary>
        /// <param name="number">The argument to process.</param>
        /// <returns>The arc cosine of <paramref name="number"/> in radians.</returns>
		public static double acos(double number)
        {
            return Math.Acos(number);
        }

        /// <summary>
        /// Returns the arc sine of arg in radians. asin() is the complementary function of sin(), which means that <paramref name="number"/>==sin(asin(<paramref name="number"/>)) for every value of a that is within asin()'s range.
        /// </summary>
        /// <param name="number">The argument to process.</param>
        /// <returns>The arc sine of <paramref name="number"/> in radians.</returns>
		public static double asin(double number)
        {
            return Math.Asin(number);
        }

        public static double atan(double number)
        {
            return Math.Atan(number);
        }

        public static double atan2(double y, double x)
        {
            double rv = Math.Atan(y / x);
            if (x < 0)
            {
                return ((rv > 0) ? -Math.PI : Math.PI) + rv;
            }
            else return rv;
        }

        public static double cos(double number)
        {
            return Math.Cos(number);
        }

        public static double sin(double number)
        {
            return Math.Sin(number);
        }

        public static double tan(double number)
        {
            return Math.Tan(number);
        }

        #endregion

        #region cosh, sinh, tanh, acosh, asinh, atanh

        public static double cosh(double number)
        {
            return Math.Cosh(number);
        }

        public static double sinh(double number)
        {
            return Math.Sinh(number);
        }

        public static double tanh(double number)
        {
            return Math.Tanh(number);
        }

        public static double acosh(double number)
        {
            return Math.Log(number + Math.Sqrt(number * number - 1));
        }

        public static double asinh(double number)
        {
            return Math.Log(number + Math.Sqrt(number * number + 1));
        }

        public static double atanh(double number)
        {
            return Math.Log((1 + number) / (1 - number)) / 2;
        }

        #endregion

        #region exp, expm1, log, log10, log1p, pow, sqrt, hypot

        /// <summary>
        /// Returns <c>e</c> raised to the power of <paramref name="number"/>.
        /// </summary>
        public static double exp(double number)
        {
            return Math.Exp(number);
        }

        /// <summary>
        /// expm1() returns the equivalent to 'exp(arg) - 1' computed in a way that is accurate even
        /// if the value of arg is near zero, a case where 'exp (arg) - 1' would be inaccurate due to
        /// subtraction of two numbers that are nearly equal. 
        /// </summary>
        /// <param name="number">The argument to process </param>
        public static double expm1(double number)
        {
            return Math.Exp(number) - 1.0;   // TODO: implement exp(x)-1 for x near to zero
        }

        /// <summary>
        /// Returns the base-10 logarithm of <paramref name="number"/>.
        /// </summary>
        public static double log10(double number)
        {
            return Math.Log10(number);
        }

        public static double log(double num)
        {
            return Math.Log(num);
        }

        /// <summary>
        /// The body of the two-argument <c>log</c> (<see cref="StandardPhp7.log"/>, <see cref="StandardPhp8.log"/>):
        /// log(<paramref name="base"/>) <paramref name="num"/>, or <c>null</c> after PHP 7's warning if <paramref name="base"/> is not positive.
        /// </summary>
        internal static double? Log(Context ctx, double num, double @base)
        {
            if (@base <= 0) { ctx.ArgumentValueError(nameof(log), 2, nameof(@base), "must be greater than 0", "base must be greater than 0"); return null; }
            return Math.Log(num, @base);
        }

        /// <summary>
        /// log1p() returns log(1 + number) computed in a way that is accurate even when the value
        /// of number is close to zero. log()  might only return log(1) in this case due to lack of precision. 
        /// </summary>
        /// <param name="number">The argument to process </param>
        /// <returns></returns>
		public static double log1p(double number)
        {
            return Math.Log(number + 1.0);   // TODO: implement log(x+1) for x near to zero
        }

        /// <summary>
        /// Returns <paramref name="base"/> raised to the power of <paramref name="exponent"/>.
        /// </summary>
        public static PhpNumber pow(PhpNumber @base, PhpNumber exponent) => PhpNumber.Pow(@base, exponent);

        //public static PhpNumber pow(PhpNumber @base, PhpNumber exp)
        //{
        //    if (@base.IsLong && exp.IsLong && exp.Long >= 0)
        //    {
        //        // integer base, non-negative integer exp  //

        //        return pow(@base.Long, exp.Long);
        //    }

        //    double dexp = exp.ToDouble();
        //    double dbase = @base.ToDouble();

        //    if (dbase < 0)
        //    {
        //        // cannot rount to integer:
        //        if (Math.Ceiling(dexp) > dexp)
        //            return Double.NaN;

        //        double result = Math.Pow(-dbase, dexp);
        //        return (Math.IEEERemainder(Math.Abs(dexp), 2.0) < 1.0) ? result : -result;
        //    }

        //    if (dexp < 0)
        //        return 1 / Math.Pow(dbase, -dexp);
        //    else
        //        return Math.Pow(dbase, dexp);
        //}

        //private static PhpNumber pow(long lbase, long lexp)
        //{
        //    Debug.Assert(lexp >= 0);

        //    long l1 = 1, l2 = lbase;

        //    if (lexp == 0) // anything powered by 0 is 1
        //    {
        //        return PhpNumber.Create(1);
        //    }

        //    if (lbase == 0) // 0^(anything except 0) is 0
        //    {
        //        return PhpNumber.Create(0);
        //    }

        //    try
        //    {
        //        while (lexp >= 1)
        //        {
        //            if ((lexp & 1) != 0)
        //            {
        //                l1 *= l2;
        //                lexp--;
        //            }
        //            else
        //            {
        //                l2 *= l2;
        //                lexp /= 2;
        //            }
        //        }
        //    }
        //    catch (ArithmeticException)
        //    {
        //        return PhpNumber.Create((double)l1 * Math.Pow(l2, lexp));
        //    }

        //    // able to do it with longs
        //    return PhpNumber.Create(l1);
        //}

        public static double sqrt(double number)
        {
            return Math.Sqrt(number);
        }

        public static double hypot(double num1, double num2)
        {
            return Math.Sqrt(num1 * num1 + num2 * num2);
        }

        #endregion

        #region  ceil, floor, round, abs, fmod, max, min, intdiv, fdiv

        /// <summary>
        /// Returns the next highest integer value by rounding up <paramref name="number"/> if necessary.
        /// </summary>
        /// <param name="number">The value to round.</param>
        /// <returns><paramref name="number"/> rounded up to the next highest integer. The return value of ceil() is still of type <c>double</c> as the value range of double is usually bigger than that of integer.</returns>
        public static double ceil(double number)
        {
            return Math.Ceiling(number);
        }

        /// <summary>
        /// Returns the next lowest integer value by rounding down <paramref name="number"/> if necessary.
        /// </summary>
        /// <param name="number">The numeric value to round.</param>
        /// <returns><paramref name="number"/> rounded to the next lowest integer. The return value of floor() is still of type <c>double</c> because the value range of double is usually bigger than that of integer.</returns>
		public static double floor(double number)
        {
            return Math.Floor(number);
        }

        /// <summary>
        /// Rounds a float.
        /// </summary>
        /// <param name="num">The value to round.</param>
        /// <returns>The rounded value.</returns>
		public static double round(double num)
        {
            return RoundInternal(num, RoundMode.HalfUp);
        }

        /// <summary>
        /// Rounds a float.
        /// </summary>
        /// <param name="num">The value to round.</param>
        /// <param name="precision">The optional number of decimal digits to round to. Can be less than zero to ommit digits at the end. Default is <c>0</c>.</param>
        /// <returns>The rounded value.</returns>
        public static double round(double num, int precision /*= 0*/)
        {
            return Round(num, precision, RoundMode.HalfUp);
        }

        /// <summary>
        /// <c>$mode</c> parameter for <see cref="round(double,int,RoundMode)"/> function.
        /// </summary>
        public enum RoundMode : int
        {
            /// <summary>
            /// When a number is halfway between two others, it is rounded away from zero.
            /// </summary>
            HalfUp = 1,

            /// <summary>
            /// When a number is halfway between two others, it is rounded to the zero.
            /// </summary>
            HalfDown = 2,

            /// <summary>
            /// When a number is halfway between two others, it is rounded toward the nearest even number.
            /// </summary>
            HalfEven = 3,

            /// <summary>
            /// When a number is halfway between two others, it is rounded toward the nearest odd number.
            /// </summary>
            HalfOdd = 4,
        }

        public const int PHP_ROUND_HALF_UP = (int)RoundMode.HalfUp;
        public const int PHP_ROUND_HALF_DOWN = (int)RoundMode.HalfDown;
        public const int PHP_ROUND_HALF_EVEN = (int)RoundMode.HalfEven;
        public const int PHP_ROUND_HALF_ODD = (int)RoundMode.HalfOdd;

        #region Round Helpers

        /// <summary>
        /// Returns precise value of 10^<paramref name="power"/>.
        /// </summary>
        private static double Power10Value(int power)
        {
            switch (power)
            {
                case -15: return .000000000000001;
                case -14: return .00000000000001;
                case -13: return .0000000000001;
                case -12: return .000000000001;
                case -11: return .00000000001;
                case -10: return .0000000001;
                case -9: return .000000001;
                case -8: return .00000001;
                case -7: return .0000001;
                case -6: return .000001;
                case -5: return .00001;
                case -4: return .0001;
                case -3: return .001;
                case -2: return .01;
                case -1: return .1;
                case 0: return 1.0;
                case 1: return 10.0;
                case 2: return 100.0;
                case 3: return 1000.0;
                case 4: return 10000.0;
                case 5: return 100000.0;
                case 6: return 1000000.0;
                case 7: return 10000000.0;
                case 8: return 100000000.0;
                case 9: return 1000000000.0;
                case 10: return 10000000000.0;
                case 11: return 100000000000.0;
                case 12: return 1000000000000.0;
                case 13: return 10000000000000.0;
                case 14: return 100000000000000.0;
                case 15: return 1000000000000000.0;
                default: return Math.Pow(10.0, (double)power);
            }
        }

        private static double RoundInternal(double value, RoundMode mode)
        {
            double tmp_value;

            if (value >= 0.0)
            {
                tmp_value = Math.Floor(value + 0.5);
                if (mode != RoundMode.HalfUp)
                {
                    if ((mode == RoundMode.HalfDown && value == (-0.5 + tmp_value)) ||
                        (mode == RoundMode.HalfEven && value == (0.5 + 2 * Math.Floor(tmp_value * .5))) ||
                        (mode == RoundMode.HalfOdd && value == (0.5 + 2 * Math.Floor(tmp_value * .5) - 1.0)))
                    {
                        tmp_value = tmp_value - 1.0;
                    }
                }
            }
            else
            {
                tmp_value = Math.Ceiling(value - 0.5);
                if (mode != RoundMode.HalfUp)
                {
                    if ((mode == RoundMode.HalfDown && value == (0.5 + tmp_value)) ||
                        (mode == RoundMode.HalfEven && value == (-0.5 + 2 * Math.Ceiling(tmp_value * .5))) ||
                        (mode == RoundMode.HalfOdd && value == (-0.5 + 2 * Math.Ceiling(tmp_value * .5) + 1.0)))
                    {
                        tmp_value = tmp_value + 1.0;
                    }
                }
            }

            return tmp_value;
        }

        private static readonly double[] _Log10AbsValues = new[]
        {
            1e-8, 1e-7, 1e-6, 1e-5, 1e-4, 1e-3, 1e-2, 1e-1,
            1e0,  1e1,  1e2,  1e3,  1e4,  1e5,  1e6,  1e7,
            1e8,  1e9,  1e10, 1e11, 1e12, 1e13, 1e14, 1e15,
            1e16, 1e17, 1e18, 1e19, 1e20, 1e21, 1e22, 1e23
        };

        private static int _Log10Abs(double value)
        {
            value = Math.Abs(value);

            if (value < 1e-8 || value > 1e23)
            {
                return (int)Math.Floor(Math.Log10(value));
            }
            else
            {
                var values = _Log10AbsValues;

                /* Do a binary search with 5 steps */
                var result = 16;
                if (value < values[result])
                    result -= 8;
                else
                    result += 8;

                if (value < values[result])
                    result -= 4;
                else
                    result += 4;

                if (value < values[result])
                    result -= 2;
                else
                    result += 2;

                if (value < values[result])
                    result -= 1;
                else
                    result += 1;

                if (value < values[result])
                    result -= 1;

                result -= 8;

                //
                return result;
            }
        }

        #endregion

        /// <summary>
        /// Rounds a float.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="num">The value to round.</param>
        /// <param name="precision">The optional number of decimal digits to round to. Can be less than zero to ommit digits at the end. Default is <c>0</c>.</param>
        /// <param name="mode">One of PHP_ROUND_HALF_UP, PHP_ROUND_HALF_DOWN, PHP_ROUND_HALF_EVEN, or PHP_ROUND_HALF_ODD. Default is <c>PHP_ROUND_HALF_UP</c>.
        /// PHP 7 rounds half up with any other mode.</param>
        /// <returns>The rounded value.</returns>
        public static double round(Context ctx, double num, int precision = 0, RoundMode mode = RoundMode.HalfUp)
        {
            if (!IsValidRoundMode(mode)) ctx.ArgumentValueError(nameof(round), 3, nameof(mode), "must be a valid rounding mode (RoundingMode::*)", php7: null);
            return Round(num, precision, mode);
        }

        /// <summary>
        /// Whether <paramref name="mode"/> is a rounding mode of PHP 8.4, whose <c>RoundingMode</c> also has the modes 5 to 8 (not implemented here, they round half up).
        /// </summary>
        static bool IsValidRoundMode(RoundMode mode) => mode >= RoundMode.HalfUp && (int)mode <= 8;

        static double Round(double number, int precision, RoundMode mode)
        {
            if (Double.IsInfinity(number) || Double.IsNaN(number) || number == default(double))
                return number;

            if (precision == 0)
            {
                return RoundInternal(number, mode);
            }
            else
            {
                if (precision > 23 || precision < -23)
                    return number;

                //
                // Following code is taken from math.c to avoid incorrect .NET rounding
                //

                var precision_places = 14 - _Log10Abs(number);

                var f1 = Power10Value(precision);
                double tmp_value;

                /* If the decimal precision guaranteed by FP arithmetic is higher than
                   the requested places BUT is small enough to make sure a non-zero value
                   is returned, pre-round the result to the precision */
                if (precision_places > precision && precision_places - precision < 15)
                {
                    var f2 = Power10Value(precision_places);
                    tmp_value = number * f2;
                    /* preround the result (tmp_value will always be something * 1e14,
                       thus never larger than 1e15 here) */
                    tmp_value = RoundInternal(tmp_value, mode);
                    /* now correctly move the decimal point */
                    f2 = Power10Value(Math.Abs(precision - precision_places));
                    /* because places < precision_places */
                    tmp_value = tmp_value / f2;
                }
                else
                {
                    /* adjust the value */
                    tmp_value = number * f1;
                    /* This value is beyond our precision, so rounding it is pointless */
                    if (Math.Abs(tmp_value) >= 1e15)
                        return number;
                }

                /* round the temp value */
                tmp_value = RoundInternal(tmp_value, mode);

                /* see if it makes sense to use simple division to round the value */
                //if (precision < 23 && precision > -23)
                {
                    tmp_value = tmp_value / f1;
                }
                //else
                //{
                //    /* Simple division can't be used since that will cause wrong results.
                //       Instead, the number is converted to a string and back again using
                //       strtod(). strtod() will return the nearest possible FP value for
                //       that string. */

                //    /* 40 Bytes should be more than enough for this format string. The
                //       float won't be larger than 1e15 anyway. But just in case, use
                //       snprintf() and make sure the buffer is zero-terminated */
                //    char buf[40];
                //    snprintf(buf, 39, "%15fe%d", tmp_value, -places);
                //    buf[39] = '\0';
                //    tmp_value = zend_strtod(buf, NULL);
                //    /* couldn't convert to string and back */
                //    if (!zend_finite(tmp_value) || zend_isnan(tmp_value)) {
                //        tmp_value = value;
                //    }
                //}

                return tmp_value;
            }
        }

        /// <summary>
        /// Returns the absolute value of <paramref name="number"/>.
        /// </summary>
        /// <param name="number">The numeric value to process.</param>
        public static PhpNumber abs(PhpNumber number)
        {
            return number.IsLong
                ? abs(number.Long)
                : PhpNumber.Create(Math.Abs(number.Double));
        }

        public static double abs(double number)
        {
            return Math.Abs(number);
        }

        public static PhpNumber abs(long number)
        {
            if (number == long.MinValue)
                return PhpNumber.Create(-(double)number);
            else
                return PhpNumber.Create(Math.Abs(number));
        }

        /// <summary>
        /// Returns the floating point remainder (modulo) of the division of the arguments.
        /// </summary>
        /// <param name="x">The dividend.</param>
        /// <param name="y">The divisor.</param>
        /// <returns>The floating point remainder of <paramref name="x"/>/<paramref name="y"/>.</returns>
		public static double fmod(double x, double y)
        {
            y = Math.Abs(y);
            double rem = Math.IEEERemainder(Math.Abs(x), y);
            if (rem < 0) rem += y;
            return (x >= 0) ? rem : -rem;
        }

        /// <summary>
        /// Find highest value.
        /// </summary>
        public static PhpValue max(Context ctx, PhpArray value) => ExtremeOfArray(ctx, nameof(max), value ?? throw ExtremeTypeError(nameof(max)), true);

        /// <summary>
        /// Find lowest value.
        /// </summary>
        public static PhpValue min(Context ctx, PhpArray value) => ExtremeOfArray(ctx, nameof(min), value ?? throw ExtremeTypeError(nameof(min)), false);

        /// <summary>PHP 8 <c>TypeError</c> of <c>max()</c>/<c>min()</c> with a single <c>null</c> argument.</summary>
        static Exception ExtremeTypeError(string function) => PhpException.TypeErrorException(function + "(): Argument #1 ($value) must be of type array, null given");

        /// <summary>The highest or lowest value in the array argument of <c>max()</c>/<c>min()</c>; an empty array is PHP's value error.</summary>
        static PhpValue ExtremeOfArray(Context ctx, string function, PhpArray value, bool maximum)
        {
            if (value.Count == 0) { ctx.ArgumentValueError(function, 1, nameof(value), "must contain at least one element", "Array must contain at least one element"); return PhpValue.False; }

            return FindExtreme(ctx, value.Values, maximum);
        }

        /// <summary>
        /// Find highest value.
        /// </summary>
        public static long max(long a, long b) => Math.Max(a, b);

        /// <summary>
        /// Find lowest value.
        /// </summary>
        public static long min(long a, long b) => Math.Min(a, b);

        /// <summary>
        /// Find highest value.
        /// If the first and only parameter is an array, max() returns the highest value in that array. If at least two parameters are provided, max() returns the biggest of these values.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="args">An array containing the values or values separately.</param>
        /// <returns>max() returns the numerically highest of the parameter values. If multiple values can be considered of the same size, the one that is listed first will be returned.
        /// When max() is given multiple arrays, the longest array is returned. If all the arrays have the same length, max() will use lexicographic ordering to find the return value.
        /// When given a string it will be cast as an integer when comparing.</returns>
		public static PhpValue max(Context ctx, params PhpValue[] args) => GetExtreme(ctx, nameof(max), args, true);

        /// <summary>
        /// Find lowest value.
        /// If the first and only parameter is an array, min() returns the lowest value in that array. If at least two parameters are provided, min() returns the smallest of these values.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="args">An array containing the values or values separately.</param>
        /// <returns>min() returns the numerically lowest of the parameter values.</returns>
		public static PhpValue min(Context ctx, params PhpValue[] args) => GetExtreme(ctx, nameof(min), args, false);

        internal static PhpValue GetExtreme(Context ctx, string function, PhpValue[] numbers, bool maximum)
        {
            if (numbers.Length == 1)
            {
                var arr = numbers[0].AsArray();
                if (arr != null)
                {
                    return ExtremeOfArray(ctx, function, arr, maximum);
                }
            }

            //
            return FindExtreme(ctx, numbers, maximum);
        }

        internal static PhpValue FindExtreme(Context ctx, IEnumerable<PhpValue> array, bool maximum)
        {
            Debug.Assert(array != null);

            PhpValue ex;

            var enumerator = array.GetEnumerator();
            if (enumerator.MoveNext())
            {
                ex = enumerator.Current.GetValue();

                int fact = maximum ? 1 : -1;

                while (enumerator.MoveNext())
                {
                    if (ctx.LooseCompare(enumerator.Current, ex) * fact > 0)
                    {
                        ex = enumerator.Current.GetValue();
                    }
                }
            }
            else
            {
                ex = PhpValue.Null;
            }

            enumerator.Dispose();

            //
            return ex;
        }

        /// <summary>
        /// Returns the integer quotient of the <paramref name="dividend"/> of dividend by <paramref name="divisor"/>.
        /// </summary>
        /// <param name="dividend">Number to be divided.</param>
        /// <param name="divisor">Number which divides the <paramref name="dividend"/>.</param>
        public static long intdiv(long dividend, long divisor) => dividend / divisor;

        /// <summary>
        /// Perform floating-point division of <paramref name="dividend"/> / <paramref name="divisor"/> with IEEE-754 semantics for division by zero.
        /// </summary>
        public static double fdiv(double dividend, double divisor) => dividend / divisor; // does not throw, returns +INF, -INF

        #endregion
    }
}
