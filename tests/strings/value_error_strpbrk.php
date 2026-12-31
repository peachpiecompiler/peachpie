<?php
namespace strings\value_error_strpbrk;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and strpbrk() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'strpbrk'; }

t("direct characters empty", function () { return strpbrk("abc", ""); });
t("dynamic characters empty", function () { $f = d(); return $f("abc", ""); });
t("direct characters b", function () { return strpbrk("abc", "b"); });
t("dynamic characters b", function () { $f = d(); return $f("abc", "b"); });

echo "Done.\n";
