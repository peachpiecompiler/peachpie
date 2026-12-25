<?php
// #1230: by-reference parameters of a library routine whose other argument does not convert: the routine is not called,
// a variable passed by reference is created (NULL) but not written.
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


t("similar_text new variable", function () { $r = similar_text([], "x", $p); return [$r, $p]; });
t("similar_text existing", function () { $p = 5; $r = similar_text([], "x", $p); return [$r, $p]; });
t("similar_text ok", function () { $r = similar_text("ab", "ax", $p); return [$r, $p]; });
t("array_splice first by reference", function () { $a = [3, 1]; $r = array_splice($a, "x"); return [$r, $a]; });
t("array_splice ok", function () { $a = [3, 1]; $r = array_splice($a, "1"); return [$r, $a]; });

echo "Done.\n";
