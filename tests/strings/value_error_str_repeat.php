<?php
namespace strings\value_error_str_repeat;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and str_repeat() returns NULL.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function d() { return 'str_repeat'; }

t("direct -1", function () { return str_repeat("ab", -1); });
t("dynamic -1", function () { $f = d(); return $f("ab", -1); });
t("direct 0", function () { return str_repeat("ab", 0); });
t("dynamic 0", function () { $f = d(); return $f("ab", 0); });
t("direct 2", function () { return str_repeat("ab", 2); });
t("dynamic 2", function () { $f = d(); return $f("ab", 2); });

echo "Done.\n";
