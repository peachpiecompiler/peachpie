<?php
namespace strings\value_error_strrpos;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and strrpos() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'strrpos'; }

t("direct offset 4", function () { return strrpos("abc", "a", 4); });
t("dynamic offset 4", function () { $f = d(); return $f("abc", "a", 4); });
t("direct offset -4", function () { return strrpos("abc", "a", -4); });
t("dynamic offset -4", function () { $f = d(); return $f("abc", "a", -4); });
t("direct offset 3", function () { return strrpos("abc", "a", 3); });
t("dynamic offset 3", function () { $f = d(); return $f("abc", "a", 3); });
t("direct offset -3", function () { return strrpos("abc", "a", -3); });
t("dynamic offset -3", function () { $f = d(); return $f("abc", "a", -3); });
t("direct offset -1", function () { return strrpos("abca", "a", -1); });
t("dynamic offset -1", function () { $f = d(); return $f("abca", "a", -1); });

echo "Done.\n";
