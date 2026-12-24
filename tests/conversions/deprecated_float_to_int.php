<?php
namespace conversions\deprecated_float_to_int;

// #1214, #1260: PHP 8.1+ raises E_DEPRECATED when a coercive conversion to int drops a fraction
// (zend_parse_arg_long_weak, zend_verify_weak_scalar_type_hint); the handler gets the full message.
// Typed variadic parameters: deprecated_float_to_int_variadic.php.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_DEPRECATED ? "deprecated" : $no, "] ", $str, "\n";
    return true;
});

function t($label, callable $c) {
    echo $label, "\n";
    try {
        var_dump($c());
    } catch (\TypeError $e) {
        echo "  TypeError\n";
    }
}

function fi(int $x) { return $x; }
function fni(?int $x) { return $x; }
function fis(int|string $x) { return $x; }
function fif(int|float $x) { return $x; }
function ff(float $x) { return $x; }
function fd(int $x = 5) { return $x; }
function f2(int $a, int $b) { return [$a, $b]; }

function ri($v): int { return $v; }
function rni($v): ?int { return $v; }
function ris($v): int|string { return $v; }
function rif($v): int|float { return $v; }

class C {
    public $x;
    function __construct(int $x) { $this->x = $x; }
    function m(int $x) { return $x; }
    static function s(int $x) { return $x; }
}

function values(): array {
    return [
        'float 1.5' => 1.5, 'float -1.5' => -1.5, 'float 0.1 + 0.2' => 0.1 + 0.2, 'float 1234567890123.5' => 1234567890123.5,
        'float 1.0' => 1.0, 'str "1.5"' => "1.5", 'str " 1.5"' => " 1.5", 'str "1.5 "' => "1.5 ", 'str "1e-1"' => "1e-1",
        'str "1.0"' => "1.0", 'str "1e3"' => "1e3", 'float NAN' => NAN, 'float INF' => INF, 'float 1e20' => 1e20,
    ];
}

echo "-- values (PhpValue argument)\n";
foreach (values() as $k => $v) {
    t("$k: int", fn() => fi($v));
    t("$k: ?int", fn() => fni($v));
    t("$k: int|string", fn() => fis($v));
    t("$k: int|float", fn() => fif($v));
    t("$k: float", fn() => ff($v));
    t("$k: return int", fn() => ri($v));
    t("$k: return ?int", fn() => rni($v));
    t("$k: return int|string", fn() => ris($v));
    t("$k: return int|float", fn() => rif($v));
}

echo "-- typed arguments\n";
t("double literal", fn() => fi(1.5));
t("double local", function () { $d = 2.5; return fi($d); });
t("double expression", function () { $i = 1; return fi($i / 4); });
t("string literal", fn() => fi("3.5"));
t("string local", function () { $s = "4.5"; return fi($s); });
t("int|float local", function () { $n = mt_rand(0, 0) ? 1 : 5.5; return fi($n); });
t("int|float expression", function () { $a = mt_rand(0, 0) ? 1 : 0.5; $b = 6; return fi($a + $b); });
t("default parameter", fn() => fd(7.5));

echo "-- call paths\n";
t("callee converts ?int", function () { $v = values()['float 1.5']; return fni($v); });
t("dynamic call", function () { $f = __NAMESPACE__ . '\fi'; return $f(1.5); });
t("dynamic call PhpValue", function () { $f = __NAMESPACE__ . '\fi'; $v = values()['str "1.5"']; return $f($v); });
t("call_user_func", fn() => call_user_func(__NAMESPACE__ . '\fi', 1.5));
t("call_user_func_array", fn() => call_user_func_array(__NAMESPACE__ . '\fi', ["2.5"]));
t("array_map", fn() => array_map(__NAMESPACE__ . '\fi', [1.5, 2, "3.5"]));
t("method", fn() => (new C(0))->m(1.5));
t("static method", fn() => C::s(1.5));
t("constructor", fn() => (new C(1.5))->x);
t("closure", function () { $c = function (int $x) { return $x; }; return $c(1.5); });
t("arrow fn", function () { $c = fn(int $x) => $x; return $c("2.5"); });
t("two arguments", fn() => f2(1.5, "2.5"));

echo "-- library int parameters\n";
t("str_repeat", fn() => str_repeat("ab", 2.5));
t("str_repeat string", fn() => str_repeat("ab", "2.5"));
t("str_repeat PhpValue", function () { $v = values()['float 1.5']; return str_repeat("ab", $v); });
t("intdiv", fn() => intdiv(7, 2.5));
t("chr", fn() => chr(65.5));

echo "-- casts: no notice\n";
t("(int)", fn() => (int)1.5);
t("(int) string", fn() => (int)"1.5");
t("intval", fn() => intval(1.5));
t("intval string", fn() => intval("1.5"));

echo "-- handler throws: the call does not happen\n";
set_error_handler(function ($no, $str) { throw new \Exception($str); });
function body(int $x) { echo "  body runs\n"; return $x; }
foreach ([1.5, "1.5", 2] as $v) {
    try {
        var_dump(body($v));
    } catch (\Exception $e) {
        echo "  Exception: ", $e->getMessage(), "\n";
    }
}
try {
    var_dump(f2(1.5, 2.5));
} catch (\Exception $e) {
    echo "  Exception: ", $e->getMessage(), "\n";
}
restore_error_handler();

echo "Done.\n";
