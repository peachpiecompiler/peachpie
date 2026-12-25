<?php
// #1291: a library routine called at run time ($f(), call_user_func, call_user_func_array, a callback),
// for each return type the binder handles: [return: CastToFalse] PhpString / string / int / PhpArray,
// plain PhpString, string, long, double, bool, PhpArray, PhpValue, and params routines.
// Each with arguments that convert, a result turned into false, and an argument that does not convert
// (PHP 7: warning and NULL; PHP 8: TypeError).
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

function paths(string $name, array $args) {
    $label = $name . "(" . implode(", ", array_map(function ($a) { return is_array($a) ? "[]" : var_export($a, true); }, $args)) . ")";
    t("$label \$f()", function () use ($name, $args) { $f = $name; return $f(...$args); });
    t("$label call_user_func", function () use ($name, $args) { return call_user_func($name, ...$args); });
    t("$label call_user_func_array", function () use ($name, $args) { return call_user_func_array($name, $args); });
    t("$label array_map", function () use ($name, $args) { return array_map($name, ...array_map(function ($a) { return [$a]; }, $args)); });
}

// [return: CastToFalse] PhpString
paths("substr", ["abcdef", 1, 2]);
paths("substr", ["abcdef", 1]);
paths("substr", ["abc", []]);
paths("mb_substr", ["abcdef", 1, 2]);
paths("mb_substr", ["abc", []]);
// [return: CastToFalse] string
paths("strrchr", ["a/b", "/"]);
paths("strrchr", ["ab", "/"]);
paths("strrchr", [[], "/"]);
// [return: CastToFalse] int
paths("strpos", ["abc", "c"]);
paths("strpos", ["abc", "x"]);
paths("strpos", ["abc", "a", []]);
// [return: CastToFalse] PhpArray
paths("explode", [",", "a,b"]);
paths("explode", [",", []]);
// PhpString
paths("str_repeat", ["ab", 2]);
paths("str_repeat", ["ab", []]);
// string
paths("strtoupper", ["ab"]);
paths("strtoupper", [[]]);
// int
paths("strlen", ["ab"]);
paths("strlen", [[]]);
// long
paths("intdiv", [7, 2]);
paths("intdiv", [7, []]);
// double
paths("sqrt", [4]);
paths("sqrt", [[]]);
// bool
paths("is_nan", [1.5]);
paths("is_nan", [[]]);
// PhpArray
paths("array_flip", [["a"]]);
paths("array_flip", ["x"]);
// PhpValue, params PhpValue[]
paths("max", [1, 3]);
// [return: CastToFalse] string, params PhpValue[]
paths("sprintf", ["%d-%s", 1, "a"]);

echo "Done.\n";
