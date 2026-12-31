<?php
namespace strings\value_error_str_word_count;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and str_word_count() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'str_word_count'; }

t("direct format 3", function () { return str_word_count("ab cd", 3); });
t("dynamic format 3", function () { $f = d(); return $f("ab cd", 3); });
t("direct format -1", function () { return str_word_count("ab cd", -1); });
t("dynamic format -1", function () { $f = d(); return $f("ab cd", -1); });
t("direct format 3, empty string", function () { return str_word_count("", 3); });
t("dynamic format 3, empty string", function () { $f = d(); return $f("", 3); });
t("direct format 1", function () { return str_word_count("ab cd", 1); });
t("dynamic format 1", function () { $f = d(); return $f("ab cd", 1); });

echo "Done.\n";
