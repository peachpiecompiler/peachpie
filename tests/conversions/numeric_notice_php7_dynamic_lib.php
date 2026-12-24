<?php
namespace conversions\numeric_notice_php7_dynamic_lib;

// #1263: a library function called dynamically from a coercive PHP 7 file converts its int and float arguments by the PHP 7 rules:
// a leading-numeric string is accepted with E_NOTICE "A non well formed numeric value encountered".

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_NOTICE ? "notice" : $no, "] ", $str, "\n";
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

t("dynamic str_repeat", function () { $f = 'str_repeat'; return $f("ab", "2abc"); });
t("dynamic sqrt", function () { $f = 'sqrt'; return $f("4abc"); });
t("call_user_func str_repeat", function () { return call_user_func('str_repeat', "ab", "2abc"); });
t("call_user_func_array sqrt", function () { return call_user_func_array('sqrt', ["4abc"]); });
t("array_map str_repeat", function () { return array_map('str_repeat', ["a", "b"], ["2abc", "1"]); });

echo "Done.\n";
