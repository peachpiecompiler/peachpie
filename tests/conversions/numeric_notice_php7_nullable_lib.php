<?php
namespace conversions\numeric_notice_php7_nullable_lib;

// A nullable int parameter of a library function (substr's ?int $length) converts like an int parameter in coercive mode:
// PHP 7 accepts a leading-numeric string with E_NOTICE "A non well formed numeric value encountered" and warns for "abc";
// PHP 8 throws TypeError for both.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_NOTICE ? "notice" : ($no == E_WARNING ? "warning" : $no), "] ", $str, "\n";
    return true;
});

function t($label, callable $c) {
    echo $label, "\n";
    try {
        var_dump($c());
    } catch (\TypeError $e) {
        echo "  TypeError\n";
    }
}

t("substr literal", function () { return substr("abcdef", 1, "2y"); });
t("substr local", function () { $v = "2y"; return substr("abcdef", 1, $v); });
t("substr whole", function () { return substr("abcdef", 1, "2"); });
t("substr null", function () { return substr("abcdef", 1, null); });
t("substr abc", function () { return substr("abcdef", 1, "abc"); });

echo "Done.\n";
