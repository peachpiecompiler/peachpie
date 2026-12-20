<?php
// #1204: a parameter whose declared type is narrower than PhpValue (?int, int $x = null, int|string, ?string)
// is converted on entry by the routine itself, in every call path.

function f_nint(?int $x) { var_dump($x); }
function f_intnull(int $x = null) { var_dump($x); }
function f_union(int|string $x) { var_dump($x); }
function f_nstring(?string $x) { var_dump($x); }

// the message without PHP's ", called in <path> on line N" (machine-specific)
function message($e) { return explode(', called in ', $e->getMessage())[0]; }

function show($label, $callable, $value) {
    echo $label, ": ";
    try {
        $callable($value);
    } catch (\TypeError $e) {
        echo get_class($e), ": ", message($e), "\n";
    }
}

$values = [null, 1, "5", " 7", "1.0", 1.5, 2.0, true, false, "abc", [1], new stdClass];

foreach (['f_nint', 'f_intnull', 'f_union', 'f_nstring'] as $fn) {
    echo "== $fn\n";
    foreach ($values as $i => $v) {
        echo "-- #$i\n";
        // direct call
        echo "direct: ";
        try {
            switch ($fn) {
                case 'f_nint': f_nint($v); break;
                case 'f_intnull': f_intnull($v); break;
                case 'f_union': f_union($v); break;
                case 'f_nstring': f_nstring($v); break;
            }
        } catch (\TypeError $e) {
            echo get_class($e), ": ", message($e), "\n";
        }
        show('$f()', $fn, $v);
        show('call_user_func', function ($v) use ($fn) { call_user_func($fn, $v); }, $v);
        show('array_map', function ($v) use ($fn) { array_map($fn, [$v]); }, $v);
    }
}
