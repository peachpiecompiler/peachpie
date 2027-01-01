<?php
namespace variables\value_error_settype;
// An invalid type: PHP 8 throws ValueError, PHP 7 raises E_WARNING and settype() returns false; the variable is unchanged.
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

t("direct nonsense", function () { $a = 1; try { return settype($a, "nonsense"); } finally { var_dump($a); } });
t("dynamic nonsense", function () { $a = 1; $f = d('settype'); try { return $f($a, "nonsense"); } finally { var_dump($a); } });
t("direct INT", function () { $a = "5"; try { return settype($a, "INT"); } finally { var_dump($a); } });
t("direct null", function () { $a = "5"; try { return settype($a, "null"); } finally { var_dump($a); } });

echo "Done.\n";
