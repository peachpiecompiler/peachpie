<?php
namespace math\value_error_mt_rand;
// max smaller than min: PHP 8 throws ValueError, PHP 7 raises E_WARNING and mt_rand() returns false; rand() swaps them at both levels.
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

t("direct valid", function () { $r = mt_rand(1, 5); return is_int($r) && $r >= 1 && $r <= 5; });
t("dynamic valid", function () { $f = d('mt_rand'); $r = $f(1, 5); return is_int($r) && $r >= 1 && $r <= 5; });
t("direct rand swaps", function () { $r = rand(5, 1); return is_int($r) && $r >= 1 && $r <= 5; });
t("dynamic rand swaps", function () { $f = d('rand'); $r = $f(5, 1); return is_int($r) && $r >= 1 && $r <= 5; });
t("direct no arguments", function () { return is_int(mt_rand()); });

t("direct max < min", function () { return mt_rand(5, 1); });
t("dynamic max < min", function () { $f = d('mt_rand'); return $f(5, 1); });
t("direct max == min", function () { return mt_rand(3, 3); });
t("dynamic max == min", function () { $f = d('mt_rand'); return $f(3, 3); });
t("direct negative", function () { return mt_rand(-3, -3); });
t("dynamic negative", function () { $f = d('mt_rand'); return $f(-3, -3); });

echo "Done.\n";
