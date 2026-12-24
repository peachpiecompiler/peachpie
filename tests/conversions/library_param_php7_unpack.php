<?php
// #1230: arguments unpacked from an array (...$args) into a library routine; a value that does not convert raises the warning at PHP 7.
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


t("all unpacked", function () { $args = ["a", "x"]; return str_repeat(...$args); });
t("all unpacked ok", function () { $args = ["a", "3"]; return str_repeat(...$args); });
t("last unpacked", function () { $args = ["x"]; return str_repeat("a", ...$args); });
t("unpacked array value", function () { $args = [[]]; return strlen(...$args); });
t("order", function () { return str_pad(se("a"), ...[se("x"), se("-")]); });
t("unpacked after a failing argument", function () { return str_pad("a", "x", ...[se("-")]); });
t("unpacked generator", function () { $g = (function () { yield "a"; yield "x"; })(); return str_repeat(...$g); });
t("method", function () { $o = new ArrayObject([]); $args = [[]]; return $o->setFlags(...$args); });
t("variadic library routine", function () { $args = [[], 1]; return max(...$args); });
t("notice then warning", function () { $args = ["3x", []]; return str_pad("a", ...$args); });

echo "Done.\n";
