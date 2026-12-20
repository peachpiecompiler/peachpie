<?php
declare(strict_types=1);
// declare(strict_types=1): the calling file decides how arguments convert, for user and library routines

function f_int(int $x) { var_dump($x); }
function f_float(float $x) { var_dump($x); }
function f_string(string $x) { var_dump($x); }
function f_bool(bool $x) { var_dump($x); }
function f_nint(?int $x) { var_dump($x); }
function f_union(int|string $x) { var_dump($x); }

// which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

function values() { return [null, 1, 1.0, 1.5, "1", "abc", true, [1]]; }

foreach (values() as $i => $v) {
    echo "-- #$i\n";
    try { f_int($v); } catch (\TypeError $e) { echo "f_int: ", message($e), "\n"; }
    try { f_float($v); } catch (\TypeError $e) { echo "f_float: ", message($e), "\n"; }
    try { f_string($v); } catch (\TypeError $e) { echo "f_string: ", message($e), "\n"; }
    try { f_bool($v); } catch (\TypeError $e) { echo "f_bool: ", message($e), "\n"; }
    try { f_nint($v); } catch (\TypeError $e) { echo "f_nint: ", message($e), "\n"; }
    try { f_union($v); } catch (\TypeError $e) { echo "f_union: ", message($e), "\n"; }
}

echo "-- literals\n";
try { f_int("1"); } catch (\TypeError $e) { echo "f_int: ", message($e), "\n"; }
try { f_float(1); } catch (\TypeError $e) { echo "f_float: ", message($e), "\n"; }
try { f_string(1); } catch (\TypeError $e) { echo "f_string: ", message($e), "\n"; }

echo "-- library\n";
foreach ([null, 5, "abc"] as $v) {
    try { var_dump(strlen($v)); } catch (\TypeError $e) { echo "strlen: ", message($e), "\n"; }
    try { var_dump(intdiv($v, 1)); } catch (\TypeError $e) { echo "intdiv: ", message($e), "\n"; }
    try { var_dump(round($v)); } catch (\TypeError $e) { echo "round: ", message($e), "\n"; }
}
try { var_dump(strlen(5)); } catch (\TypeError $e) { echo "strlen: ", message($e), "\n"; }
try { var_dump(strlen(null)); } catch (\TypeError $e) { echo "strlen: ", message($e), "\n"; }
try { var_dump(intdiv("7", 2)); } catch (\TypeError $e) { echo "intdiv: ", message($e), "\n"; }
try { var_dump(str_repeat("a", "3")); } catch (\TypeError $e) { echo "str_repeat: ", message($e), "\n"; }
