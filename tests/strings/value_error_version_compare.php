<?php
namespace strings\value_error_version_compare;
// An invalid operator: PHP 8 throws ValueError; PHP 7 silently takes the first operator the text is a prefix of, else returns NULL.
// A null operator: PHP 8 returns the int comparison, PHP 7 reads it as "".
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

// The dynamic call with a null operator is in value_error_version_compare_known (#1343).
$op = null;
t("direct operator NULL", function () use ($op) { return version_compare("1", "2", $op); });
foreach (["", "l", "lt", "??"] as $op) {
    $label = var_export($op, true);
    t("direct operator $label", function () use ($op) { return version_compare("1", "2", $op); });
    t("dynamic operator $label", function () use ($op) { $f = d('version_compare'); return $f("1", "2", $op); });
}
t("direct literal null", function () { return version_compare("1", "2", null); });
t("direct literal ''", function () { return version_compare("1", "2", ""); });
t("direct literal 'l'", function () { return version_compare("1", "2", "l"); });

function b(bool $x) { return $x; }
t("direct in if", function () { if (version_compare("8.4.0", "8.0", ">=")) return "then"; else return "else"; });
t("dynamic in if", function () { $f = d('version_compare'); if ($f("7.4.0", "8.0", ">=")) return "then"; else return "else"; });
t("direct to user bool", function () { return b(version_compare("1", "2", "<")); });
t("dynamic to user bool", function () { $f = d('version_compare'); return b($f("1", "2", ">")); });

echo "Done.\n";
