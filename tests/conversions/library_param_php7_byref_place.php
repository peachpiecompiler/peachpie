<?php
// #1230: an array element or a property passed by reference to a library routine whose other argument does not convert:
// PHP creates it (NULL) although the routine is not called.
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



t("array element", function () { $a = []; $r = similar_text([], "x", $a["k"]); return [$r, $a]; });
t("property", function () { $o = new stdClass; $r = similar_text([], "x", $o->p); return [$r, property_exists($o, "p"), $o->p ?? "unset"]; });
t("existing element", function () { $a = ["k" => 5]; $r = similar_text([], "x", $a["k"]); return [$r, $a]; });

echo "Done.\n";
