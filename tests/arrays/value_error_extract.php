<?php
namespace arrays\value_error_extract;
// An invalid flags or a missing prefix: PHP 8 throws ValueError, PHP 7 raises E_WARNING and extract() returns NULL.
// A valid extract() cannot be called dynamically in PHP, so the dynamic rows are the invalid ones only.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}
function d() { return 'extract'; }

t("direct flags 99", function () { $a = ['x' => 1]; return extract($a, 99); });
t("dynamic flags 99", function () { $a = ['x' => 1]; $f = d(); return $f($a, 99); });
t("dynamic flags 99 with prefix", function () { $a = ['x' => 1]; $f = d(); return $f($a, 99, 'p'); });
t("direct flags 99 with an empty array", function () { $a = []; return extract($a, 99); });
t("direct flags -1", function () { $a = ['x' => 1]; return extract($a, -1); });
t("direct EXTR_PREFIX_ALL without prefix", function () { $a = ['x' => 1]; return extract($a, EXTR_PREFIX_ALL); });
t("dynamic EXTR_PREFIX_ALL without prefix", function () { $a = ['x' => 1]; $f = d(); return $f($a, EXTR_PREFIX_ALL); });
t("direct EXTR_PREFIX_SAME | EXTR_REFS without prefix", function () { $a = ['x' => 1]; return extract($a, EXTR_PREFIX_SAME | EXTR_REFS); });
t("direct EXTR_PREFIX_ALL with prefix", function () { $a = ['x' => 1]; $r = extract($a, EXTR_PREFIX_ALL, 'p'); return [$r, $p_x]; });
t("direct EXTR_IF_EXISTS without prefix", function () { $a = ['x' => 1]; $r = extract($a, EXTR_IF_EXISTS); return [$r, isset($x)]; });
t("direct EXTR_SKIP without prefix", function () { $a = ['x' => 1]; $x = 2; $r = extract($a, EXTR_SKIP); return [$r, $x]; });
t("direct default flags", function () { $a = ['x' => 1]; $r = extract($a); return [$r, $x]; });

echo "Done.\n";
