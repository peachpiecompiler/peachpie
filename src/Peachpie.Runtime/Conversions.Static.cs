#nullable enable

using System;
using System.Collections.Concurrent;
using System.Globalization;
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

        #endregion

        #region Coercive mode

        static Exception TypeError(string expected, PhpValue given) =>
            PhpException.TypeErrorException(string.Format("must be of type {0}, {1} given", expected, PhpVariable.GetDebugType(given)));

        static Exception TypeError(string expected, string given) =>
            PhpException.TypeErrorException(string.Format("must be of type {0}, {1} given", expected, given));

        /// <summary>
        /// Coercive float to int: the value must be finite and in range; a fractional part is truncated (PHP 8.1+ deprecates it).
        /// </summary>
        public static long CoerceToLong(double value)
        {
            if (value >= -TwoPow63 && value < TwoPow63)
            {
                // CONSIDER: E_DEPRECATED "Implicit conversion from float to int loses precision" when value has a fractional part
                return (long)value;
            }

            throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameFloat);
        }

        /// <summary>
        /// Coercive string to int: the whole string must be numeric (surrounding whitespace allowed).
        /// </summary>
        public static long CoerceToLong(string value)
        {
            if (ParseNumericString(value.AsSpan(), out var isDouble, out var l, out var d) == NumericStringKind.Whole)
            {
                return isDouble ? CoerceToLong(d) : l;
            }

            throw TypeError(PhpVariable.TypeNameInt, PhpVariable.TypeNameString);
        }

        /// <summary>
        /// Coercive string to float: the whole string must be numeric (surrounding whitespace allowed).
        /// </summary>
        public static double CoerceToDouble(string value)
        {
            if (ParseNumericString(value.AsSpan(), out _, out _, out var d) == NumericStringKind.Whole)
            {
                return d;
            }

            throw TypeError(PhpVariable.TypeNameFloat, PhpVariable.TypeNameString);
        }

        /// <summary>
        /// Coercive conversion to <c>int</c>.
        /// </summary>
        public static long CoerceToLong(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Long => value.Long,
            PhpTypeCode.Boolean => value.Boolean ? 1L : 0L,
            PhpTypeCode.Double => CoerceToLong(value.Double),
            PhpTypeCode.String => CoerceToLong(value.String),
            PhpTypeCode.MutableString => CoerceToLong(value.MutableStringBlob.ToString()),
            PhpTypeCode.Alias => CoerceToLong(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameInt, value),
        };

        /// <summary>
        /// Coercive conversion to <c>float</c>.
        /// </summary>
        public static double CoerceToDouble(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Double => value.Double,
            PhpTypeCode.Long => value.Long,
            PhpTypeCode.Boolean => value.Boolean ? 1.0 : 0.0,
            PhpTypeCode.String => CoerceToDouble(value.String),
            PhpTypeCode.MutableString => CoerceToDouble(value.MutableStringBlob.ToString()),
            PhpTypeCode.Alias => CoerceToDouble(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameFloat, value),
        };

        /// <summary>
        /// Coercive conversion to <c>bool</c>. Scalars only.
        /// </summary>
        public static bool CoerceToBoolean(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Boolean => value.Boolean,
            PhpTypeCode.Long => value.Long != 0,
            PhpTypeCode.Double => value.Double != 0.0,
            PhpTypeCode.String => CastToBoolean(value.String),
            PhpTypeCode.MutableString => value.MutableStringBlob.ToBoolean(),
            PhpTypeCode.Alias => CoerceToBoolean(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameBool, value),
        };

        /// <summary>
        /// Coercive conversion to <c>string</c>. Scalars and objects with <c>__toString()</c>.
        /// </summary>
        public static string CoerceToString(PhpValue value, Context ctx) => value.TypeCode switch
        {
            PhpTypeCode.String => value.String,
            PhpTypeCode.MutableString => value.MutableStringBlob.ToString(ctx.StringEncoding),
            PhpTypeCode.Long => Convert.ToString(value.Long),
            PhpTypeCode.Double => CastToString(value.Double),
            PhpTypeCode.Boolean => Convert.ToString(value.Boolean),
            PhpTypeCode.Object => value.Object is not PhpResource && CanConvertToString(value.Object) ? CastToString(value.Object) : throw TypeError(PhpVariable.TypeNameString, value),
            PhpTypeCode.Alias => CoerceToString(value.Alias.Value, ctx),
            _ => throw TypeError(PhpVariable.TypeNameString, value),
        };

        /// <summary>
        /// Coercive conversion to a PHP string; keeps a byte string as it is.
        /// </summary>
        public static PhpString CoerceToPhpString(PhpValue value, Context ctx) => value.TypeCode switch
        {
            PhpTypeCode.MutableString => value.MutableString,
            PhpTypeCode.Alias => CoerceToPhpString(value.Alias.Value, ctx),
            _ => new PhpString(CoerceToString(value, ctx)),
        };

        /// <summary>
        /// Coercive conversion to <c>array</c>: arrays only.
        /// </summary>
        public static PhpArray CoerceToPhpArray(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.PhpArray => value.Array,
            PhpTypeCode.Alias => CoerceToPhpArray(value.Alias.Value),
            _ => throw TypeError(PhpArray.PhpTypeName, value),
        };

        /// <summary>
        /// Coercive conversion to <c>object</c>: objects only (not resources).
        /// </summary>
        public static object CoerceToObject(PhpValue value) => value.TypeCode switch
        {
            PhpTypeCode.Object when value.Object is not PhpResource => value.Object,
            PhpTypeCode.Alias => CoerceToObject(value.Alias.Value),
            _ => throw TypeError(PhpVariable.TypeNameObject, value),
        };

        /// <summary>
        /// Conversion to a class type, the same in coercive and strict mode: an instance of <typeparamref name="T"/>, otherwise <c>TypeError</c>.
        /// </summary>
        public static T CoerceToClass<T>(PhpValue value) where T : class
        {
            return value.AsObject() as T ?? throw TypeError(typeof(T).GetPhpTypeInfo().Name, value);
        }

        /// <summary>
        /// Coercive conversion to a resource.
        /// </summary>
        public static PhpResource CoerceToResource(PhpValue value) =>
            value.AsObject() as PhpResource ?? throw TypeError(PhpResource.PhpTypeName, value);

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

        #endregion
    }
}
