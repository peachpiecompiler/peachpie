<?php
namespace variables\value_error_settype_known;
// Known difference (#1244): a dynamic call does not write the by-reference argument back.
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

t("dynamic INT", function () { $a = "5"; $f = d('settype'); try { return $f($a, "INT"); } finally { var_dump($a); } });

echo "Done.\n";
