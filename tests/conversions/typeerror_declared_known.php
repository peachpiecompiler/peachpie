<?php
// TypeError of a declared type of a closure; PHP 8.4 names it {closure:FILE:LINE}, PeachPie {closure}. The file is printed as FILE.
function t($label, $fn) {
    try { $fn(); echo "$label: no error\n"; }
    catch (\TypeError $e) { echo "$label: ", str_replace(__FILE__, 'FILE', explode(', called in ', $e->getMessage())[0]), "\n"; }
}

$a = [];
$y = 1;
$c = function (int $x) use ($y) { return $x; };
t("closure with use()", function () use ($a, $c) { $c($a); });
t("closure with use() dynamic", function () use ($a, $c) { call_user_func($c, $a); });
t("closure return", function () use ($y) { $r = function ($v) use ($y): int { return $v; }; $r("abc"); });
