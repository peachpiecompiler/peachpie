<?php
namespace conversions\numeric_notice_php7;

// #1234, #1263: PHP 7 accepts a leading-numeric string ("3abc", "42 ") for an int or float in coercive mode
// and raises E_NOTICE "A non well formed numeric value encountered", once per converted value
// (zend_verify_weak_scalar_type_hint, zend_parse_arg_long_weak, zend_parse_arg_double_weak, _is_numeric_string_ex with allow_errors == -1).
// PHP 8 throws TypeError for these strings instead (and accepts trailing whitespace silently).
// An out-of-range leading-numeric string for int raises the notice, then TypeError (the notice comes from parsing).
// Library functions called dynamically: numeric_notice_php7_dynamic_lib.php; nullable int library parameters: numeric_notice_php7_nullable_lib.php.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_NOTICE ? "notice" : $no, "] ", $str, "\n";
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
function fdn(int $x = null) { return $x; }
function ff(float $x) { return $x; }
function fnf(?float $x) { return $x; }
function f2(int $a, float $b) { return [$a, $b]; }
function fs(string $x) { return $x; }
function fb(bool $x) { return $x; }

function ri($v): int { return $v; }
function rni($v): ?int { return $v; }
function rf($v): float { return $v; }

class C {
    public $x;
    function __construct(int $x) { $this->x = $x; }
    function m(int $x) { return $x; }
    static function s(float $x) { return $x; }
}

function values(): array {
    return [
        'str "42"' => "42", 'str " 42"' => " 42", 'str "42 "' => "42 ", 'str "42\n"' => "42\n", 'str " 42 "' => " 42 ",
        'str "42abc"' => "42abc", 'str "42 abc"' => "42 abc", 'str "1.5abc"' => "1.5abc", 'str "1e2x"' => "1e2x", 'str ".5x"' => ".5x",
        'str "0x1A"' => "0x1A", 'str "1e"' => "1e", 'str "-3abc"' => "-3abc",
        'str ""' => "", 'str " "' => " ", 'str "abc"' => "abc", 'str "- 1"' => "- 1",
        'str "9999999999999999999999x"' => "9999999999999999999999x", 'str "1e30x"' => "1e30x",
    ];
}

echo "-- values (PhpValue argument)\n";
foreach (values() as $k => $v) {
    t("$k: int", function () use ($v) { return fi($v); });
    t("$k: ?int", function () use ($v) { return fni($v); });
    t("$k: int = null", function () use ($v) { return fdn($v); });
    t("$k: float", function () use ($v) { return ff($v); });
    t("$k: ?float", function () use ($v) { return fnf($v); });
    t("$k: return int", function () use ($v) { return ri($v); });
    t("$k: return ?int", function () use ($v) { return rni($v); });
    t("$k: return float", function () use ($v) { return rf($v); });
}

echo "-- typed arguments\n";
t("string literal int", function () { return fi("5abc"); });
t("string literal float", function () { return ff("5.5abc"); });
t("string local", function () { $s = "6abc"; return fi($s); });
t("string concatenation", function () { $s = "7"; $s .= "abc"; return fi($s); });
t("string expression", function () { $a = "8"; return fi($a . "abc"); });
t("two arguments, left to right", function () { return f2("1abc", "2.5abc"); });
t("whole and leading", function () { return f2("1", "2.5abc"); });

echo "-- other targets: no notice\n";
t("string", function () { return fs("3abc"); });
t("bool", function () { return fb("3abc"); });

echo "-- call paths\n";
t("callee converts ?int", function () { $v = values()['str "42abc"']; return fni($v); });
t("dynamic call", function () { $f = __NAMESPACE__ . '\fi'; return $f("3abc"); });
t("dynamic call PhpValue", function () { $f = __NAMESPACE__ . '\ff'; $v = values()['str "1.5abc"']; return $f($v); });
t("call_user_func", function () { return call_user_func(__NAMESPACE__ . '\fi', "3abc"); });
t("call_user_func_array", function () { return call_user_func_array(__NAMESPACE__ . '\ff', ["2.5abc"]); });
t("array_map", function () { return array_map(__NAMESPACE__ . '\fi', ["1abc", 2, "3", "4 "]); });
t("array_filter callback", function () { return array_filter(["1abc", "2", "0x"], function (int $x) { return $x > 0; }); });
t("method", function () { return (new C(0))->m("3abc"); });
t("static method", function () { return C::s("1.5abc"); });
t("constructor", function () { return (new C("3abc"))->x; });
t("closure", function () { $c = function (int $x) { return $x; }; return $c("3abc"); });
t("arrow fn", function () { $c = fn(float $x) => $x; return $c("2.5abc"); });
t("return literal", function () { return ri("9abc"); });

echo "-- library int and float parameters\n";
t("str_repeat", function () { return str_repeat("ab", "2abc"); });
t("str_repeat trailing space", function () { return str_repeat("ab", "2 "); });
t("str_repeat PhpValue", function () { $v = values()['str "42abc"']; return strlen(str_repeat("a", $v)); });
t("intdiv", function () { return intdiv("7abc", "2abc"); });
t("sqrt", function () { return sqrt("4abc"); });
t("sqrt PhpValue", function () { $v = values()['str "1e2x"']; return sqrt($v); });
t("str_pad", function () { return str_pad("a", "3abc", "-"); });
t("substr", function () { return substr("abcdef", "1x"); });

echo "-- casts: no notice\n";
t("(int)", function () { return (int)"3abc"; });
t("(float)", function () { return (float)"1.5abc"; });
t("intval", function () { return intval("3abc"); });
t("floatval", function () { return floatval("1.5abc"); });
t("settype", function () { $s = "3abc"; settype($s, "int"); return $s; });

echo "-- handler throws: the call does not happen\n";
set_error_handler(function ($no, $str) { throw new \Exception($str); });
function body(int $x) { echo "  body runs\n"; return $x; }
function body2(int $a, int $b) { echo "  body runs\n"; return [$a, $b]; }
foreach (["3abc", "3", "3 "] as $v) {
    try {
        var_dump(body($v));
    } catch (\Exception $e) {
        echo "  Exception: ", $e->getMessage(), "\n";
    } catch (\TypeError $e) {
        echo "  TypeError\n";
    }
}
try {
    var_dump(body2(1, "2abc"));
} catch (\Exception $e) {
    echo "  Exception: ", $e->getMessage(), "\n";
} catch (\TypeError $e) {
    echo "  TypeError\n";
}
try {
    var_dump(str_repeat("a", "2abc"));
} catch (\Exception $e) {
    echo "  Exception: ", $e->getMessage(), "\n";
} catch (\TypeError $e) {
    echo "  TypeError\n";
}
restore_error_handler();

echo "Done.\n";
