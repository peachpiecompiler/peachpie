<?php
declare(strict_types=1);
// calls of a callable value from a strict file check ?int / ?float parameters (CLR type PhpValue), #1229; PHP 7.4 and 8.x

function show_value($x) {
    if (is_int($x)) return "int($x)";
    if (is_float($x)) return "float(" . var_export($x, true) . ")";
    if (is_string($x)) return "string(\"$x\")";
    if ($x === null) return "NULL";
    return gettype($x);
}
// which value made it throw; PHP 7.4 says "bool given" where PHP 8 says "true given" or "false given" (7.x wording: #1230), so both are read as "bool"
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " (" . strtr($m[1], ["true" => "bool", "false" => "bool"]) . ")" : ""); }

function f_nint(?int $x) { echo show_value($x), "\n"; }
function f_nfloat(?float $x) { echo show_value($x), "\n"; }
class A {
    function m(?int $x) { echo show_value($x), "\n"; }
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
    show("call_user_func ?int $l", function () use ($v) { call_user_func('f_nint', $v); });
    show("call_user_func_array ?int $l", function () use ($v) { call_user_func_array('f_nint', [$v]); });
    show("Closure::fromCallable ?int $l", function () use ($v) { (Closure::fromCallable('f_nint'))($v); });
    show("[\$o,'m'] ?int $l", function () use ($v) { $c = [new A, 'm']; $c($v); });
    show("new \$c ?int $l", function () use ($v) { $c = 'B'; new $c($v); });
}

foreach ([1, "1", null] as $v) {
    $l = var_export($v, true);
    show("\$f() ?float $l", function () use ($v) { $f = 'f_nfloat'; $f($v); });
}

show("eval ?int '1'", function () { eval('$f = "f_nint"; $f("1");'); });
