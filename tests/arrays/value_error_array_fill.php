<?php
namespace arrays\value_error_array_fill;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and array_fill() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'array_fill'; }

t("direct count -1", function () { return array_fill(0, -1, 1); });
t("dynamic count -1", function () { $f = d(); return $f(0, -1, 1); });
t("direct count 0", function () { return array_fill(5, 0, 1); });
t("dynamic count 0", function () { $f = d(); return $f(5, 0, 1); });
t("direct count 2", function () { return array_fill(5, 2, "x"); });
t("dynamic count 2", function () { $f = d(); return $f(5, 2, "x"); });

echo "Done.\n";
