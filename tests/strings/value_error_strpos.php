<?php
namespace strings\value_error_strpos;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and strpos() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'strpos'; }

t("direct offset 4", function () { return strpos("abc", "a", 4); });
t("dynamic offset 4", function () { $f = d(); return $f("abc", "a", 4); });
t("direct offset -4", function () { return strpos("abc", "a", -4); });
t("dynamic offset -4", function () { $f = d(); return $f("abc", "a", -4); });
t("direct offset 1, empty haystack", function () { return strpos("", "a", 1); });
t("dynamic offset 1, empty haystack", function () { $f = d(); return $f("", "a", 1); });
t("direct offset 3", function () { return strpos("abc", "a", 3); });
t("dynamic offset 3", function () { $f = d(); return $f("abc", "a", 3); });
t("direct offset -1", function () { return strpos("abc", "c", -1); });
t("dynamic offset -1", function () { $f = d(); return $f("abc", "c", -1); });
t("direct offset -3", function () { return strpos("abc", "a", -3); });
t("dynamic offset -3", function () { $f = d(); return $f("abc", "a", -3); });

echo "Done.\n";
