<?php
namespace N;
// The result of a library call whose argument does not convert (PHP 7: the warning, the routine is not called, NULL),
// passed to a by-reference parameter, where the library call is a call site. Run at 7.4 only: at 8.x the TypeError
// message lacks PHP's "strlen(): Argument #1 ($string)" prefix (#1269), see library_param_byref_result_known.php.
// The notice "Only variables should be passed by reference" is not printed: PeachPie does not raise it (#1328).
set_error_handler(function ($no, $str) { if ($str != "Only variables should be passed by reference") echo "[$no] $str\n"; return true; });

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
t("ok", function () { f(strlen("ab")); });

echo "Done.\n";
