<?php
namespace N;
// The result of a library call whose argument does not convert (PHP 7: the warning, the routine is not called, NULL),
// passed to a by-reference parameter, where the library call is a call site.
// The notice "Only variables should be passed by reference" is not printed: PeachPie does not raise it.
set_error_handler(function ($no, $str) { if ($no != E_NOTICE) echo "[$no] $str\n"; return true; });
$php7 = !is_numeric("1 "); // the language level ("1 " is numeric since PHP 8)

function f(&$x) { var_dump($x); }
if (rand(0, 1) > 5) { function strlen($s) { return 7; } } // never declared: strlen() falls back to the global one at run time

function t(string $label, callable $g) {
    global $php7;
    echo $label, ": ";
    try {
        $g();
    } catch (\Throwable $e) {
        echo get_class($e), $php7 ? ": " . $e->getMessage() : "", "\n";
    }
}

t("namespace fallback", function () { f(strlen([1])); });
t("unpacked", function () { f(\strlen(...[[1]])); });
t("ok", function () { f(strlen("ab")); });

echo "Done.\n";
