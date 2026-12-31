<?php
namespace arrays\value_error_range;
// An invalid step: PHP 8 throws ValueError, PHP 7 raises E_WARNING and range() returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'range'; }

t("direct int step 0", function () { return range(1, 3, 0); });
t("dynamic int step 0", function () { $f = d(); return $f(1, 3, 0); });
t("direct int step 5", function () { return range(1, 3, 5); });
t("dynamic int step 5", function () { $f = d(); return $f(1, 3, 5); });
t("direct int step 5 descending", function () { return range(3, 1, 5); });
t("dynamic int step 5 descending", function () { $f = d(); return $f(3, 1, 5); });
t("direct int step -5 descending", function () { return range(3, 1, -5); });
t("dynamic int step -5 descending", function () { $f = d(); return $f(3, 1, -5); });
t("direct int equal bounds step 0", function () { return range(1, 1, 0); });
t("dynamic int equal bounds step 0", function () { $f = d(); return $f(1, 1, 0); });
t("direct int equal bounds step 5", function () { return range(1, 1, 5); });
t("dynamic int equal bounds step 5", function () { $f = d(); return $f(1, 1, 5); });
t("direct int step 2", function () { return range(1, 3, 2); });
t("dynamic int step 2", function () { $f = d(); return $f(1, 3, 2); });
t("direct float step 0", function () { return range(1.0, 3.0, 0.0); });
t("dynamic float step 0", function () { $f = d(); return $f(1.0, 3.0, 0.0); });
t("direct float step 5", function () { return range(1.5, 3.0, 5.0); });
t("dynamic float step 5", function () { $f = d(); return $f(1.5, 3.0, 5.0); });
t("direct float equal bounds step 0", function () { return range(1.0, 1.0, 0); });
t("dynamic float equal bounds step 0", function () { $f = d(); return $f(1.0, 1.0, 0); });
t("direct float step 0.5", function () { return range(1.0, 2.0, 0.5); });
t("dynamic float step 0.5", function () { $f = d(); return $f(1.0, 2.0, 0.5); });
t("direct numeric string step 0", function () { return range("1", "3", "0"); });
t("dynamic numeric string step 0", function () { $f = d(); return $f("1", "3", "0"); });
t("direct char step 0", function () { return range("a", "c", 0); });
t("dynamic char step 0", function () { $f = d(); return $f("a", "c", 0); });
t("direct char equal bounds step 0", function () { return range('a', 'a', 0); });
t("dynamic char equal bounds step 0", function () { $f = d(); return $f('a', 'a', 0); });
t("direct char step 1", function () { return range("a", "c", 1); });
t("dynamic char step 1", function () { $f = d(); return $f("a", "c", 1); });

echo "Done.\n";
