<?php
namespace arrays\value_error_array_chunk;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and array_chunk() returns NULL.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'array_chunk'; }

t("direct length 0", function () { return array_chunk([1, 2], 0); });
t("dynamic length 0", function () { $f = d(); return $f([1, 2], 0); });
t("direct length -1", function () { return array_chunk([1, 2], -1); });
t("dynamic length -1", function () { $f = d(); return $f([1, 2], -1); });
t("direct length 1", function () { return array_chunk([1, 2], 1); });
t("dynamic length 1", function () { $f = d(); return $f([1, 2], 1); });

echo "Done.\n";
