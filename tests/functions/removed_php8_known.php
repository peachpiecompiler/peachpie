<?php
namespace functions\removed_php8_known;

// Functions removed in PHP 8.0 through call_user_func and call_user_func_array; see removed_php8.php.
// Known difference at 8.x: call_user_func(_array) with a callback naming an undefined function returns NULL (PHP 8: TypeError) (#1321).

function show($label, $f) {
    try {
        $r = $f();
        echo $label, ": ", var_export($r, true), "\n";
    } catch (\Throwable $e) {
        echo $label, ": ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}

show("is_real call_user_func", function () { return call_user_func('is_real', 2.0); });
show("each call_user_func", function () { return call_user_func('each', ['x' => 1]); });

$calls = ['each' => [['x' => 1]], 'is_real' => [1.5], 'get_magic_quotes_runtime' => [], 'ezmlm_hash' => ["user@example.com"], 'hebrevc' => ["abc"]];
foreach ($calls as $n => $args) {
    show("$n call_user_func_array", function () use ($n, $args) { return call_user_func_array($n, $args); });
}
