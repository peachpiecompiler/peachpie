<?php
namespace strings\value_error_substr_count;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and substr_count() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'substr_count'; }

t("direct needle empty", function () { return substr_count("abc", ""); });
t("dynamic needle empty", function () { $f = d(); return $f("abc", ""); });
t("direct offset 4", function () { return substr_count("abc", "a", 4); });
t("dynamic offset 4", function () { $f = d(); return $f("abc", "a", 4); });
t("direct offset -4", function () { return substr_count("abc", "a", -4); });
t("dynamic offset -4", function () { $f = d(); return $f("abc", "a", -4); });
t("direct offset 1, empty haystack", function () { return substr_count("", "a", 1); });
t("dynamic offset 1, empty haystack", function () { $f = d(); return $f("", "a", 1); });
t("direct length 4", function () { return substr_count("abc", "a", 0, 4); });
t("dynamic length 4", function () { $f = d(); return $f("abc", "a", 0, 4); });
t("direct length -4", function () { return substr_count("abc", "a", 0, -4); });
t("dynamic length -4", function () { $f = d(); return $f("abc", "a", 0, -4); });
t("direct length -3 after offset 1", function () { return substr_count("abc", "a", 1, -3); });
t("dynamic length -3 after offset 1", function () { $f = d(); return $f("abc", "a", 1, -3); });
t("direct offset 1 length -1", function () { return substr_count("abca", "a", 1, -1); });
t("dynamic offset 1 length -1", function () { $f = d(); return $f("abca", "a", 1, -1); });
t("direct offset 0 length 0", function () { return substr_count("abc", "a", 0, 0); });
t("dynamic offset 0 length 0", function () { $f = d(); return $f("abc", "a", 0, 0); });

echo "Done.\n";
