<?php
// #1230: a library call bound at run time whose callback makes another failing library call:
// at PHP 7 each failed call raises its own warning and gives NULL; the outer call goes on.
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

$len = function ($v) { $f = "strlen"; return $f($v); };

t("array_map, closure with \$f()", function () use ($len) { return array_map($len, [[], "ab", new stdClass, "c"]); });
t("\$g = array_filter, closure with \$f()", function () use ($len) { $g = "array_filter"; return $g([[], "ab", "", new stdClass], $len); });
t("call_user_func, closure with \$f()", function () use ($len) { return call_user_func($len, []); });
t("call_user_func, closure with call_user_func", function () { return call_user_func(function ($v) { return call_user_func("str_repeat", "a", $v); }, "x"); });
t("usort, comparator with \$f()", function () { $a = ["b", "a", "c"]; $r = usort($a, function ($x, $y) { $f = "strcmp"; try { $f([], $y); } catch (\TypeError $e) { echo "TypeError "; } return strcmp($x, $y); }); return [$r, $a]; });
t("array_map, closure with direct call", function () { return array_map(function ($v) { return strlen($v); }, [[], "ab"]); });
t("outer fails", function () use ($len) { $g = "array_filter"; return $g("x", $len); });
t("inner fails, outer ok after", function () use ($len) { $g = "str_repeat"; return $g("ab", count(array_map($len, [[]]))); });

// the error handler throws inside the inner call's warning: the exception leaves both calls
set_error_handler(function ($no, $str) { throw new \ErrorException($str, 0, $no); });
t("handler throws", function () use ($len) { return array_map($len, ["ab", [], "c"]); });

echo "Done.\n";
