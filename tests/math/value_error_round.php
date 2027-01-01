<?php
namespace math\value_error_round;
// An invalid rounding mode: PHP 8 throws ValueError, PHP 7 rounds half up silently.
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

t("direct mode 99", function () { return round(1.5, 0, 99); });
t("dynamic mode 99", function () { $f = d('round'); return $f(1.5, 0, 99); });
t("direct mode 0", function () { return round(2.5, 0, 0); });
t("dynamic mode 0", function () { $f = d('round'); return $f(2.5, 0, 0); });
t("direct mode -1 negative", function () { return round(-1.5, 0, -1); });
t("dynamic mode -1 negative", function () { $f = d('round'); return $f(-1.5, 0, -1); });
t("direct mode 99 precision 1", function () { return round(1.55, 1, 99); });
t("dynamic mode 99 precision 1", function () { $f = d('round'); return $f(1.55, 1, 99); });
t("direct half even", function () { return round(2.5, 0, PHP_ROUND_HALF_EVEN); });
t("dynamic half even", function () { $f = d('round'); return $f(2.5, 0, PHP_ROUND_HALF_EVEN); });
t("direct half down", function () { return round(2.5, 0, PHP_ROUND_HALF_DOWN); });
t("dynamic half down", function () { $f = d('round'); return $f(2.5, 0, PHP_ROUND_HALF_DOWN); });
t("direct precision", function () { return round(1.55, 1); });
t("dynamic precision", function () { $f = d('round'); return $f(1.55, 1); });
t("direct one argument", function () { return round(1.5); });
t("dynamic one argument", function () { $f = d('round'); return $f(1.5); });

echo "Done.\n";
