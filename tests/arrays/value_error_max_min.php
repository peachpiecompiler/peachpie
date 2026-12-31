<?php
namespace arrays\value_error_max_min;
// An empty array: PHP 8 throws ValueError, PHP 7 raises E_WARNING and max()/min() return false.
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
function untyped() { return []; }

t("direct max []", function () { return max([]); });
t("dynamic max []", function () { $f = d('max'); return $f([]); });
t("direct min []", function () { return min([]); });
t("dynamic min []", function () { $f = d('min'); return $f([]); });
t("direct max of an untyped empty array", function () { return max(untyped()); });
t("direct min of an untyped empty array", function () { return min(untyped()); });
t("direct max [1, 3, 2]", function () { return max([1, 3, 2]); });
t("dynamic max [1, 3, 2]", function () { $f = d('max'); return $f([1, 3, 2]); });
t("direct min [1, 3, 2]", function () { return min([1, 3, 2]); });
t("dynamic min [1, 3, 2]", function () { $f = d('min'); return $f([1, 3, 2]); });

echo "Done.\n";
