<?php
declare(strict_types=1);
namespace conversions\deprecated_float_to_int_strict;

// #1214, #1260: strict mode rejects a float or a string for int with TypeError; no E_DEPRECATED.

set_error_handler(function ($no, $str) {
    echo "  [", $no == E_DEPRECATED ? "deprecated" : $no, "] ", $str, "\n";
    return true;
});

function fi(int $x) { return $x; }
function fni(?int $x) { return $x; }
function fis(int|string $x) { return $x; }
function ri($v): int { return $v; }
function ris($v): int|string { return $v; }

class C {
    static function s(int $x) { return $x; }
}

function t($label, callable $c) {
    echo $label, "\n";
    try {
        var_dump($c());
    } catch (\TypeError $e) {
        echo "  TypeError\n";
    }
}

foreach (['float 1.5' => 1.5, 'float 1.0' => 1.0, 'str "1.5"' => "1.5", 'int 2' => 2] as $k => $v) {
    t("$k: int", fn() => fi($v));
    t("$k: ?int", fn() => fni($v));
    t("$k: int|string", fn() => fis($v));
    t("$k: return int", fn() => ri($v));
    t("$k: return int|string", fn() => ris($v));
}

t("double literal", fn() => fi(1.5));
t("string literal", fn() => fi("2.5"));
t("static method", fn() => C::s(1.5));
t("call_user_func", fn() => call_user_func(__NAMESPACE__ . '\fi', 1.5));
t("str_repeat", fn() => str_repeat("ab", 2.5));

echo "Done.\n";
