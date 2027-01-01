<?php
namespace functions\value_error_func_get_arg;
// A position out of range: PHP 8 throws ValueError, PHP 7 raises E_WARNING and func_get_arg() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function f($position) { return func_get_arg($position); }

t("not passed", function () { return f(5); });
t("negative", function () { return f(-1); });
t("passed", function () { return f(0); });
t("last passed", function () { return f(1, 'b'); });

echo "Done.\n";
