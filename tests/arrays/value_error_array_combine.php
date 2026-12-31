<?php
namespace arrays\value_error_array_combine;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and array_combine() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'array_combine'; }

t("direct lengths differ", function () { return array_combine([1, 2], [1]); });
t("dynamic lengths differ", function () { $f = d(); return $f([1, 2], [1]); });
t("direct both empty", function () { return array_combine([], []); });
t("dynamic both empty", function () { $f = d(); return $f([], []); });
t("direct same length", function () { return array_combine(["a", "b"], [1, 2]); });
t("dynamic same length", function () { $f = d(); return $f(["a", "b"], [1, 2]); });

echo "Done.\n";
