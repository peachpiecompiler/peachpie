<?php
namespace strings\value_error_mb_substr_count;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and mb_substr_count() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'mb_substr_count'; }

t("direct empty needle", function () { return mb_substr_count("abcb", ""); });
t("dynamic empty needle", function () { $f = d(); return $f("abcb", ""); });
t("direct needle b", function () { return mb_substr_count("abcb", "b"); });
t("dynamic needle b", function () { $f = d(); return $f("abcb", "b"); });

echo "Done.\n";
