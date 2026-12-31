<?php
namespace arrays\value_error_extract_known;
// extract() with an explicit null prefix: PHP takes the argument count, so null is the empty prefix and no prefix error is raised.
// PHP 8.1+ also raises the null-to-string deprecation, which PeachPie does not yet (#1215).
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

t("direct EXTR_PREFIX_ALL with null prefix", function () { $a = ['x' => 1]; $r = extract($a, EXTR_PREFIX_ALL, null); return [$r, $_x]; });

echo "Done.\n";
