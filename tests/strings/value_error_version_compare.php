<?php
namespace strings\value_error_version_compare;
// An invalid operator: PHP 8 throws ValueError, PHP 7 returns NULL silently.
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

t("direct operator ??", function () { return version_compare("1", "2", "??"); });
t("dynamic operator ??", function () { $f = d('version_compare'); return $f("1", "2", "??"); });
t("direct operator <", function () { return version_compare("1", "2", "<"); });
t("dynamic operator <", function () { $f = d('version_compare'); return $f("1", "2", "<"); });
t("direct operator ne", function () { return version_compare("1.0", "1.0", "ne"); });
t("dynamic operator ne", function () { $f = d('version_compare'); return $f("1.0", "1.0", "ne"); });
t("direct two arguments", function () { return version_compare("1", "2"); });
t("dynamic two arguments", function () { $f = d('version_compare'); return $f("1", "2"); });

echo "Done.\n";
