<?php
// #1230: a library routine called at run time ($f(), call_user_func, callbacks, a method by name):
// an argument that does not convert raises the warning at PHP 7 and the call gives NULL.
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

t("\$f()", function () { $f = "str_repeat"; return $f("a", "x"); });
t("\$f() ok", function () { $f = "str_repeat"; return $f("a", "2"); });
t("\$f() typed result", function () { $f = "strlen"; return $f([]); });
t("call_user_func", function () { return call_user_func("str_repeat", "a", []); });
t("call_user_func_array", function () { return call_user_func_array("strlen", [new stdClass]); });
t("array_map", function () { return array_map("strlen", ["ab", [], "c"]); });
t("usort callback", function () { $a = ["b", "a"]; usort($a, "strcmp"); return $a; });
t("method by name", function () { $o = new ArrayObject([]); $m = "setFlags"; return $o->$m([]); });
t("static method by name", function () { $m = "createFromFormat"; return var_export(is_callable(["DateTime", $m]), true); });
t("Closure::fromCallable", function () { $f = Closure::fromCallable("str_repeat"); return $f("a", "x"); });
t("first argument", function () { $f = "str_pad"; return $f([], "x"); });

echo "Done.\n";
