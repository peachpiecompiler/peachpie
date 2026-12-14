<?php
// Generates ConversionTables.Generated.cs: expected results of PHP conversions, taken from real PHP.
// Run with PHP 8.4 from this folder:  php ConversionTables.php > ConversionTables.Generated.cs
// Cast and coercive rows are run in this (non-strict) file; strict rows in ConversionTables.strict.php.

class S { function __toString(): string { return "7"; } }

/** [label, PHP value, C# expression producing PhpValue] */
function values(): array {
    $v = [
        ['null', null, 'PhpValue.Null'],
        ['true', true, 'PhpValue.True'],
        ['false', false, 'PhpValue.False'],
        ['int 0', 0, 'PhpValue.Create(0L)'],
        ['int 42', 42, 'PhpValue.Create(42L)'],
        ['int -1', -1, 'PhpValue.Create(-1L)'],
        ['int max', PHP_INT_MAX, 'PhpValue.Create(long.MaxValue)'],
        ['int min', PHP_INT_MIN, 'PhpValue.Create(long.MinValue)'],
    ];
    $floats = ['0.0' => 0.0, '-0.0' => -0.0, '1.0' => 1.0, '1.5' => 1.5, '-1.5' => -1.5, '0.1+0.2' => 0.1 + 0.2,
        '1e-5' => 1e-5, '0.0001' => 0.0001, '1e14' => 1e14, '1e15' => 1e15, '123456789012345.0' => 123456789012345.0,
        '1e19' => 1e19, '1e20' => 1e20, '-1e20' => -1e20, '1e30' => 1e30, '-1e30' => -1e30,
        '2^63' => 2.0 ** 63, '-2^63' => -(2.0 ** 63), 'NAN' => NAN, 'INF' => INF, '-INF' => -INF];
    foreach ($floats as $k => $f) {
        $v[] = ["float $k", $f, 'PhpValue.Create(BitConverter.Int64BitsToDouble(' . bits($f) . 'L))'];
    }
    $strings = ['42', '-42', '+42', '1.5', ' 42', '42 ', "\n42\t", "\v42", "42\f", '1e3', '1.5e3', '1E3', '.5', '5.', '-0', '-0.0',
        '0x1A', '012', '42abc', '1.5abc', '42 abc', '1e', '1e+', 'abc', '', ' ', '.', '-', 'INF', 'NAN', '0',
        '9223372036854775807', '9223372036854775808', '-9223372036854775808', '-9223372036854775809',
        '1e30', '1e1000', '9223372036854775807.0'];
    foreach ($strings as $s) {
        $v[] = ['str ' . json_encode($s), $s, 'PhpValue.Create(' . cs($s) . ')'];
    }
    $v[] = ['array []', [], 'PhpValue.Create(new PhpArray())'];
    $v[] = ['array [1]', [1], 'PhpValue.Create(PhpArray.New(1L))'];
    $v[] = ['array [1,2]', [1, 2], 'PhpValue.Create(PhpArray.New(1L, 2L))'];
    $v[] = ['stdClass', new stdClass, 'PhpValue.FromClass(new stdClass())'];
    $v[] = ['S __toString', new S, 'PhpValue.FromClass(new S())'];
    $v[] = ['resource', fopen('php://memory', 'r'), 'PhpValue.FromClass(Resource)'];
    return $v;
}

function bits(float $f): string { return (string)unpack('q', pack('d', $f))[1]; }
function cs(string $s): string { return json_encode($s, JSON_UNESCAPED_SLASHES); }

/** Expected value as a stable string: i:, d:(bits), s:, b:, a:(count), !ExceptionClass */
function expected(callable $fn, $value): string {
    set_error_handler(fn() => true); // notices are not part of these tables
    try {
        $r = $fn($value);
        if (is_resource($value) && $r === (int)$value) return 'i:<id>'; // resource ids differ
        if (is_resource($value) && $r === (float)(int)$value) return 'd:<id>';
        if (is_int($r)) return 'i:' . $r;
        if (is_float($r)) return 'd:' . bits($r);
        if (is_bool($r)) return $r ? 'b:1' : 'b:0';
        if (is_string($r)) {
            if (is_resource($value)) $r = str_replace('#' . (int)$value, '#<id>', $r);
            return 's:' . $r;
        }
        if (is_array($r)) return 'a:' . count($r);
        if (is_resource($r)) return '?resource';
        return '?' . gettype($r);
    } catch (\Throwable $e) {
        return '!' . get_class($e);
    } finally {
        restore_error_handler();
    }
}

function c_int(int $x) { return $x; }
function c_float(float $x) { return $x; }
function c_string(string $x) { return $x; }
function c_bool(bool $x) { return $x; }
function c_array(array $x) { return $x; }
function c_nint(?int $x) { return $x; }
function c_nstring(?string $x) { return $x; }
function c_narray(?array $x) { return $x; }
function c_int_string(int|string $x) { return $x; }
function c_int_float(int|float $x) { return $x; }
function c_float_string(float|string $x) { return $x; }
function c_string_bool(string|bool $x) { return $x; }
function c_int_float_null(int|float|null $x) { return $x; }
function c_object(object $x) { return $x; }
function c_class(S $x) { return $x; }

function tables(): array {
    return [
        'Cast_Long' => fn($v) => (int)$v,
        'Cast_Double' => fn($v) => (float)$v,
        'Cast_String' => fn($v) => (string)$v,
        'Cast_Boolean' => fn($v) => (bool)$v,
        'Coerce_Long' => fn($v) => c_int($v),
        'Coerce_Double' => fn($v) => c_float($v),
        'Coerce_String' => fn($v) => c_string($v),
        'Coerce_Boolean' => fn($v) => c_bool($v),
        'Coerce_PhpArray' => fn($v) => c_array($v),
        // declared types on a PhpValue (nullable, union) and class types
        'Coerce_NullableLong' => fn($v) => c_nint($v),
        'Coerce_NullableString' => fn($v) => c_nstring($v),
        'Coerce_NullablePhpArray' => fn($v) => c_narray($v),
        'Coerce_IntString' => fn($v) => c_int_string($v),
        'Coerce_IntFloat' => fn($v) => c_int_float($v),
        'Coerce_FloatString' => fn($v) => c_float_string($v),
        'Coerce_StringBool' => fn($v) => c_string_bool($v),
        'Coerce_IntFloatNull' => fn($v) => c_int_float_null($v),
        'Coerce_Object' => fn($v) => c_object($v),
        'Coerce_Class' => fn($v) => c_class($v),
        // parameters of library functions (null converts to a scalar)
        'CoerceInternal_Long' => fn($v) => intdiv($v, 1),
        'CoerceInternal_Double' => fn($v) => fdiv($v, 1),
        'CoerceInternal_String' => fn($v) => str_pad($v, 0),
    ];
}

if (realpath($_SERVER['SCRIPT_FILENAME']) !== realpath(__FILE__)) return; // included by the strict script

require __DIR__ . '/ConversionTables.strict.php';
$all = tables() + strict_tables();

echo "// <auto-generated>\n// Generated by ConversionTables.php with PHP ", PHP_VERSION, ". Do not edit; regenerate instead.\n// </auto-generated>\n";
echo "using System;\nusing Pchp.Core;\n\nnamespace Peachpie.Runtime.Tests\n{\n    partial class ConversionTablesTest\n    {\n";
echo "        static readonly (string Label, Func<PhpValue> Value)[] Values = new (string, Func<PhpValue>)[]\n        {\n";
foreach (values() as [$label, , $expr]) {
    echo "            (", cs($label), ", () => $expr),\n";
}
echo "        };\n\n";
echo "        /// <summary>Table name -> expected result for each of <see cref=\"Values\"/>, in order.</summary>\n";
echo "        static readonly (string Table, string[] Expected)[] Tables = new (string, string[])[]\n        {\n";
foreach ($all as $name => $fn) {
    echo "            (", cs($name), ", new[] {\n";
    foreach (values() as [$label, $value]) {
        echo "                ", cs(expected($fn, $value)), ", // $label\n";
    }
    echo "            }),\n";
}
echo "        };\n    }\n}\n";
