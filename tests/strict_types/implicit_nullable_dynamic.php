<?php
declare(strict_types=1);
// a parameter with a default value of null is nullable: int $x = null is ?int, also in calls of a callable value from a strict file, #1229

function f(int $x = null) { var_dump($x); }

function show($label, $fn) {
    echo $label, ": ";
    try { $fn(); } catch (\TypeError $e) { echo get_class($e), "\n"; }
}

foreach (["1", 1.0, null, 1] as $v) {
    $l = var_export($v, true);
    show("\$f() $l", function () use ($v) { $f = 'f'; $f($v); });
    show("call_user_func $l", function () use ($v) { call_user_func('f', $v); });
}
show("\$f() no argument", function () { $f = 'f'; $f(); });
