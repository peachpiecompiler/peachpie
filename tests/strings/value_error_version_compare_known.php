<?php
namespace strings\value_error_version_compare_known;
// Known difference (#1343): the binder picks the 2-argument version_compare() for a dynamic call with a null operator,
// because NULL to string costs more than dropping an argument; PHP 7 reads the null operator as "" and returns true.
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

$op = null;
t("dynamic operator NULL", function () use ($op) { $f = d('version_compare'); return $f("1", "2", $op); });

echo "Done.\n";
