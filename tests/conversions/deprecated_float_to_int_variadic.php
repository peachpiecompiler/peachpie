<?php
namespace conversions\deprecated_float_to_int_variadic;

// #1214: a typed variadic parameter converts each argument like any other int parameter:
// a fractional float or float-string raises E_DEPRECATED (PHP 8.1+), a non-numeric string is a TypeError.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_DEPRECATED ? "deprecated" : $no, "] ", $str, "\n";
    return true;
});

function fv(int ...$x) { return $x; }

var_dump(fv(1, 2.5, "3.5", "4"));

try {
    var_dump(fv(1, "abc"));
} catch (\TypeError $e) {
    echo "TypeError\n";
}

echo "Done.\n";
