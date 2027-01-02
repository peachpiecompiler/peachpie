#nullable enable

using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core.Reflection;

namespace Pchp.Core
{
    /// <summary>
    /// The PHP conversions of values, one body for each conversion.
    /// </summary>
    /// <remarks>
    /// Methods are named by a regular rule, so a resolver can find them by name prefix and return type:
    /// <list type="bullet">
    /// <item><c>CastTo{Target}(source [, Context])</c>: PHP cast semantics, as in <c>(int)$x</c>. Never throws <c>TypeError</c> for scalars.
    /// Only conversions that cannot be an operator (they need <see cref="Context"/>, or the target is <see cref="object"/>) are here;
    /// the other casts are the <c>explicit</c> operators on the runtime types, which forward to the <c>CastTo*</c> bodies below.</item>
    /// <item><c>CoerceTo{Target}(source [, Context])</c>: PHP coercive mode (typed parameters and return values without <c>strict_types</c>).
    /// Well-formed values convert, everything else throws <c>TypeError</c>.</item>
    /// <item><c>StrictTo{Target}(source)</c>: PHP <c>declare(strict_types=1)</c>. The exact type only, <c>int</c> widens to <c>float</c>.
    /// Otherwise <c>TypeError</c>.</item>
    /// </list>
    /// <c>{Target}</c> is the CLR name of the return type (<c>Long</c>, <c>Double</c>, <c>Boolean</c>, <c>String</c>, <c>PhpString</c>, <c>PhpArray</c>, <c>Object</c>).
    /// A <c>null</c> source is never accepted by <c>CoerceTo*</c> / <c>StrictTo*</c>; nullable targets check for <c>null</c> before calling them.
    /// </remarks>
    public static class Conversions
    {
        #region Numeric strings (PHP 8 rules)

        /// <summary>
        /// How much of a string is a number.
        /// </summary>
        public enum NumericStringKind
        {
            /// <summary>The string does not start with a number.</summary>
            None = 0,
            /// <summary>The string starts with a number followed by other characters (<c>"42abc"</c>).</summary>
            Leading = 1,
            /// <summary>The whole string is a number, optionally surrounded by whitespace (<c>" 42 "</c>).</summary>
            Whole = 2,
        }

        static bool IsNumericWhitespace(char c) => c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '\v' || c == '\f';

        static bool IsDigit(char c) => c >= '0' && c <= '9';

        /// <summary>
        /// Parses a numeric string by the rules of PHP 8 (<c>is_numeric_string</c>):
        /// leading and trailing whitespace, optional sign, decimal digits, optional fraction and exponent; no hexadecimal, no <c>INF</c>.
        /// </summary>
        /// <param name="s">The string.</param>
        /// <param name="isDouble">Whether the number is a float (has a fraction, an exponent, or does not fit into <see cref="long"/>).</param>
        /// <param name="l">The value when <paramref name="isDouble"/> is <c>false</c>.</param>
        /// <param name="d">The value as a float (always set).</param>
        public static NumericStringKind ParseNumericString(ReadOnlySpan<char> s, out bool isDouble, out long l, out double d)
        {
            int i = 0, n = s.Length;

            while (i < n && IsNumericWhitespace(s[i])) i++;

            int start = i;
            if (i < n && (s[i] == '+' || s[i] == '-')) i++;

            int intStart = i;
            while (i < n && IsDigit(s[i])) i++;
            int intDigits = i - intStart;

            isDouble = false;

            if (i < n && s[i] == '.')
            {
                int j = i + 1;
                while (j < n && IsDigit(s[j])) j++;
                if (intDigits != 0 || j > i + 1)
                {
                    isDouble = true;
                    i = j;
                }
            }
            else if (intDigits == 0)
            {
                i = start; // no digits
            }

            if (i == start || (intDigits == 0 && !isDouble))
            {
                isDouble = false;
                l = 0;
                d = 0.0;
                return NumericStringKind.None;
            }

            // exponent
            if (i < n && (s[i] == 'e' || s[i] == 'E'))
            {
                int j = i + 1;
                if (j < n && (s[j] == '+' || s[j] == '-')) j++;
                int k = j;
                while (k < n && IsDigit(s[k])) k++;
                if (k > j)
                {
                    isDouble = true;
                    i = k;
                }
            }

            var number = s.Slice(start, i - start);
            l = 0;

            while (i < n && IsNumericWhitespace(s[i])) i++;

            if (!isDouble)
            {
                if (long.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out l))
                {
                    d = l;
                }
                else
                {
                    isDouble = true; // integer overflow
                }
            }

            if (isDouble)
            {
                // overflow gives +-Infinity
                d = double.Parse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture);
                l = 0;
            }
            else
            {
                d = l; // "-0" as an integer string is 0
            }

            return i == n ? NumericStringKind.Whole : NumericStringKind.Leading;
        }

        #endregion

        #region Cast (explicit) bodies

        const double TwoPow63 = 9223372036854775808.0;
        const double TwoPow64 = 18446744073709551616.0;

        /// <summary>
        /// <c>(int)$float</c>: truncates; out of range values wrap around (modular arithmetic), NaN and infinity give <c>0</c>.
        /// </summary>
        public static long CastToLong(double value)
        {
            if (value >= -TwoPow63 && value < TwoPow63)
            {
                return (long)value;
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return 0;
            }

            var dmod = value % TwoPow64; // fmod
            if (dmod < 0)
            {
                dmod += TwoPow64;
            }

            if (dmod >= TwoPow63)
            {
                dmod -= TwoPow64;
            }

            return (long)dmod;
        }

        /// <summary>
        /// Float to int as used for numeric strings: saturates out of range values, NaN and infinity give <c>0</c>.
        /// </summary>
        static long DoubleToLongSaturating(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return 0;
            if (value >= TwoPow63) return long.MaxValue;
            if (value < -TwoPow63) return long.MinValue;
            return (long)value;
        }

        /// <summary>
        /// <c>(int)$string</c>: the leading number of the string, <c>0</c> if there is none.
        /// </summary>
        public static long CastToLong(string? value)
        {
            if (value == null) return 0;
            var kind = ParseNumericString(value.AsSpan(), out var isDouble, out var l, out var d);
            return kind == NumericStringKind.None ? 0 : isDouble ? DoubleToLongSaturating(d) : l;
        }

        /// <summary>
        /// <c>(float)$string</c>: the leading number of the string, <c>0.0</c> if there is none.
        /// </summary>
        public static double CastToDouble(string? value)
        {
            if (value == null) return 0.0;
            var kind = ParseNumericString(value.AsSpan(), out var isDouble, out var l, out var d);
            if (kind == NumericStringKind.None) return 0.0;
            if (!isDouble && l == 0 && value.AsSpan().TrimStart().StartsWith("-".AsSpan())) return -0.0; // as strtod()
            return d;
        }

        /// <summary>
        /// <c>(bool)$string</c>.
        /// </summary>
        public static bool CastToBoolean(string? value) => !string.IsNullOrEmpty(value) && value != "0";

        /// <summary>
        /// <c>(string)$float</c>, using the PHP default <c>precision</c> of 14 significant digits.
        /// <c>var_dump</c>, <c>var_export</c>, <c>serialize</c> use <c>serialize_precision</c> (<c>FormatDouble(value, -1)</c>) instead.
        /// </summary>
        public static string CastToString(double value) => FormatDouble(value, 14);

        /// <summary>
        /// Formats a float as PHP does with the given number of significant digits (<c>zend_gcvt</c>),
        /// or with the shortest representation that round-trips when <paramref name="precision"/> is <c>-1</c> (<c>serialize_precision</c>).
        /// </summary>
        public static string FormatDouble(double value, int precision)
        {
            if (double.IsNaN(value)) return "NAN";
            if (double.IsPositiveInfinity(value)) return "INF";
            if (double.IsNegativeInfinity(value)) return "-INF";
            if (value == 0.0) return double.IsNegative(value) ? "-0" : "0";

            // significant digits and decimal exponent
            var abs = Math.Abs(value);
            string e;
            if (precision > 0)
            {
                e = abs.ToString("E" + (precision - 1).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            }
            else
            {
                // shortest round-trip digits
                e = ToExponential(abs.ToString("R", CultureInfo.InvariantCulture));
                precision = 17;
            }

            int epos = e.IndexOf('E');
            var digits = e.Substring(0, epos).Replace(".", "").TrimEnd('0');
            if (digits.Length == 0) digits = "0";
            int exp = int.Parse(e.Substring(epos + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

            var sb = new System.Text.StringBuilder(32);
            if (value < 0) sb.Append('-');

            if (exp < -4 || exp >= precision)
            {
                sb.Append(digits[0]);
                sb.Append('.');
                sb.Append(digits.Length > 1 ? digits.Substring(1) : "0");
                sb.Append('E');
                sb.Append(exp < 0 ? '-' : '+');
                sb.Append(Math.Abs(exp).ToString(CultureInfo.InvariantCulture));
            }
            else if (exp < 0)
            {
                sb.Append("0.");
                sb.Append('0', -exp - 1);
                sb.Append(digits);
            }
            else if (digits.Length <= exp + 1)
            {
                sb.Append(digits);
                sb.Append('0', exp + 1 - digits.Length);
            }
            else
            {
                sb.Append(digits, 0, exp + 1);
                sb.Append('.');
                sb.Append(digits, exp + 1, digits.Length - exp - 1);
            }

            return sb.ToString();
        }

        /// <summary>Normalizes a round-trip number string ("123.45", "1E-05") to "d.dddE+x".</summary>
        static string ToExponential(string r)
        {
            int epos = r.IndexOfAny(new[] { 'E', 'e' });
            int exp = epos >= 0 ? int.Parse(r.Substring(epos + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0;
            var mant = epos >= 0 ? r.Substring(0, epos) : r;
            int dot = mant.IndexOf('.');
            var intPart = dot >= 0 ? mant.Substring(0, dot) : mant;
            var frac = dot >= 0 ? mant.Substring(dot + 1) : "";
            var all = (intPart + frac).TrimStart('0');
            // position of the decimal point relative to the first significant digit
            int lead = (intPart + frac).Length - all.Length; // leading zeros
            exp += intPart.Length - 1 - lead;
            all = all.TrimEnd('0');
            if (all.Length == 0) all = "0";
            return all.Substring(0, 1) + "." + (all.Length > 1 ? all.Substring(1) : "0") + "E" + (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// <c>(string)$object</c>: <c>__toString()</c>, or <c>Error</c> when the PHP class does not have it.
        /// A plain CLR object (not a PHP class) converts with <see cref="object.ToString"/>, as before.
        /// </summary>
        public static string CastToString(object obj)
        {
            if (obj is IPhpConvertible conv)
            {
                return conv.ToString();
            }

            if (HasToString(obj.GetType()))
            {
                return obj.ToString()!;
            }

            throw PhpException.ErrorException(Resources.ErrResources.object_could_not_be_converted, PhpVariable.GetClassName(obj), PhpVariable.TypeNameString);
        }

        static readonly ConcurrentDictionary<Type, bool> s_hasToString = new ConcurrentDictionary<Type, bool>();

        /// <summary>
        /// Whether instances of the type can be converted to string:
        /// the PHP class has <c>__toString()</c>, the CLR type overrides <see cref="object.ToString"/>,
        /// or the type is a plain CLR type (not a PHP class), which converts with <see cref="object.ToString"/> as it always did.
        /// </summary>
        static bool HasToString(Type t) => s_hasToString.GetOrAdd(t, type =>
        {
            var phpt = type.GetPhpTypeInfo();
            return
                !phpt.IsPhpType ||
                phpt.RuntimeMethods[TypeMethods.MagicMethods.__tostring] != null ||
                type.GetMethod(nameof(ToString), Type.EmptyTypes)?.DeclaringType != typeof(object);
        });

        /// <summary>
        /// Whether the object can be converted to string without an error:
        /// a PHP class with <c>__toString()</c>, or any plain CLR object.
        /// </summary>
        public static bool CanConvertToString(object obj) => obj is IPhpConvertible || HasToString(obj.GetType());

        /// <summary>
        /// <c>(string)$value</c>. Byte strings are decoded with <see cref="Context.StringEncoding"/>.
        /// </summary>
        public static string CastToString(PhpValue value, Context ctx) => value.ToString(ctx);

        /// <summary>
        /// <c>(object)$value</c>. Non-objects are wrapped in <see cref="stdClass"/>.
        /// </summary>
        public static object CastToObject(PhpValue value) => value.ToClass();

        /// <summary><c>(string)$int</c>.</summary>
        public static string CastToString(long value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary><c>(string)$bool</c>: <c>"1"</c> or <c>""</c>.</summary>
        public static string CastToString(bool value) => value ? "1" : string.Empty;

        /// <summary><c>(string)</c> of a PHP string; byte strings are decoded with <see cref="Context.StringEncoding"/>.</summary>
        public static string CastToString(PhpString value, Context ctx) => value.ToString(ctx);

        /// <summary><c>(bool)$int</c>.</summary>
        public static bool CastToBoolean(long value) => value != 0;

        /// <summary><c>(bool)$float</c>; <c>NAN</c> is <c>true</c>.</summary>
        public static bool CastToBoolean(double value) => value != 0.0;

        /// <summary><c>(string)$value</c> keeping a byte string as it is.</summary>
        public static PhpString CastToPhpString(PhpValue value, Context ctx) => Convert.ToPhpString(value, ctx);

        /// <summary>
        /// A class instance (or <c>null</c>) as a <see cref="PhpValue"/>.
        /// </summary>
        public static PhpValue CastToPhpValue(object? value) => value != null ? PhpValue.FromClass(value) : PhpValue.Null;

        #endregion

        #region Coercive mode

        static Exception TypeError(string expected, PhpValue given) =>
            PhpException.TypeErrorException(string.Format("must be of type {0}, {1} given", expected, ValueName(given)));

        static Exception TypeError(string expected, string given) =>
            PhpException.TypeErrorException(string.Format("must be of type {0}, {1} given", expected, given));

        /// <summary>
        /// The value as PHP 8.3+ names it in a <c>TypeError</c> (<c>zend_zval_value_name</c>):
        /// <c>true</c> or <c>false</c> for a boolean, the class name of an object, <c>resource</c> for any resource, otherwise the type.
        /// </summary>
        internal static string ValueName(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Boolean => value.Boolean ? "true" : "false",
            PhpTypeCode.Object when value.Object is PhpResource => PhpResource.PhpTypeName,
            PhpTypeCode.Alias => ValueName(value.Alias.Value),
            _ => PhpVariable.GetDebugType(value),
        };

        /// <summary>
        /// Coercive float to int without the PHP 8.1 deprecation: the value must be finite and in range; a fractional part is truncated.
        /// For callers that only try the conversion, and for C# code (<see cref="StrictConvert"/>).
        /// </summary>
        internal static bool TryCoerceToLong(double value, out long result)
        {
            if (value >= -TwoPow63 && value < TwoPow63)
            {
                result = (long)value;
                return true;
            }

            result = 0;
            return false;
        }

        /// <summary>
        /// Coercive float to int: the value must be finite and in range; a fractional part is truncated
        /// and raises <c>E_DEPRECATED</c> at language level 8.1+ (<c>zend_parse_arg_long_weak</c>); without <paramref name="ctx"/> it is silent.
        /// </summary>
        public static bool TryCoerceToLong(double value, Context ctx, out long result)
        {
            if (value >= -TwoPow63 && value < TwoPow63)
            {
                var l = (long)value; // a local, not the out parameter: the comparison must not read it back from memory
                result = l;
                if (l == value || ctx == null)
                {
                    return true;
                }

                DeprecatedFloatToLong(ctx, value);
                return true;
            }

            result = 0;
            return false;
        }

        /// <summary><c>E_DEPRECATED</c> "Implicit conversion from float 1.5 to int loses precision" (<c>zend_incompatible_double_to_long_error</c>).</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void DeprecatedFloatToLong(Context ctx, double value)
        {
            if (ctx.RaisesFloatToLongDeprecation())
            {
                Deprecated(ctx, "Implicit conversion from float " + FormatDouble(value, -1) + " to int loses precision");
            }
        }

        /// <summary><c>E_DEPRECATED</c> "Implicit conversion from float-string "1.5" to int loses precision" (<c>zend_incompatible_string_to_long_error</c>).</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void DeprecatedFloatStringToLong(Context ctx, string value)
        {
            if (ctx.RaisesFloatToLongDeprecation())
            {
                Deprecated(ctx, "Implicit conversion from float-string \"" + value + "\" to int loses precision");
            }
        }

        static void Deprecated(Context ctx, string message) => PhpException.TriggerError(ctx, PhpError.E_DEPRECATED, message);

        /// <summary>
        /// Whether PHP 7 raises "A non well formed numeric value encountered" for an accepted numeric string:
        /// a leading-numeric string, or a whole one with trailing whitespace (PHP 7 allows leading whitespace only; <c>is_numeric_string_ex</c>, <c>allow_errors == -1</c>).
        /// </summary>
        static bool IsNotWellFormed(NumericStringKind kind, string value) =>
            kind == NumericStringKind.Leading || IsNumericWhitespace(value[value.Length - 1]); // a whole numeric string is not empty

        /// <summary>PHP 7 <c>E_NOTICE</c> "A non well formed numeric value encountered" (<c>zend_error(E_NOTICE, ...)</c> in <c>_is_numeric_string_ex</c>).</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void NoticeNotWellFormed(Context ctx) => PhpException.TriggerError(ctx, PhpError.E_NOTICE, "A non well formed numeric value encountered");

        /// <summary>
        /// Coercive string to int without the PHP 8.1 deprecation: the whole string must be numeric (surrounding whitespace allowed).
        /// </summary>
        internal static bool TryCoerceToLong(string value, out long result) => TryCoerceToLong(value, php7: false, null, out result);

        /// <summary>
        /// Coercive string to int: the whole string must be numeric (surrounding whitespace allowed);
        /// a float-string with a fractional part raises <c>E_DEPRECATED</c> at language level 8.1+.
        /// </summary>
        public static bool TryCoerceToLong(string value, Context ctx, out long result) => TryCoerceToLong(value, php7: false, ctx, out result);

        /// <summary>
        /// Coercive string to int. PHP 8: the whole string must be numeric (surrounding whitespace allowed).
        /// PHP 7 (<paramref name="php7"/>): a leading-numeric string (<c>"42abc"</c>, <c>"42 "</c>) is accepted too; with <paramref name="ctx"/>
        /// it raises <c>E_NOTICE</c> "A non well formed numeric value encountered" (also when the value is then out of range, as PHP 7).
        /// With <paramref name="ctx"/>, a float-string with a fractional part raises the PHP 8.1 deprecation (by the language level of <paramref name="ctx"/>). Without it the conversion is silent.
        /// </summary>
        static bool TryCoerceToLong(string value, bool php7, Context? ctx, out long result)
        {
            var kind = ParseNumericString(value.AsSpan(), out var isDouble, out var l, out var d);
            if (kind == NumericStringKind.Whole || (php7 && kind == NumericStringKind.Leading))
            {
                if (php7 && ctx != null && IsNotWellFormed(kind, value))
                {
                    NoticeNotWellFormed(ctx); // before the range check, as PHP 7 (the notice comes from parsing)
                }

                if (!isDouble)
                {
                    result = l;
                    return true;
                }

                if (TryCoerceToLong(d, out result))
                {
                    if (ctx != null && result != d)
                    {
                        DeprecatedFloatStringToLong(ctx, value);
                    }
                    return true;
                }

                return false;
            }

            result = 0;
            return false;
        }

        /// <summary>
        /// Coercive string to float: the whole string must be numeric (surrounding whitespace allowed).
        /// </summary>
        public static bool TryCoerceToDouble(string value, out double result) => TryCoerceToDouble(value, php7: false, null, out result);

        /// <summary>
        /// Coercive string to float. PHP 8: the whole string must be numeric; PHP 7 (<paramref name="php7"/>): a leading-numeric string is accepted too,
        /// with <paramref name="ctx"/> it raises <c>E_NOTICE</c> "A non well formed numeric value encountered".
        /// </summary>
        static bool TryCoerceToDouble(string value, bool php7, Context? ctx, out double result)
        {
            var kind = ParseNumericString(value.AsSpan(), out _, out _, out result);
            if (kind == NumericStringKind.Whole || (php7 && kind == NumericStringKind.Leading))
            {
                if (php7 && ctx != null && IsNotWellFormed(kind, value))
                {
                    NoticeNotWellFormed(ctx);
                }

                return true;
            }

            result = 0.0;
            return false;
        }

        /// <summary>Coercive conversion to <c>int</c> without the PHP 8.1 deprecation; <c>false</c> instead of <c>TypeError</c>.</summary>
        internal static bool TryCoerceToLong(PhpValue value, out long result) => TryCoerceToLong(value, php7: false, null, out result);

        /// <summary>
        /// Coercive conversion to <c>int</c>; <c>false</c> instead of <c>TypeError</c>.
        /// A fractional float or float-string raises <c>E_DEPRECATED</c> at language level 8.1+ (when the conversion succeeds).
        /// </summary>
        [PhpLanguageVersion("8.0", null)]
        public static bool TryCoerceToLong(PhpValue value, Context ctx, out long result) => TryCoerceToLong(value, php7: false, ctx, out result);

        /// <summary>Coercive conversion to <c>int</c> by the PHP 7 numeric-string rules (a leading-numeric string raises <c>E_NOTICE</c>); <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToLong_Php7(PhpValue value, Context ctx, out long result) => TryCoerceToLong(value, php7: true, ctx, out result);

        static bool TryCoerceToLong(PhpValue value, bool php7, Context? ctx, out long result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long: result = value.Long; return true;
                case PhpTypeCode.Boolean: result = value.Boolean ? 1L : 0L; return true;
                case PhpTypeCode.Double: return TryCoerceToLong(value.Double, ctx, out result);
                case PhpTypeCode.String: return TryCoerceToLong(value.String, php7, ctx, out result);
                case PhpTypeCode.MutableString: return TryCoerceToLong(value.MutableStringBlob.ToString(), php7, ctx, out result);
                case PhpTypeCode.Alias: return TryCoerceToLong(value.Alias.Value, php7, ctx, out result);
                default: result = 0; return false;
            }
        }

        /// <summary>Coercive conversion to <c>float</c>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion("8.0", null)]
        public static bool TryCoerceToDouble(PhpValue value, out double result) => TryCoerceToDouble(value, php7: false, null, out result);

        /// <summary>Coercive conversion to <c>float</c> by the PHP 7 numeric-string rules (a leading-numeric string raises <c>E_NOTICE</c>); <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToDouble_Php7(PhpValue value, Context ctx, out double result) => TryCoerceToDouble(value, php7: true, ctx, out result);

        static bool TryCoerceToDouble(PhpValue value, bool php7, Context? ctx, out double result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Double: result = value.Double; return true;
                case PhpTypeCode.Long: result = value.Long; return true;
                case PhpTypeCode.Boolean: result = value.Boolean ? 1.0 : 0.0; return true;
                case PhpTypeCode.String: return TryCoerceToDouble(value.String, php7, ctx, out result);
                case PhpTypeCode.MutableString: return TryCoerceToDouble(value.MutableStringBlob.ToString(), php7, ctx, out result);
                case PhpTypeCode.Alias: return TryCoerceToDouble(value.Alias.Value, php7, ctx, out result);
                default: result = 0.0; return false;
            }
        }

        /// <summary>Coercive conversion to <c>bool</c>, scalars only; <c>false</c> instead of <c>TypeError</c>.</summary>
        public static bool TryCoerceToBoolean(PhpValue value, out bool result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Boolean: result = value.Boolean; return true;
                case PhpTypeCode.Long: result = value.Long != 0; return true;
                case PhpTypeCode.Double: result = value.Double != 0.0; return true;
                case PhpTypeCode.String: result = CastToBoolean(value.String); return true;
                case PhpTypeCode.MutableString: result = value.MutableStringBlob.ToBoolean(); return true;
                case PhpTypeCode.Alias: return TryCoerceToBoolean(value.Alias.Value, out result);
                default: result = false; return false;
            }
        }

        /// <summary>
        /// Coercive conversion to <c>int|float</c>: a numeric string gives <c>int</c> or <c>float</c> by its form (<c>"1.5"</c>, <c>"1e3"</c> are floats);
        /// other values try <c>int</c>, then <c>float</c>.
        /// </summary>
        public static bool TryCoerceToPhpNumber(PhpValue value, out PhpNumber result)
        {
            string? s = value.TypeCode switch
            {
                PhpTypeCode.String => value.String,
                PhpTypeCode.MutableString => value.MutableStringBlob.ToString(),
                _ => null,
            };

            if (value.TypeCode == PhpTypeCode.Long)
            {
                result = PhpNumber.Create(value.Long);
                return true;
            }
            else if (value.TypeCode == PhpTypeCode.Double)
            {
                result = PhpNumber.Create(value.Double);
                return true;
            }
            else if (s != null)
            {
                if (ParseNumericString(s.AsSpan(), out var isDouble, out var l, out var d) == NumericStringKind.Whole)
                {
                    result = isDouble ? PhpNumber.Create(d) : PhpNumber.Create(l);
                    return true;
                }
            }
            else if (value.TypeCode == PhpTypeCode.Alias)
            {
                return TryCoerceToPhpNumber(value.Alias.Value, out result);
            }
            else if (TryCoerceToLong(value, out var l))
            {
                result = PhpNumber.Create(l);
                return true;
            }
            else if (TryCoerceToDouble(value, out var d))
            {
                result = PhpNumber.Create(d);
                return true;
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Coercive float to int: the value must be finite and in range; a fractional part is truncated
        /// and raises <c>E_DEPRECATED</c> at language level 8.1+.
        /// </summary>
        public static long CoerceToLong(double value, Context ctx) => TryCoerceToLong(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameFloat);

        /// <summary>
        /// Coercive conversion of <c>int|float</c> to int, as <see cref="CoerceToLong(double, Context)"/> for a float.
        /// </summary>
        public static long CoerceToLong(PhpNumber value, Context ctx) => value.IsLong ? value.Long : CoerceToLong(value.Double, ctx);

        /// <summary>
        /// Coercive string to int without the PHP 8.1 deprecation (C# callers).
        /// </summary>
        internal static long CoerceToLong(string value) => TryCoerceToLong(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameString);

        /// <summary>
        /// Coercive string to int: the whole string must be numeric (surrounding whitespace allowed);
        /// a fractional float-string raises <c>E_DEPRECATED</c> at language level 8.1+.
        /// </summary>
        [PhpLanguageVersion("8.0", null)]
        public static long CoerceToLong(string value, Context ctx) => TryCoerceToLong(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameString);

        /// <summary>
        /// Coercive string to int by the PHP 7 rules: a leading-numeric string is accepted too.
        /// </summary>
        [PhpLanguageVersion(null, "7.4")]
        public static long CoerceToLong_Php7(string value, Context ctx) => TryCoerceToLong(value, php7: true, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameString);

        /// <summary>
        /// Coercive string to float: the whole string must be numeric (surrounding whitespace allowed).
        /// </summary>
        [PhpLanguageVersion("8.0", null)]
        public static double CoerceToDouble(string value) => TryCoerceToDouble(value, php7: false, null, out var result) ? result : throw TypeError(PhpVariable.TypeNameFloat, PhpVariable.TypeNameString);

        /// <summary>
        /// Coercive string to float by the PHP 7 rules: a leading-numeric string is accepted too.
        /// </summary>
        [PhpLanguageVersion(null, "7.4")]
        public static double CoerceToDouble_Php7(string value, Context ctx) => TryCoerceToDouble(value, php7: true, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameFloat, PhpVariable.TypeNameString);

        /// <summary>Coercive string to <c>int</c> by the PHP 7 numeric-string rules (<see cref="CoerceToLong_Php7(string, Context)"/>); <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToLong_Php7(string value, Context ctx, out long result) => TryCoerceToLong(value, php7: true, ctx, out result);

        /// <summary>Coercive string to <c>float</c> by the PHP 7 numeric-string rules (<see cref="CoerceToDouble_Php7(string, Context)"/>); <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToDouble_Php7(string value, Context ctx, out double result) => TryCoerceToDouble(value, php7: true, ctx, out result);

        /// <summary>
        /// Coercive conversion to <c>int|float</c> (<see cref="TryCoerceToPhpNumber(PhpValue, out PhpNumber)"/>).
        /// </summary>
        public static PhpNumber CoerceToPhpNumber(PhpValue value) => TryCoerceToPhpNumber(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt + "|" + PhpVariable.TypeNameFloat, value);

        /// <summary>
        /// <c>strict_types</c> conversion to <c>int|float</c>: integers and floats only.
        /// </summary>
        public static PhpNumber StrictToPhpNumber(PhpValue value) => TryStrictToPhpNumber(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt + "|" + PhpVariable.TypeNameFloat, value);

        /// <summary>
        /// <c>strict_types</c> conversion to <c>int|float</c> (<see cref="StrictToPhpNumber(PhpValue)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryStrictToPhpNumber(PhpValue value, out PhpNumber result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long: result = PhpNumber.Create(value.Long); return true;
                case PhpTypeCode.Double: result = PhpNumber.Create(value.Double); return true;
                case PhpTypeCode.Alias: return TryStrictToPhpNumber(value.Alias.Value, out result);
                default: result = default; return false;
            }
        }

        /// <summary>Coercive string to bool (same as the cast).</summary>
        public static bool CoerceToBoolean(string value) => CastToBoolean(value);

        /// <summary>Coercive int to bool (same as the cast).</summary>
        public static bool CoerceToBoolean(long value) => value != 0;

        /// <summary>Coercive float to bool (same as the cast).</summary>
        public static bool CoerceToBoolean(double value) => value != 0.0;

        /// <summary>Coercive int to string (same as the cast).</summary>
        public static string CoerceToString(long value) => CastToString(value);

        /// <summary>Coercive float to string (same as the cast).</summary>
        public static string CoerceToString(double value) => CastToString(value);

        /// <summary>Coercive bool to string (same as the cast).</summary>
        public static string CoerceToString(bool value) => CastToString(value);

        /// <summary>
        /// Coercive conversion to <c>int</c> without the PHP 8.1 deprecation (C# callers).
        /// </summary>
        internal static long CoerceToLong(PhpValue value) => TryCoerceToLong(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, value);

        /// <summary>
        /// Coercive conversion to <c>int</c>; a fractional float or float-string raises <c>E_DEPRECATED</c> at language level 8.1+.
        /// </summary>
        [PhpLanguageVersion("8.0", null)]
        public static long CoerceToLong(PhpValue value, Context ctx) => TryCoerceToLong(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, value);

        /// <summary>
        /// Coercive conversion to <c>int</c> by the PHP 7 numeric-string rules.
        /// </summary>
        [PhpLanguageVersion(null, "7.4")]
        public static long CoerceToLong_Php7(PhpValue value, Context ctx) => TryCoerceToLong_Php7(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameInt, value);

        /// <summary>
        /// Coercive conversion to <c>float</c>.
        /// </summary>
        [PhpLanguageVersion("8.0", null)]
        public static double CoerceToDouble(PhpValue value) => TryCoerceToDouble(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameFloat, value);

        /// <summary>
        /// Coercive conversion to <c>float</c> by the PHP 7 numeric-string rules.
        /// </summary>
        [PhpLanguageVersion(null, "7.4")]
        public static double CoerceToDouble_Php7(PhpValue value, Context ctx) => TryCoerceToDouble_Php7(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameFloat, value);

        /// <summary>
        /// Coercive conversion to <c>bool</c>. Scalars only.
        /// </summary>
        public static bool CoerceToBoolean(PhpValue value) => TryCoerceToBoolean(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameBool, value);

        /// <summary>
        /// Coercive conversion to <c>string</c>; <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToString(PhpValue value, Context ctx, out string result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.String: result = value.String; return true;
                case PhpTypeCode.MutableString: result = value.MutableStringBlob.ToString(ctx.StringEncoding); return true;
                case PhpTypeCode.Long: result = CastToString(value.Long); return true;
                case PhpTypeCode.Double: result = CastToString(value.Double); return true;
                case PhpTypeCode.Boolean: result = CastToString(value.Boolean); return true;
                case PhpTypeCode.Object when value.Object is not PhpResource && CanConvertToString(value.Object): result = CastToString(value.Object); return true;
                case PhpTypeCode.Alias: return TryCoerceToString(value.Alias.Value, ctx, out result);
                default: result = string.Empty; return false;
            }
        }

        /// <summary>
        /// Coercive conversion to <c>string</c>. Scalars and objects with <c>__toString()</c>.
        /// </summary>
        public static string CoerceToString(PhpValue value, Context ctx) => TryCoerceToString(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameString, value);

        /// <summary>
        /// Coercive conversion to a PHP string; keeps a byte string as it is.
        /// </summary>
        public static PhpString CoerceToPhpString(PhpValue value, Context ctx) => TryCoerceToPhpString(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameString, value);

        /// <summary>
        /// Coercive conversion to a PHP string (<see cref="CoerceToPhpString(PhpValue, Context)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToPhpString(PhpValue value, Context ctx, out PhpString result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.MutableString: result = value.MutableString; return true;
                case PhpTypeCode.Alias: return TryCoerceToPhpString(value.Alias.Value, ctx, out result);
                default:
                    var ok = TryCoerceToString(value, ctx, out var str);
                    result = ok ? new PhpString(str) : default;
                    return ok;
            }
        }

        /// <summary>
        /// Coercive conversion to <c>array</c>: arrays only.
        /// </summary>
        public static PhpArray CoerceToPhpArray(PhpValue value) => TryCoerceToPhpArray(value, out var result) ? result : throw TypeError(PhpArray.PhpTypeName, value);

        /// <summary>
        /// Coercive conversion to <c>array</c> (<see cref="CoerceToPhpArray(PhpValue)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToPhpArray(PhpValue value, out PhpArray result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.PhpArray: result = value.Array; return true;
                case PhpTypeCode.Alias: return TryCoerceToPhpArray(value.Alias.Value, out result);
                default: result = null!; return false;
            }
        }

        /// <summary>
        /// Coercive conversion to <c>object</c>: objects only (not resources).
        /// </summary>
        public static object CoerceToObject(PhpValue value) => TryCoerceToObject(value, out var result) ? result : throw TypeError(PhpVariable.TypeNameObject, value);

        /// <summary>
        /// Coercive conversion to <c>object</c> (<see cref="CoerceToObject(PhpValue)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToObject(PhpValue value, out object result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Object when value.Object is not PhpResource: result = value.Object; return true;
                case PhpTypeCode.Alias: return TryCoerceToObject(value.Alias.Value, out result);
                default: result = null!; return false;
            }
        }

        /// <summary>
        /// Conversion to a class type, the same in coercive and strict mode: an instance of <typeparamref name="T"/>, otherwise <c>TypeError</c>.
        /// </summary>
        public static T CoerceToClass<T>(PhpValue value) where T : class
        {
            return TryCoerceToClass<T>(value, out var result) ? result : throw TypeError(typeof(T).GetPhpTypeInfo().Name, value);
        }

        /// <summary>
        /// Conversion to a class type (<see cref="CoerceToClass{T}(PhpValue)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToClass<T>(PhpValue value, out T result) where T : class
        {
            result = (value.AsObject() as T)!;
            return result != null;
        }

        /// <summary>
        /// Coercive conversion to a resource.
        /// </summary>
        public static PhpResource CoerceToResource(PhpValue value) => TryCoerceToResource(value, out var result) ? result : throw TypeError(PhpResource.PhpTypeName, value);

        /// <summary>
        /// Coercive conversion to a resource (<see cref="CoerceToResource(PhpValue)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryCoerceToResource(PhpValue value, out PhpResource result)
        {
            result = (value.AsObject() as PhpResource)!;
            return result != null;
        }

        #endregion

        #region Coercive mode, library routines

        // null converts to a scalar parameter of a library routine silently (PHP 8.1+: E_DEPRECATED, not implemented); otherwise as coercive mode.

        /// <summary>Coercive conversion to <c>int</c> for a library routine: <c>null</c> is <c>0</c>; a fractional float or float-string raises <c>E_DEPRECATED</c> at language level 8.1+.</summary>
        [PhpLanguageVersion("8.0", null)]
        public static long CoerceInternalToLong(PhpValue value, Context ctx) => value.IsNull ? 0L : CoerceToLong(value, ctx);

        /// <summary>Coercive conversion to <c>int</c> for a library routine by the PHP 7 numeric-string rules: <c>null</c> is <c>0</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static long CoerceInternalToLong_Php7(PhpValue value, Context ctx) => value.IsNull ? 0L : CoerceToLong_Php7(value, ctx);

        /// <summary>Coercive conversion to <c>float</c> for a library routine: <c>null</c> is <c>0.0</c>.</summary>
        [PhpLanguageVersion("8.0", null)]
        public static double CoerceInternalToDouble(PhpValue value) => value.IsNull ? 0.0 : CoerceToDouble(value);

        /// <summary>Coercive conversion to <c>float</c> for a library routine by the PHP 7 numeric-string rules: <c>null</c> is <c>0.0</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static double CoerceInternalToDouble_Php7(PhpValue value, Context ctx) => value.IsNull ? 0.0 : CoerceToDouble_Php7(value, ctx);

        /// <summary>Coercive conversion to <c>bool</c> for a library routine: <c>null</c> is <c>false</c>.</summary>
        public static bool CoerceInternalToBoolean(PhpValue value) => !value.IsNull && CoerceToBoolean(value);

        /// <summary>Coercive conversion to <c>string</c> for a library routine: <c>null</c> is <c>""</c>.</summary>
        public static string CoerceInternalToString(PhpValue value, Context ctx) => value.IsNull ? string.Empty : CoerceToString(value, ctx);

        /// <summary>Coercive conversion to <c>int|float</c> for a library routine: <c>null</c> is <c>0</c>.</summary>
        public static PhpNumber CoerceInternalToPhpNumber(PhpValue value) => value.IsNull ? PhpNumber.Create(0L) : CoerceToPhpNumber(value);

        /// <summary>Coercive conversion to a PHP string for a library routine: <c>null</c> is <c>""</c>.</summary>
        public static PhpString CoerceInternalToPhpString(PhpValue value, Context ctx) => value.IsNull ? new PhpString(string.Empty) : CoerceToPhpString(value, ctx);

        // PHP 7: a library routine whose argument does not convert raises E_WARNING "f() expects parameter 1 to be int, string given" and returns NULL
        // instead of being called; the caller tries the conversion with these (PHP 8 throws TypeError, so they are limited to PHP 7).

        /// <summary><see cref="CoerceInternalToLong_Php7(PhpValue, Context)"/>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToLong_Php7(PhpValue value, Context ctx, out long result)
        {
            if (value.IsNull)
            {
                result = 0L;
                return true;
            }

            return TryCoerceToLong_Php7(value, ctx, out result);
        }

        /// <summary><see cref="CoerceInternalToDouble_Php7(PhpValue, Context)"/>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToDouble_Php7(PhpValue value, Context ctx, out double result)
        {
            if (value.IsNull)
            {
                result = 0.0;
                return true;
            }

            return TryCoerceToDouble_Php7(value, ctx, out result);
        }

        /// <summary><see cref="CoerceInternalToBoolean(PhpValue)"/>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToBoolean(PhpValue value, out bool result)
        {
            if (value.IsNull)
            {
                result = false;
                return true;
            }

            return TryCoerceToBoolean(value, out result);
        }

        /// <summary><see cref="CoerceInternalToString(PhpValue, Context)"/>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToString(PhpValue value, Context ctx, out string result)
        {
            if (value.IsNull)
            {
                result = string.Empty;
                return true;
            }

            return TryCoerceToString(value, ctx, out result);
        }

        /// <summary><see cref="CoerceInternalToPhpString(PhpValue, Context)"/>; <c>false</c> instead of <c>TypeError</c>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToPhpString(PhpValue value, Context ctx, out PhpString result)
        {
            if (value.IsNull)
            {
                result = new PhpString(string.Empty);
                return true;
            }

            return TryCoerceToPhpString(value, ctx, out result);
        }

        // The caller of a library routine converts an argument PHP 7 checks with the methods below: the conversion above, or on failure
        // the E_WARNING (zend_wrong_parameter_type_error) and false; the caller then does not call the routine and gives NULL.
        // The shared resolver finds them by the name of the conversion (ConversionResolver.ResolveArgumentWarning_Php7).

        /// <summary><see cref="TryCoerceInternalToBoolean(PhpValue, out bool)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToBooleanOrWarn(PhpValue value, Context ctx, int argument, string routine, out bool result) =>
            TryCoerceInternalToBoolean(value, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(bool));

        /// <summary><see cref="TryCoerceInternalToLong_Php7(PhpValue, Context, out long)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToLongOrWarn(PhpValue value, Context ctx, int argument, string routine, out long result) =>
            TryCoerceInternalToLong_Php7(value, ctx, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(long));

        /// <summary><see cref="TryCoerceInternalToDouble_Php7(PhpValue, Context, out double)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToDoubleOrWarn(PhpValue value, Context ctx, int argument, string routine, out double result) =>
            TryCoerceInternalToDouble_Php7(value, ctx, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(double));

        /// <summary><see cref="TryCoerceInternalToString(PhpValue, Context, out string)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToStringOrWarn(PhpValue value, Context ctx, int argument, string routine, out string result) =>
            TryCoerceInternalToString(value, ctx, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(string));

        /// <summary><see cref="TryCoerceInternalToPhpString(PhpValue, Context, out PhpString)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceInternalToPhpStringOrWarn(PhpValue value, Context ctx, int argument, string routine, out PhpString result) =>
            TryCoerceInternalToPhpString(value, ctx, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(PhpString));

        /// <summary><see cref="TryCoerceToPhpArray(PhpValue, out PhpArray)"/>, or the PHP 7 warning of argument <paramref name="argument"/> of <paramref name="routine"/>.</summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToPhpArrayOrWarn(PhpValue value, Context ctx, int argument, string routine, out PhpArray result) =>
            TryCoerceToPhpArray(value, out result) || ArgumentWarning_Php7(ctx, value, argument, routine, typeof(PhpArray));

        /// <summary>
        /// <see cref="TryCoerceToPhpArray(PhpValue, out PhpArray)"/>, or the PHP 7 warning of an array argument the routine checks in its body
        /// (<c>array_merge(): Expected parameter 2 to be an array, string given</c>; <see cref="TypeErrorSite.IsArrayCheck_Php7"/>).
        /// </summary>
        [PhpLanguageVersion(null, "7.4")]
        public static bool TryCoerceToPhpArrayOrWarnInBody(PhpValue value, Context ctx, int argument, string routine, out PhpArray result)
        {
            if (TryCoerceToPhpArray(value, out result))
            {
                return true;
            }

            PhpException.TriggerError(ctx, PhpError.E_WARNING, FormatTypeError(value, TypeErrorMessages.For(TypeErrorSite.ForLibraryArrayArgument_Php7(routine, argument), PhpArray.PhpTypeName)));
            return false;
        }

        /// <summary>
        /// PHP 7 <c>TypeError</c> of a library routine's argument that does not convert to <paramref name="parameterType"/>, with the text of the warning:
        /// strict mode, and constructors (<c>"str_repeat() expects parameter 2 to be int, string given"</c>). The caller throws the result.
        /// </summary>
        public static Exception ArgumentTypeError_Php7(PhpValue value, int argument, string routine, RuntimeTypeHandle parameterType) =>
            PhpException.TypeErrorException(ArgumentErrorMessage_Php7(value, argument, routine, Type.GetTypeFromHandle(parameterType)));

        /// <summary>Raises the PHP 7 <c>E_WARNING</c> of a library routine's argument that does not convert to <paramref name="parameterType"/>; gives <c>false</c>.</summary>
        static bool ArgumentWarning_Php7(Context ctx, PhpValue value, int argument, string routine, Type parameterType)
        {
            PhpException.TriggerError(ctx, PhpError.E_WARNING, ArgumentErrorMessage_Php7(value, argument, routine, parameterType));
            return false;
        }

        /// <summary><c>f() expects parameter 1 to be int, string given</c>, as the shared resolver words it (<see cref="TypeErrorMessages"/>).</summary>
        static string ArgumentErrorMessage_Php7(PhpValue value, int argument, string routine, Type parameterType)
        {
            var type = Dynamic.RuntimeTypeFacts.Instance.PhpTypeName(parameterType);
            return FormatTypeError(value, TypeErrorMessages.For(TypeErrorSite.ForLibraryArgument_Php7(routine, argument, type), type));
        }

        #endregion

        #region Declared types of user routines

        // A parameter or the return value of a user routine converts with XOrThrow: the Try conversion, or TypeError worded from the routine's metadata.
        // The caller passes the routine, its declaring type (that of a trait method is generic) and the CLR position of the parameter, or TypeErrorMessages.ReturnValue.
        // The shared resolver finds them by the name of the Try conversion (ConversionResolver.WithDeclaredTypeError).

        [PhpLanguageVersion("8.0", null)]
        public static long CoerceToLongOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToLong(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        [PhpLanguageVersion(null, "7.4")]
        public static long CoerceToLongOrThrow_Php7(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToLong_Php7(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        [PhpLanguageVersion("8.0", null)]
        public static double CoerceToDoubleOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToDouble(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        [PhpLanguageVersion(null, "7.4")]
        public static double CoerceToDoubleOrThrow_Php7(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToDouble_Php7(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static bool CoerceToBooleanOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToBoolean(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpNumber CoerceToPhpNumberOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToPhpNumber(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static string CoerceToStringOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToString(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpString CoerceToPhpStringOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToPhpString(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpArray CoerceToPhpArrayOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToPhpArray(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static object CoerceToObjectOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryCoerceToObject(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static T CoerceToClassOrThrow<T>(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) where T : class => TryCoerceToClass(value, out T r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static long StrictToLongOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToLong(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static double StrictToDoubleOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToDouble(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static bool StrictToBooleanOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToBoolean(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpNumber StrictToPhpNumberOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToPhpNumber(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static string StrictToStringOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToString(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpString StrictToPhpStringOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToPhpString(value, ctx, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static PhpArray StrictToPhpArrayOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToPhpArray(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static object StrictToObjectOrThrow(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) => TryStrictToObject(value, out var r) ? r : throw DeclaredTypeError(value, routine, type, parameter);
        public static T StrictToClassOrThrow<T>(PhpValue value, Context ctx, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) where T : class => TryStrictToClass(value, out T r) ? r : throw DeclaredTypeError(value, routine, type, parameter);

        /// <summary>
        /// <c>TypeError</c> of a value that does not convert to the declared type of the parameter at <paramref name="parameter"/> of <paramref name="routine"/>,
        /// or of its return value (<see cref="TypeErrorMessages.ReturnValue"/>): <c>f(): Argument #1 ($x) must be of type int, string given</c>. The caller throws it.
        /// </summary>
        public static Exception DeclaredTypeError(PhpValue value, RuntimeMethodHandle routine, RuntimeTypeHandle type, int parameter) =>
            DeclaredTypeError(value, Dynamic.ConvertExpression.DeclaredTypeErrorMessage(System.Reflection.MethodBase.GetMethodFromHandle(routine, type)!, parameter));

        /// <summary>
        /// <c>TypeError</c> of a value that does not convert to the declared type of a property, read from the field's <see cref="PhpDeclaredTypeAttribute"/>:
        /// <c>must be of type string|int, array given</c>. The caller throws it.
        /// </summary>
        public static Exception DeclaredTypeError(PhpValue value, RuntimeFieldHandle field, RuntimeTypeHandle type) =>
            PropertyTypeError(value, System.Reflection.FieldInfo.GetFieldFromHandle(field, type));

        /// <summary>
        /// <c>TypeError</c> of a value that does not convert to the declared type of a property (a field, or the property accessing a redeclared one),
        /// read from its <see cref="PhpDeclaredTypeAttribute"/>. The runtime binder throws it.
        /// </summary>
        internal static Exception PropertyTypeError(PhpValue value, System.Reflection.MemberInfo property) =>
            DeclaredTypeError(value, TypeErrorMessages.Plain(System.Reflection.CustomAttributeExtensions.GetCustomAttribute<PhpDeclaredTypeAttribute>(property)!.TypeName));

        #endregion

        #region Strict mode

        /// <summary>
        /// <c>strict_types</c> conversion to <c>int</c>: integers only.
        /// </summary>
        public static long StrictToLong(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Long => value.Long,
            PhpTypeCode.Alias => StrictToLong(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameInt, value),
        };

        /// <summary>
        /// <c>strict_types</c> conversion to <c>float</c>: floats, and integers widened to float.
        /// </summary>
        public static double StrictToDouble(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Double => value.Double,
            PhpTypeCode.Long => value.Long,
            PhpTypeCode.Alias => StrictToDouble(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameFloat, value),
        };

        /// <summary>
        /// <c>strict_types</c> conversion to <c>bool</c>: booleans only.
        /// </summary>
        public static bool StrictToBoolean(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Boolean => value.Boolean,
            PhpTypeCode.Alias => StrictToBoolean(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameBool, value),
        };

        /// <summary>
        /// <c>strict_types</c> conversion to <c>string</c>: strings only.
        /// </summary>
        public static string StrictToString(PhpValue value, Context ctx) => value.TypeCode switch
        {
            PhpTypeCode.String => value.String,
            PhpTypeCode.MutableString => value.MutableStringBlob.ToString(ctx.StringEncoding),
            PhpTypeCode.Alias => StrictToString(value.Alias.Value, ctx),
            _ => throw TypeError(PhpVariable.TypeNameString, value),
        };

        /// <summary>
        /// <c>strict_types</c> conversion to <c>array</c> (same as coercive).
        /// </summary>
        public static PhpArray StrictToPhpArray(PhpValue value) => CoerceToPhpArray(value);

        /// <summary>
        /// <c>strict_types</c> conversion to <c>object</c> (same as coercive).
        /// </summary>
        public static object StrictToObject(PhpValue value) => CoerceToObject(value);

        /// <summary>
        /// <c>strict_types</c> conversion to a PHP string: strings only.
        /// </summary>
        public static PhpString StrictToPhpString(PhpValue value, Context ctx) => TryStrictToPhpString(value, ctx, out var result) ? result : throw TypeError(PhpVariable.TypeNameString, value);

        /// <summary>
        /// <c>strict_types</c> conversion to a PHP string (<see cref="StrictToPhpString(PhpValue, Context)"/>); <c>false</c> instead of <c>TypeError</c>.
        /// </summary>
        public static bool TryStrictToPhpString(PhpValue value, Context ctx, out PhpString result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.MutableString: result = value.MutableString; return true;
                case PhpTypeCode.Alias: return TryStrictToPhpString(value.Alias.Value, ctx, out result);
                default:
                    var ok = TryStrictToString(value, ctx, out var str);
                    result = ok ? new PhpString(str) : default;
                    return ok;
            }
        }

        /// <summary>
        /// <c>strict_types</c> conversion to a resource (same as coercive).
        /// </summary>
        public static PhpResource StrictToResource(PhpValue value) => CoerceToResource(value);

        /// <summary>
        /// <c>strict_types</c> conversion to a class type (same as coercive).
        /// </summary>
        public static T StrictToClass<T>(PhpValue value) where T : class => CoerceToClass<T>(value);

        #endregion

        #region Union types

        // TryStrictTo*: the value is of the type (int widens to float); used first for every member of a union.
        // TryCoerceTo*: coercive conversion; used for int, float (int|float: TryCoerceToPhpNumber), string, bool, in this order.

        /// <summary>The value is an <c>int</c>.</summary>
        public static bool TryStrictToLong(PhpValue value, out long result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Long: result = value.Long; return true;
                case PhpTypeCode.Alias: return TryStrictToLong(value.Alias.Value, out result);
                default: result = 0; return false;
            }
        }

        /// <summary>The value is a <c>float</c>, or an <c>int</c> widened to <c>float</c>.</summary>
        public static bool TryStrictToDouble(PhpValue value, out double result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Double: result = value.Double; return true;
                case PhpTypeCode.Long: result = value.Long; return true;
                case PhpTypeCode.Alias: return TryStrictToDouble(value.Alias.Value, out result);
                default: result = 0.0; return false;
            }
        }

        /// <summary>The value is a <c>bool</c>.</summary>
        public static bool TryStrictToBoolean(PhpValue value, out bool result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.Boolean: result = value.Boolean; return true;
                case PhpTypeCode.Alias: return TryStrictToBoolean(value.Alias.Value, out result);
                default: result = false; return false;
            }
        }

        /// <summary>The value is a <c>string</c>.</summary>
        public static bool TryStrictToString(PhpValue value, Context ctx, out string result)
        {
            switch (value.TypeCode)
            {
                case PhpTypeCode.String: result = value.String; return true;
                case PhpTypeCode.MutableString: result = value.MutableStringBlob.ToString(ctx.StringEncoding); return true;
                case PhpTypeCode.Alias: return TryStrictToString(value.Alias.Value, ctx, out result);
                default: result = string.Empty; return false;
            }
        }

        /// <summary>The value is an <c>array</c>.</summary>
        public static bool TryStrictToPhpArray(PhpValue value, out PhpArray result)
        {
            result = value.AsArray()!;
            return result != null;
        }

        /// <summary>The value is an object (not a resource).</summary>
        public static bool TryStrictToObject(PhpValue value, out object result)
        {
            var obj = value.AsObject();
            result = obj!;
            return obj != null && obj is not PhpResource;
        }

        /// <summary>The value is a resource.</summary>
        public static bool TryStrictToResource(PhpValue value, out PhpResource result)
        {
            result = (value.AsObject() as PhpResource)!;
            return result != null;
        }

        /// <summary>The value is an instance of <typeparamref name="T"/>.</summary>
        public static bool TryStrictToClass<T>(PhpValue value, out T result) where T : class
        {
            result = (value.AsObject() as T)!;
            return result != null;
        }

        /// <summary>
        /// <c>TypeError</c> for a value that does not convert to a declared type: a union type, or a typed parameter or return value.
        /// <paramref name="message"/> is the whole message with <c>{0}</c> for the value's name
        /// (<c>"f(): Argument #1 ($x) must be of type ?int, {0} given"</c>); the compiler and the runtime binder build it with the shared resolver.
        /// The caller throws the result, so the routine, argument and type names cost nothing until the conversion fails.
        /// </summary>
        public static Exception DeclaredTypeError(PhpValue value, string message) => PhpException.TypeErrorException(FormatTypeError(value, message));

        /// <summary>
        /// The message with the value's name in place of the last <c>{0}</c> (PHP 8, <see cref="ValueName(PhpValue)"/>),
        /// or its type in place of the last <c>{1}</c> (PHP 7 messages, <see cref="TypeName_Php7(PhpValue)"/>).
        /// The routine name may contain braces, as <c>{closure}</c> does.
        /// </summary>
        static string FormatTypeError(PhpValue value, string message)
        {
            var at = message.LastIndexOf("{0}", StringComparison.Ordinal);
            if (at >= 0)
            {
                return message.Substring(0, at) + ValueName(value) + message.Substring(at + 3);
            }

            at = message.LastIndexOf("{1}", StringComparison.Ordinal);
            if (at >= 0)
            {
                return message.Substring(0, at) + TypeName_Php7(value) + message.Substring(at + 3);
            }

            return message;
        }

        /// <summary>The value's type as PHP 7 names it in argument errors (<c>zend_zval_type_name</c>): <c>null</c>, <c>bool</c>, <c>int</c>, <c>float</c>, <c>string</c>, <c>array</c>, <c>object</c>, <c>resource</c>.</summary>
        internal static string TypeName_Php7(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Null => "null",
            PhpTypeCode.Boolean => PhpVariable.TypeNameBool,
            PhpTypeCode.Long => PhpVariable.TypeNameInt,
            PhpTypeCode.Double => PhpVariable.TypeNameFloat,
            PhpTypeCode.String or PhpTypeCode.MutableString => PhpVariable.TypeNameString,
            PhpTypeCode.PhpArray => PhpArray.PhpTypeName,
            PhpTypeCode.Object when value.Object is PhpResource => PhpResource.PhpTypeName,
            PhpTypeCode.Object => PhpVariable.TypeNameObject,
            PhpTypeCode.Alias => TypeName_Php7(value.Alias.Value),
            _ => PhpVariable.GetTypeName(value),
        };

        #endregion
    }
}
