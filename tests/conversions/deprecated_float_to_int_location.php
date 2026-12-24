<?php
namespace conversions\deprecated_float_to_int_location;

// #1214, #1260: the file and line an E_DEPRECATED handler receives for an implicit float to int conversion.

set_error_handler(function ($no, $str, $file, $line) {
    echo basename($file), ":", $line, ": ", $str, "\n";
    return true;
});

function fi(int $x) { return $x; }
function ri($v): int {
    return $v;
}

$v = 1.5;
fi($v);
fi(
    "2.5"
);
ri($v);
str_repeat("a", $v);

echo "Done.\n";
