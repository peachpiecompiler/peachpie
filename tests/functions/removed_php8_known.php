<?php
namespace functions\removed_php8_known;

// The functions removed in PHP 8.0 called through call_user_func; see removed_php8.php.
// Known difference, not of the level filter: at 8.x PeachPie returns NULL for a callback naming an undefined function
// (PHP 8: TypeError).

function show($label, $f) {
    try {
        $r = $f();
        echo $label, ": ", var_export($r, true), "\n";
    } catch (\Throwable $e) {
        echo $label, ": ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}

$a = ['x' => 1];
foreach (['each' => [$a], 'is_real' => [1.5], 'get_magic_quotes_runtime' => [], 'ezmlm_hash' => ["user@example.com"], 'hebrevc' => ["abc"]] as $n => $args) {
    show("$n call_user_func_array", function () use ($n, $args) { return call_user_func_array($n, $args); });
}
show("is_real call_user_func", function () { return call_user_func('is_real', 2.0); });
