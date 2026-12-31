<?php
namespace strings\value_error_nullable_result;
// The result of str_repeat() can be NULL at PHP 7 (an invalid argument value): it is used as an argument and an operand.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function user_string(string $s) { return $s; }
function user_nullable(?string $s) { return $s; }
function returns_string(): string { return str_repeat("a", -1); }

// literal arguments: the call gives the library's own return type (PhpString?), not a PhpValue
echo "-- times 2\n";
t("library string parameter", function () { return strtoupper(str_repeat("a", 2)); });
t("library int parameter", function () { return bin2hex(chr(str_repeat("6", 2))); });
t("library PhpValue parameter", function () { return intval(str_repeat("7", 2)); });
t("??", function () { return str_repeat("a", 2) ?? "dflt"; });
t("isset", function () { $s = str_repeat("a", 2); return isset($s); });
t("=== null", function () { return str_repeat("a", 2) === null; });
t("concatenation", function () { return "<" . str_repeat("a", 2) . ">"; });
echo "-- times -1\n";
t("library string parameter", function () { return strtoupper(str_repeat("a", -1)); });
t("library int parameter", function () { return bin2hex(chr(str_repeat("6", -1))); });
t("library PhpValue parameter", function () { return intval(str_repeat("7", -1)); });
t("??", function () { return str_repeat("a", -1) ?? "dflt"; });
t("isset", function () { $s = str_repeat("a", -1); return isset($s); });
t("=== null", function () { return str_repeat("a", -1) === null; });
t("concatenation", function () { return "<" . str_repeat("a", -1) . ">"; });
t("user string parameter", function () { return user_string(str_repeat("a", 2)); });
// the class only: the PHP 7 wording of the message is #1330 (value_error_nullable_result_known)
try { var_dump(user_string(str_repeat("a", -1))); } catch (\Throwable $e) { echo "user string parameter, times -1: ", get_class($e), "\n"; }
try { var_dump(returns_string()); } catch (\Throwable $e) { echo "user string return value, times -1: ", get_class($e), "\n"; }
t("user ?string parameter, times -1", function () { return user_nullable(str_repeat("a", -1)); });

echo "Done.\n";
