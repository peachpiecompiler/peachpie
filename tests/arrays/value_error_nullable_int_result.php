<?php
namespace arrays\value_error_nullable_int_result;
// The result of extract() can be NULL at PHP 7 (an invalid argument value): it is used as an argument and an operand.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function user_int(int $i) { return $i; }
function user_nullable(?int $i) { return $i; }
function returns_int(): int { $a = ['x' => 1]; return extract($a, 99); }

// literal arguments: the call gives the library's own return type (int?), not a PhpValue
echo "-- valid flags\n";
t("library int parameter", function () { $a = ['x' => 1]; return str_repeat("a", extract($a, EXTR_SKIP)); });
t("library string parameter", function () { $a = ['x' => 1]; return strlen(extract($a, EXTR_SKIP)); });
t("library PhpValue parameter", function () { $a = ['x' => 1]; return intval(extract($a, EXTR_SKIP)); });
t("??", function () { $a = ['x' => 1]; return extract($a, EXTR_SKIP) ?? "dflt"; });
t("isset", function () { $a = ['x' => 1]; $r = extract($a, EXTR_SKIP); return isset($r); });
t("=== null", function () { $a = ['x' => 1]; return extract($a, EXTR_SKIP) === null; });
t("concatenation", function () { $a = ['x' => 1]; return "<" . extract($a, EXTR_SKIP) . ">"; });
t("arithmetic", function () { $a = ['x' => 1]; return extract($a, EXTR_SKIP) + 1; });
t("user int parameter", function () { $a = ['x' => 1]; return user_int(extract($a, EXTR_SKIP)); });
echo "-- flags 99\n";
t("library int parameter", function () { $a = ['x' => 1]; return str_repeat("a", extract($a, 99)); });
t("library string parameter", function () { $a = ['x' => 1]; return strlen(extract($a, 99)); });
t("library PhpValue parameter", function () { $a = ['x' => 1]; return intval(extract($a, 99)); });
t("??", function () { $a = ['x' => 1]; return extract($a, 99) ?? "dflt"; });
t("isset", function () { $a = ['x' => 1]; $r = extract($a, 99); return isset($r); });
t("=== null", function () { $a = ['x' => 1]; return extract($a, 99) === null; });
t("concatenation", function () { $a = ['x' => 1]; return "<" . extract($a, 99) . ">"; });
t("arithmetic", function () { $a = ['x' => 1]; return extract($a, 99) + 1; });
t("user ?int parameter", function () { $a = ['x' => 1]; return user_nullable(extract($a, 99)); });
// the class only: the PHP 7 wording of the message is #1330
try { $a = ['x' => 1]; var_dump(user_int(extract($a, 99))); } catch (\Throwable $e) { echo "user int parameter, flags 99: ", get_class($e), "\n"; }
try { var_dump(returns_int()); } catch (\Throwable $e) { echo "user int return value, flags 99: ", get_class($e), "\n"; }

echo "Done.\n";
