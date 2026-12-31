<?php
namespace math\value_error_log_result;
// The result of log() can be false at PHP 7 (an invalid base): it is used as an argument and an operand.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function user_float(float $x) { return $x; }
function user_nullable(?float $x) { return $x; }
function returns_float(): float { return log(8, 0); }

// literal arguments: the call gives the library's own return type, not a PhpValue
echo "-- base 2\n";
t("library float parameter", function () { return floor(log(8, 2)); });
t("library int parameter", function () { return str_repeat("a", log(8, 2)); });
t("library PhpValue parameter", function () { return intval(log(8, 2)); });
t("??", function () { return log(8, 2) ?? "dflt"; });
t("isset", function () { $x = log(8, 2); return isset($x); });
t("=== false", function () { return log(8, 2) === false; });
t("concatenation", function () { return "<" . log(8, 2) . ">"; });
t("arithmetic", function () { return log(8, 2) + 1; });
t("user float parameter", function () { return user_float(log(8, 2)); });
echo "-- base 0\n";
t("library float parameter", function () { return floor(log(8, 0)); });
t("library int parameter", function () { return str_repeat("a", log(8, 0)); });
t("library PhpValue parameter", function () { return intval(log(8, 0)); });
t("??", function () { return log(8, 0) ?? "dflt"; });
t("isset", function () { $x = log(8, 0); return isset($x); });
t("=== false", function () { return log(8, 0) === false; });
t("concatenation", function () { return "<" . log(8, 0) . ">"; });
t("arithmetic", function () { return log(8, 0) + 1; });
t("user float parameter", function () { return user_float(log(8, 0)); });
t("user ?float parameter", function () { return user_nullable(log(8, 0)); });
t("user float return value", function () { return returns_float(); });

echo "Done.\n";
