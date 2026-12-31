<?php
namespace strings\value_error_count_chars;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and count_chars() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'count_chars'; }

t("direct mode 5", function () { return count_chars("abc", 5); });
t("dynamic mode 5", function () { $f = d(); return $f("abc", 5); });
t("direct mode -1", function () { return count_chars("abc", -1); });
t("dynamic mode -1", function () { $f = d(); return $f("abc", -1); });
t("direct mode 3", function () { return count_chars("abc", 3); });
t("dynamic mode 3", function () { $f = d(); return $f("abc", 3); });

echo "Done.\n";
