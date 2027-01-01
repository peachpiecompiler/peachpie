<?php
namespace process\value_error_putenv;
// An assignment without a name: PHP 8 throws ValueError, PHP 7 raises E_WARNING and putenv() returns false.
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

t("direct no name", function () { return putenv("=x"); });
t("dynamic no name", function () { $f = d('putenv'); return $f("=x"); });
t("direct empty", function () { return putenv(""); });
t("dynamic empty", function () { $f = d('putenv'); return $f(""); });
t("direct valid", function () { return putenv("PEACHPIE_VALUE_ERROR_PUTENV=1"); });
t("dynamic valid", function () { $f = d('putenv'); return $f("PEACHPIE_VALUE_ERROR_PUTENV=1"); });

echo "Done.\n";
