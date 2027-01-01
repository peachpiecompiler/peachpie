<?php
namespace math\value_error_log_known;
// Known difference (#1215): PHP 8 deprecates passing null to the float parameter $base.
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

t("direct base null", function () { return log(8, null); });

echo "Done.\n";
