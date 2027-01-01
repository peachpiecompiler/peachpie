<?php
namespace math\value_error_base_convert;
// A base outside 2..36: PHP 8 throws ValueError, PHP 7 raises E_WARNING and base_convert() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function d(string $f) { return $f; }

t("direct from base 1", function () { return base_convert("1", 1, 10); });
t("dynamic from base 1", function () { $f = d('base_convert'); return $f("1", 1, 10); });
t("direct to base 37", function () { return base_convert("1", 10, 37); });
t("dynamic to base 37", function () { $f = d('base_convert'); return $f("1", 10, 37); });
t("direct from base 0", function () { return base_convert("1", 0, 37); });
t("dynamic from base 0", function () { $f = d('base_convert'); return $f("1", 0, 37); });
t("direct valid", function () { return base_convert("ff", 16, 2); });
t("dynamic valid", function () { $f = d('base_convert'); return $f("ff", 16, 2); });
t("direct valid 36", function () { return base_convert("zz", 36, 10); });
t("dynamic valid 36", function () { $f = d('base_convert'); return $f("zz", 36, 10); });

echo "Done.\n";
