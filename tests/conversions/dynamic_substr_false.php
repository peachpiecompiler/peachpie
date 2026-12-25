<?php
// substr() and mb_substr() past the end of the string, called directly and at run time:
// PHP 7.4 gives false for substr and "" for mb_substr, PHP 8 gives "" for both.
// Both paths give the same result (the [return: CastToFalse] PhpString of #1291 on the dynamic path).
function t(string $label, callable $f) {
    echo $label, ": ";
    var_dump($f());
}

foreach (["substr", "mb_substr"] as $name) {
    t("$name direct", $name === "substr" ? function () { return substr("abc", 5); } : function () { return mb_substr("abc", 5); });
    t("$name \$f()", function () use ($name) { $f = $name; return $f("abc", 5); });
    t("$name call_user_func", function () use ($name) { return call_user_func($name, "abc", 5); });
    t("$name call_user_func_array", function () use ($name) { return call_user_func_array($name, ["abc", 5]); });
    t("$name array_map", function () use ($name) { return array_map($name, ["abc"], [5]); });
}

echo "Done.\n";
