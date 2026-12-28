<?php
namespace functions\removed_php8;

// Functions removed in PHP 8.0 ([PhpLanguageVersion(null, "7.4")], read by the compiler only): declared at 7.x, undefined at 8.x.
// The rows here match PHP at both levels: each() and create_function() are alone in their functions containers,
// so a module compiled at 8.x does not import those containers at all.
// The other 11 share a container with PHP 8 functions, which the runtime declares whole; they are in removed_php8_known.php.

function show($label, $f) {
    try {
        $r = $f();
        echo $label, ": ", var_export($r, true), "\n";
    } catch (\Throwable $e) {
        echo $label, ": ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}

foreach (['each', 'create_function'] as $n) {
    echo $n, ": function_exists ", var_export(function_exists($n), true), ", is_callable ", var_export(is_callable($n), true), "\n";
}
echo "function_exists literal: ", var_export(function_exists('each'), true), "\n";

$a = ['x' => 1];
show("each direct", function () use ($a) { return \each($a); });
$n = 'each';
show("each by variable", function () use ($n, $a) { return $n($a); });

// a function still in PHP 8 is unaffected
show("is_float direct", function () { return \is_float(1.5); });
