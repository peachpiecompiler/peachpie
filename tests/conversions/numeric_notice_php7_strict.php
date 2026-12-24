<?php
declare(strict_types=1);
namespace conversions\numeric_notice_php7_strict;

// #1234, #1263: strict_types: a leading-numeric string is a TypeError for int and float, without the PHP 7 notice.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_NOTICE ? "notice" : $no, "] ", $str, "\n";
    return true;
});

function t($label, callable $c) {
    echo $label, "\n";
    try {
        var_dump($c());
    } catch (\TypeError $e) {
        echo "  TypeError\n";
    }
}

function fi(int $x) { return $x; }
function ff(float $x) { return $x; }
function ri($v): int { return $v; }

foreach (["42abc", "42 ", "1.5abc", "42"] as $v) {
    echo "-- ", var_export($v, true), "\n";
    t("int", function () use ($v) { return fi($v); });
    t("float", function () use ($v) { return ff($v); });
    t("return int", function () use ($v) { return ri($v); });
    t("str_repeat", function () use ($v) { return str_repeat("a", $v); });
    t("sqrt", function () use ($v) { return sqrt($v); });
}
t("literal", function () { return fi("3abc"); });

echo "Done.\n";
