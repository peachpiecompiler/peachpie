<?php
namespace N { function h(int $x) { return $x; } }
namespace {
// TypeError of a declared parameter or return type, worded by the runtime from the routine's metadata; direct and dynamic calls.
// PHP adds ", called in FILE on line N" when user code calls the routine; PeachPie does not (the callee does not know its caller), so it is cut off here.
function f(int $x) { return $x; }
function n(?int $x) { return $x; }
function o(\stdClass $x) { return $x; }
function on(?\stdClass $x = null) { return $x; }
function g(int $x, $y = [1]) { return $x; }
function r($v): int { return $v; }
function rn($v): ?int { return $v; }
class A {
    function __construct(int $x = 0) {}
    function m(int $x) { return $x; }
    static function s(int $x) { return $x; }
}
trait T {
    function t(int $x) { return $x; }
    function tn(?int $x) { return $x; }
    function tr($v): ?int { return $v; }
    function self_call($v) { return $this->t($v); }
}
class B { use T; }

function t($label, $fn) {
    try { $fn(); echo "$label: no error\n"; }
    catch (\TypeError $e) { echo "$label: ", explode(', called in ', $e->getMessage())[0], "\n"; }
}

$a = [];
t("function", function () use ($a) { f($a); });
t("function dynamic", function () use ($a) { $n = 'f'; $n($a); });
t("namespaced function", function () use ($a) { \N\h($a); });
t("namespaced function dynamic", function () use ($a) { $n = 'N\h'; $n($a); });
t("instance method", function () use ($a) { (new A)->m($a); });
t("instance method dynamic", function () use ($a) { $o = new A; $m = 'm'; $o->$m($a); });
t("static method", function () use ($a) { A::s($a); });
t("static method dynamic", function () use ($a) { $c = 'A'; $c::s($a); });
t("constructor", function () use ($a) { new A($a); });
t("constructor dynamic", function () use ($a) { $c = 'A'; new $c($a); });
t("trait method", function () use ($a) { (new B)->t($a); });
t("trait method dynamic", function () use ($a) { $o = new B; $m = 't'; $o->$m($a); });
t("trait method from the trait", function () use ($a) { (new B)->self_call($a); });
t("trait method ?int", function () use ($a) { (new B)->tn($a); });
t("trait method ?int dynamic", function () use ($a) { call_user_func([new B, 'tn'], $a); });
t("trait method return", function () { (new B)->tr("abc"); });
t("omitted default", function () use ($a) { g($a); });
t("omitted default dynamic", function () use ($a) { $n = 'g'; $n($a); });
t("?int", function () use ($a) { n($a); });
t("?int dynamic", function () use ($a) { call_user_func('n', $a); });
t("class", function () use ($a) { o($a); });
t("class dynamic", function () use ($a) { call_user_func('o', $a); });
t("?class", function () use ($a) { on($a); });
t("?class dynamic", function () use ($a) { call_user_func('on', $a); });
t("return", function () { r("abc"); });
t("return dynamic", function () { call_user_func('r', "abc"); });
t("return ?int", function () { rn("abc"); });
}
