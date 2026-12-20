<?php
declare(strict_types=1);
// call_user_func(_array) from a strict file: strict when the name resolves to the global function at compile time

namespace {
    function f(int $x) { var_dump($x); }
    // which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
    function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

    echo "-- global code\n";
    try { call_user_func('f', "1"); } catch (\TypeError $e) { echo message($e), "\n"; }
    try { call_user_func_array('f', ["1"]); } catch (\TypeError $e) { echo message($e), "\n"; }
    try { var_dump(call_user_func('strlen', 1)); } catch (\TypeError $e) { echo message($e), "\n"; }
    echo "-- \$c = 'call_user_func'\n";
    $c = 'call_user_func';
    try { $c('f', "1"); } catch (\TypeError $e) { echo message($e), "\n"; }
}

namespace N {
    echo "-- \\call_user_func\n";
    try { \call_user_func('f', "1"); } catch (\TypeError $e) { echo \message($e), "\n"; }
    echo "-- unqualified in a namespace\n";
    try { call_user_func('f', "1"); } catch (\TypeError $e) { echo \message($e), "\n"; }
    try { call_user_func_array('f', ["1"]); } catch (\TypeError $e) { echo \message($e), "\n"; }
}

namespace M {
    use function call_user_func;
    echo "-- use function\n";
    try { call_user_func('f', "1"); } catch (\TypeError $e) { echo \message($e), "\n"; }
}
