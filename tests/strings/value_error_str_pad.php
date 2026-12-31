<?php
namespace strings\value_error_str_pad;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and str_pad() returns NULL.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'str_pad'; }

t("direct pad_string empty", function () { return str_pad("a", 5, ""); });
t("dynamic pad_string empty", function () { $f = d(); return $f("a", 5, ""); });
t("direct pad_string empty, short length", function () { return str_pad("abc", 2, ""); });
t("dynamic pad_string empty, short length", function () { $f = d(); return $f("abc", 2, ""); });
t("direct pad_type 7", function () { return str_pad("a", 5, " ", 7); });
t("dynamic pad_type 7", function () { $f = d(); return $f("a", 5, " ", 7); });
t("direct pad_type -1", function () { return str_pad("a", 5, " ", -1); });
t("dynamic pad_type -1", function () { $f = d(); return $f("a", 5, " ", -1); });
t("direct pad_type BOTH", function () { return str_pad("a", 5, "-", STR_PAD_BOTH); });
t("dynamic pad_type BOTH", function () { $f = d(); return $f("a", 5, "-", STR_PAD_BOTH); });

echo "Done.\n";
