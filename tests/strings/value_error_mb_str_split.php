<?php
namespace strings\value_error_mb_str_split;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and mb_str_split() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'mb_str_split'; }

t("direct length 0", function () { return mb_str_split("abc", 0); });
t("dynamic length 0", function () { $f = d(); return $f("abc", 0); });
t("direct length 2", function () { return mb_str_split("abc", 2); });
t("dynamic length 2", function () { $f = d(); return $f("abc", 2); });

echo "Done.\n";
