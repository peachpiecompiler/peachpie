<?php
// TypeError of a declared union type (PHP 8.0+), worded by the runtime from the routine's metadata; direct and dynamic calls.
// PHP adds ", called in FILE on line N" when user code calls the routine; PeachPie does not (the callee does not know its caller), so it is cut off here.
function u(int|string $x) { return $x; }
function uc(\stdClass|int $x) { return $x; }
function ru($v): int|string { return $v; }
class A { function m(int|bool $x) { return $x; } }

function t($label, $fn) {
    try { $fn(); echo "$label: no error\n"; }
    catch (\TypeError $e) { echo "$label: ", explode(', called in ', $e->getMessage())[0], "\n"; }
}

$a = [];
t("int|string", function () use ($a) { u($a); });
t("int|string dynamic", function () use ($a) { call_user_func('u', $a); });
t("class|int", function () use ($a) { uc($a); });
t("class|int dynamic", function () use ($a) { call_user_func('uc', $a); });
t("method int|bool", function () use ($a) { (new A)->m($a); });
t("method int|bool dynamic", function () use ($a) { call_user_func([new A, 'm'], $a); });
t("return int|string", function () { ru([]); });
t("return int|string dynamic", function () { call_user_func('ru', []); });
