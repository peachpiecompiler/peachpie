<?php
namespace arrays\value_error_array_rand;
// An invalid argument value: PHP 8 throws ValueError, PHP 7 raises E_WARNING and array_rand() returns NULL.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'array_rand'; }

t("direct num 0", function () { return array_rand([1, 2], 0); });
t("dynamic num 0", function () { $f = d(); return $f([1, 2], 0); });
t("direct num 5", function () { return array_rand([1, 2], 5); });
t("dynamic num 5", function () { $f = d(); return $f([1, 2], 5); });
t("direct num -1", function () { return array_rand([1, 2], -1); });
t("dynamic num -1", function () { $f = d(); return $f([1, 2], -1); });
t("direct empty array", function () { return array_rand([]); });
t("dynamic empty array", function () { $f = d(); return $f([]); });
t("direct empty array, num 0", function () { return array_rand([], 0); });
t("dynamic empty array, num 0", function () { $f = d(); return $f([], 0); });
// valid calls print what does not depend on the random choice
t("direct num 1", function () { return is_int(array_rand([1, 2])); });
t("dynamic num 1", function () { $f = d(); return is_int($f([1, 2])); });
t("direct num 2", function () { return array_rand([1, 2], 2); });
t("dynamic num 2", function () { $f = d(); return $f([1, 2], 2); });

echo "Done.\n";
