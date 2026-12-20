<?php
declare(strict_types=1);
// declare(strict_types=1): the declaring file decides how return values convert

// which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

function r_int($v): int { return $v; }
function r_float($v): float { return $v; }
function r_string($v): string { return $v; }
function r_nint($v): ?int { return $v; }

foreach ([null, 1, 1.5, "1", "abc", true] as $i => $v) {
    echo "-- #$i\n";
    foreach (['r_int', 'r_float', 'r_string', 'r_nint'] as $fn) {
        try { var_dump($fn($v)); } catch (\TypeError $e) { echo "$fn: ", message($e), "\n"; }
    }
}
