<?php
namespace arrays\value_error_null_array_known;
// A null array argument: PHP 8 throws a TypeError (#1200), PHP 7 warns and returns NULL.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

t("direct array_combine(null, [])", function () { return array_combine(null, []); });
t("direct array_pad(null, 2, 0)", function () { return array_pad(null, 2, 0); });

$f = 'array_combine';
t("dynamic array_combine(null, [])", function () use ($f) { return $f(null, []); });
$f = 'array_pad';
t("dynamic array_pad(null, 2, 0)", function () use ($f) { return $f(null, 2, 0); });

echo "Done.\n";
