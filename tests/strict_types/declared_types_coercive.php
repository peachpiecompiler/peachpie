<?php
// the same calls as declared_types_dynamic.php from a file without strict_types: coercive, #1229
// deprecations (float to int) are #1214/#1215, not tested here
error_reporting(E_ALL & ~E_DEPRECATED);

function show_value($x) {
    if (is_int($x)) return "int($x)";
    if (is_float($x)) return "float(" . var_export($x, true) . ")";
    if (is_string($x)) return "string(\"$x\")";
    if (is_bool($x)) return "bool(" . var_export($x, true) . ")";
    if ($x === null) return "NULL";
    return gettype($x);
}
// which value made it throw; the message wording is #1213 (PHP says "true given", PeachPie "bool given")
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " (" . strtr($m[1], ["true" => "bool", "false" => "bool"]) . ")" : ""); }

function f_nint(?int $x) { echo show_value($x), "\n"; }
function f_union(int|string $x) { echo show_value($x), "\n"; }
function f_nunion(int|string|null $x) { echo show_value($x), "\n"; }
function f_nfloat(?float $x) { echo show_value($x), "\n"; }
function f_arr(?array $x) { echo show_value($x), "\n"; }
class A {
    function m(?int $x) { echo show_value($x), "\n"; }
    static function sm(int|string $x) { echo show_value($x), "\n"; }
    function __invoke(?int $x) { echo show_value($x), "\n"; }
}
class B {
    function __construct(?int $x) { echo show_value($x), "\n"; }
}

function show($label, $fn) {
    echo $label, ": ";
    try { $fn(); } catch (\TypeError $e) { echo message($e), "\n"; }
}

foreach (["1", 1.0, null, 1, true] as $v) {
    $l = var_export($v, true);
    show("\$f() ?int $l", function () use ($v) { $f = 'f_nint'; $f($v); });
    show("call_user_func ?int $l", fn() => call_user_func('f_nint', $v));
    show("call_user_func_array ?int $l", fn() => call_user_func_array('f_nint', [$v]));
    show("Closure::fromCallable ?int $l", fn() => (Closure::fromCallable('f_nint'))($v));
    show("[\$o,'m'] ?int $l", function () use ($v) { $c = [new A, 'm']; $c($v); });
    show("__invoke ?int $l", function () use ($v) { $o = new A; $o($v); });
    show("new \$c ?int $l", function () use ($v) { $c = 'B'; new $c($v); });
}

foreach ([1.5, "1", 1, true, null] as $v) {
    $l = var_export($v, true);
    show("\$f() int|string $l", function () use ($v) { $f = 'f_union'; $f($v); });
    show("call_user_func int|string $l", fn() => call_user_func('f_union', $v));
    show("call_user_func_array int|string $l", fn() => call_user_func_array('f_union', [$v]));
    show("'A::sm' int|string $l", function () use ($v) { $c = 'A::sm'; $c($v); });
    show("\$f() int|string|null $l", function () use ($v) { $f = 'f_nunion'; $f($v); });
}

foreach ([1, 1.5, "1", null] as $v) {
    $l = var_export($v, true);
    show("\$f() ?float $l", function () use ($v) { $f = 'f_nfloat'; $f($v); });
}

foreach ([[1], "a", null] as $v) {
    $l = var_export($v, true);
    show("\$f() ?array " . gettype($v), function () use ($v) { $f = 'f_arr'; $f($v); });
}

// eval'd code with strict_types is strict
show("eval strict ?int '1'", fn() => eval('declare(strict_types=1); $f = "f_nint"; $f("1");'));
show("eval strict int|string 1.5", fn() => eval('declare(strict_types=1); $f = "f_union"; $f(1.5);'));
