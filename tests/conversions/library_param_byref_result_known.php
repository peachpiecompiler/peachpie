<?php
namespace N;
// Where library_param_php7_byref_result.php differs from PHP: the TypeError message at 8.x lacks the
// "strlen(): Argument #1 ($string)" prefix (#1269); the notice "Only variables should be passed by reference"
// is not raised (#1328), so this handler prints every error.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function f(&$x) { var_dump($x); }
if (rand(0, 1) > 5) { function strlen($s) { return 7; } } // never declared: strlen() falls back to the global one at run time

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        $g();
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

t("namespace fallback", function () { f(strlen([1])); });
t("unpacked", function () { f(\strlen(...[[1]])); });
t("not a variable", function () { f(strlen("ab")); });

echo "Done.\n";
