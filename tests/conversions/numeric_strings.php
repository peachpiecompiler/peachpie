<?php
namespace conversions\numeric_strings;

// Numeric-string rules that differ between PHP 7.x and 8.x ("Saner numeric strings", PHP 8.0):
// trailing whitespace is numeric since 8.0, leading-numeric strings ("42abc") are rejected
// by int/float parameters since 8.0 (PHP 7 accepted them with a notice).
// Expected output: numeric_strings.expect (PHP 8.4), numeric_strings.lang-7.4.expect (PHP 7.4).
// Notices and warnings are not printed: they are out of scope of the conversions redesign
// and differ between the versions.

set_error_handler(function () { return true; });

function values(): array {
    return ["42", " 42", "42 ", " 42 ", "42\n", "\t42\t", "1.5 ", "1e3 ", "42abc", "1.5abc", "42 abc", "abc", "", " "];
}

function d($v): string {
    if (is_null($v)) return 'null';
    if (is_bool($v)) return $v ? 'true' : 'false';
    if (is_int($v)) return 'int(' . $v . ')';
    if (is_float($v)) return 'float(' . (floor($v) == $v ? sprintf('%.1f', $v) : rtrim(sprintf('%.10f', $v), '0')) . ')';
    return gettype($v);
}

function row(string $target, callable $fn) {
    echo "[$target]\n";
    foreach (values() as $v) {
        try {
            $s = d($fn($v));
        } catch (\Throwable $e) {
            $s = '!' . get_class($e);
        }
        echo "  ", json_encode($v), " => $s\n";
    }
}

function f_int(int $x) { return $x; }
function f_float(float $x) { return $x; }
function r_int($x): int { return $x; }
function r_float($x): float { return $x; }

row('(int)', function ($v) { return (int)$v; });
row('(float)', function ($v) { return (float)$v; });
row('is_numeric', function ($v) { return is_numeric($v); });
row('int param', function ($v) { return f_int($v); });
row('float param', function ($v) { return f_float($v); });
row('int param, $f()', function ($v) { $f = __NAMESPACE__ . '\f_int'; return $f($v); });
row('float param, $f()', function ($v) { $f = __NAMESPACE__ . '\f_float'; return $f($v); });
row('int param, call_user_func', function ($v) { return call_user_func(__NAMESPACE__ . '\f_int', $v); });
row('float param, call_user_func', function ($v) { return call_user_func(__NAMESPACE__ . '\f_float', $v); });
row('int return', function ($v) { return r_int($v); });
row('float return', function ($v) { return r_float($v); });
