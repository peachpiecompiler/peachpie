<?php
namespace math\value_error_log;
// An invalid base: PHP 8 throws ValueError, PHP 7 raises E_WARNING and log() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function d() { return 'log'; }

t("direct base 0", function () { return log(8, 0); });
t("dynamic base 0", function () { $f = d(); return $f(8, 0); });
t("direct base -1", function () { return log(8, -1); });
t("dynamic base -1", function () { $f = d(); return $f(8, -1); });
t("direct base 2", function () { return log(8, 2); });
t("dynamic base 2", function () { $f = d(); return $f(8, 2); });
t("direct negative result", function () { return log(0.25, 2); });
t("dynamic negative result", function () { $f = d(); return $f(0.25, 2); });
t("direct NAN", function () { return log(-1, 2); });
t("dynamic NAN", function () { $f = d(); return $f(-1, 2); });
t("direct base 1", function () { return log(8, 1); });
t("dynamic base 1", function () { $f = d(); return $f(8, 1); });
t("direct natural", function () { return log(M_E); });
t("dynamic natural", function () { $f = d(); return $f(M_E); });

echo "Done.\n";
