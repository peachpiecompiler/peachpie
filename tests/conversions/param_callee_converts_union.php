<?php
// #1217: a coercive caller passes the PhpValue argument of an int|string parameter unchanged;
// the routine converts it on entry. Every message is raised exactly once, by the callee.
// A literal g(null) is left out: PeachPie rejects it at compile time (#1224); null is passed through a variable below.
// E_DEPRECATED is not reported: PeachPie does not raise the PHP 8.1+ float-to-int deprecation yet (#1214).
error_reporting(E_ALL & ~E_DEPRECATED);

$messages = 0;
set_error_handler(function ($no, $str) use (&$messages) { $messages++; echo "  [message] ", $str, "\n"; return true; }, E_ALL & ~E_DEPRECATED);

function t($label, callable $c) {
    global $messages;
    $messages = 0;
    echo $label, ": ";
    try {
        var_dump($c());
    } catch (\TypeError $e) {
        echo get_class($e), "\n";
    }
    echo "  messages: ", $messages, "\n";
}

function g(int|string $x) { return $x; }
function gd(int|string $x = 7) { return $x; }
function gn(int|string|null $x) { return $x; }

echo "== literals\n";
t('g(5)', function () { return g(5); });
t('g(true)', function () { return g(true); });
t('g(3.5)', function () { return g(3.5); });
t('gd()', function () { return gd(); });

foreach (["5", "3abc", 3.5, 2.0, true, null, [1]] as $v) {
    echo "== ", var_export($v, true), "\n";
    t("g", function () use ($v) { return g($v); });
    t("g spread", function () use ($v) { $args = [$v]; return g(...$args); });
    t("gn", function () use ($v) { return gn($v); });
}
