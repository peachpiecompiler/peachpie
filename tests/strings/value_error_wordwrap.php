<?php
namespace strings\value_error_wordwrap;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and wordwrap() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'wordwrap'; }

t("direct break empty", function () { return wordwrap("ab cd", 2, ""); });
t("dynamic break empty", function () { $f = d(); return $f("ab cd", 2, ""); });
t("direct width 0 and cut", function () { return wordwrap("ab cd", 0, "\n", true); });
t("dynamic width 0 and cut", function () { $f = d(); return $f("ab cd", 0, "\n", true); });
t("direct width 0", function () { return wordwrap("ab cd", 0, "\n"); });
t("dynamic width 0", function () { $f = d(); return $f("ab cd", 0, "\n"); });
t("direct width 2 and cut", function () { return wordwrap("abcd", 2, "|", true); });
t("dynamic width 2 and cut", function () { $f = d(); return $f("abcd", 2, "|", true); });

echo "Done.\n";
