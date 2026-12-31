<?php
namespace arrays\value_error_array_pad;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and array_pad() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'array_pad'; }

t("direct length 99999999999", function () { return array_pad([1], 99999999999, 0); });
t("dynamic length 99999999999", function () { $f = d(); return $f([1], 99999999999, 0); });
t("direct length -99999999999", function () { return array_pad([1], -99999999999, 0); });
t("dynamic length -99999999999", function () { $f = d(); return $f([1], -99999999999, 0); });
t("direct length PHP_INT_MIN", function () { return array_pad([1], PHP_INT_MIN, 0); });
t("dynamic length PHP_INT_MIN", function () { $f = d(); return $f([1], PHP_INT_MIN, 0); });
t("direct length 3", function () { return array_pad([1], 3, 0); });
t("dynamic length 3", function () { $f = d(); return $f([1], 3, 0); });
t("direct length -3", function () { return array_pad([1], -3, 0); });
t("dynamic length -3", function () { $f = d(); return $f([1], -3, 0); });

echo "Done.\n";
