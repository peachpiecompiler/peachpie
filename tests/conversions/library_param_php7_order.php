<?php
// #1230: PHP evaluates all the arguments of a library routine first, then converts them in order and stops at the first failure
// (a warning at PHP 7, TypeError at PHP 8).
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });
$php7 = !is_numeric("1 "); // the language level ("1 " is numeric since PHP 8)

function t(string $label, callable $f) {
    global $php7;
    echo $label, ": ";
    try {
        var_dump($f());
    } catch (\Throwable $e) {
        echo get_class($e), $php7 ? ": " . $e->getMessage() : "", "\n";
    }
}

function se($v) { echo "se(", is_array($v) ? "array" : $v, ") "; return $v; }


t("third evaluated", function () { return str_pad(se("a"), se("x"), se([])); });
t("all evaluated", function () { return str_pad(se([]), se(5), se("-"), se(STR_PAD_LEFT)); });
t("instance first", function () { $f = function () { echo "obj "; return new ArrayObject([]); }; return $f()->setFlags(se([])); });
t("nested call evaluated", function () { return str_repeat(se("a"), se("x")) . str_repeat(se("b"), strlen(se("abc"))); });
t("assignment in an argument", function () { $i = 0; $r = str_pad("a", $i = "x", $j = "-"); return [$r, $i, $j]; });
t("increment in arguments", function () { $i = 0; $r = str_pad($i++, "x", $i++); return [$r, $i]; });

echo "Done.\n";
