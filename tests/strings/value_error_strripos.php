<?php
namespace strings\value_error_strripos;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and strripos() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'strripos'; }

t("direct offset 4", function () { return strripos("abc", "A", 4); });
t("dynamic offset 4", function () { $f = d(); return $f("abc", "A", 4); });
t("direct offset -4", function () { return strripos("abc", "A", -4); });
t("dynamic offset -4", function () { $f = d(); return $f("abc", "A", -4); });
t("direct offset 3", function () { return strripos("abc", "A", 3); });
t("dynamic offset 3", function () { $f = d(); return $f("abc", "A", 3); });
t("direct offset -3", function () { return strripos("abc", "A", -3); });
t("dynamic offset -3", function () { $f = d(); return $f("abc", "A", -3); });

echo "Done.\n";
