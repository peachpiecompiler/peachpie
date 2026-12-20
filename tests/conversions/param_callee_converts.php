<?php
// #1217: a coercive caller passes the PhpValue argument of a ?int / int $x = null parameter unchanged;
// the routine converts it on entry. Every message is raised exactly once, by the callee.
// E_DEPRECATED is not reported: PeachPie does not raise the PHP 8.1+ float-to-int deprecation yet (#1214).
// At 7.x PeachPie does not raise the "non well formed numeric value" notice for "3abc" yet (#1234), so the lang-7.4 expect fails on it.
error_reporting(E_ALL & ~E_DEPRECATED);

$messages = 0;
set_error_handler(function ($no, $str) use (&$messages) { $messages++; echo "  [message] ", $str, "\n"; return true; }, E_ALL & ~E_DEPRECATED);

function show($r) {
    if (is_float($r)) { echo "float ", $r, "\n"; } else { var_dump($r); }
}

function t($label, callable $c) {
    global $messages;
    $messages = 0;
    echo $label, ": ";
    try {
        show($c());
    } catch (\TypeError $e) {
        echo get_class($e), "\n";
    }
    echo "  messages: ", $messages, "\n";
}

function f(?int $x) { return $x; }
function h(int $x = null) { return $x; }
function d(?int $x = 5) { return $x; }
function df(?float $x = 5) { return $x; }
function unused(?int $x) { return "unused"; }
function gen(?int $x) { yield $x; }
function opt(?int $x, $y = 1, ?int $z = null) { return $x; }

class C {
    public $v;
    function __construct(?int $v = null) { $this->v = $v; }
    function m(?int $x) { return $x; }
    static function s(?int $x) { return $x; }
}
trait T { function tm(?int $x) { return $x; } }
class D { use T; }
interface I { function im(?int $x); }
class E implements I { function im(?int $x) { return $x; } }
class P { function pm(?int $x = 7) { return $x; } }
class Q extends P {}

echo "== literals\n";
t('f("5")', function () { return f("5"); });
t('f("3abc")', function () { return f("3abc"); });
t('f(3.5)', function () { return f(3.5); });
t('f(null)', function () { return f(null); });
t('h(null)', function () { return h(null); });
t('h("5")', function () { return h("5"); });
t('d()', function () { return d(); });
t('df()', function () { return df(); });
t('Q::pm()', function () { return (new Q)->pm(); });
t('new C', function () { return (new C)->v; });

foreach (["5", "3abc", 3.5, true, null, "abc"] as $v) {
    echo "== ", var_export($v, true), "\n";
    t("f", function () use ($v) { return f($v); });
    t("h", function () use ($v) { return h($v); });
    t("unused", function () use ($v) { return unused($v); });
    t("generator", function () use ($v) { foreach (gen($v) as $r) return $r; });
    t("optional overload", function () use ($v) { return opt($v); });
    t("spread", function () use ($v) { $args = [$v]; return f(...$args); });
    t("constructor", function () use ($v) { return (new C($v))->v; });
    t("method", function () use ($v) { return (new C)->m($v); });
    t("static method", function () use ($v) { return C::s($v); });
    t("trait method", function () use ($v) { return (new D)->tm($v); });
    t("interface method", function () use ($v) { return (new E)->im($v); });
    t("inherited method", function () use ($v) { return (new Q)->pm($v); });
    t("closure", function () use ($v) { $c = function (?int $x) { return $x; }; return $c($v); });
}
