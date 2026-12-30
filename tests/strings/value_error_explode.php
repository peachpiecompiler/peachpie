<?php
namespace strings\value_error_explode;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and explode() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'explode'; }

t("direct separator empty", function () { return explode("", "a,b"); });
t("dynamic separator empty", function () { $f = d(); return $f("", "a,b"); });
t("direct separator ,", function () { return explode(",", "a,b"); });
t("dynamic separator ,", function () { $f = d(); return $f(",", "a,b"); });

echo "Done.\n";
