<?php
// #1230: at PHP 7 a library routine's argument that does not convert raises E_WARNING
// "f() expects parameter N to be T, U given", the routine is not called and the call gives NULL.
// PHP 8 throws TypeError (its library messages are not worded as PHP's yet, so only the class is printed there).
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

function se($v) { echo "se(", $v, ") "; return $v; }

class C {}

// given types
t("int <- string", function () { return str_repeat("a", "abc"); });
t("int <- float out of range", function () { return str_repeat("a", 1e30); });
t("int <- NAN", function () { return str_repeat("a", NAN); });
t("int <- array", function () { return str_repeat("a", []); });
t("int <- object", function () { return str_repeat("a", new C); });
t("int <- resource", function () { return str_repeat("a", fopen("php://memory", "r")); });
t("int <- false", function () { return str_repeat("a", false); });
t("int <- \"2\"", function () { return str_repeat("a", "2"); });
t("float <- string", function () { return number_format("x"); });
t("float <- array", function () { return sqrt([]); });
t("string <- array", function () { return strlen([]); });
t("string <- object", function () { return strtoupper(new C); });
t("string <- resource", function () { return strlen(fopen("php://memory", "r")); });
t("array <- string", function () { return array_sum("x"); });
t("array <- int", function () { return array_keys(1); });
t("bool <- array", function () { return in_array(1, [1], []); });

// a variable of unknown type, a typed local, the call's value used afterwards
t("local", function () { $x = "x"; return str_repeat("a", $x); });
t("typed result in an expression", function () { $s = [1]; $n = strlen($s); return [$n, $n === null, $n + 1]; });
t("typed result ok", function () { $s = "abc"; $n = strlen($s); return [$n, $n + 1]; });
t("in a condition", function () { return strlen([]) ? "yes" : "no"; });
t("as an argument", function () { return str_repeat("-", strlen([]) + 2); });

// the first failure is reported (the order of evaluation is in library_param_php7_order.php)
t("first of two", function () { return str_pad("a", [], 5, "x"); });
t("notice then warning", function () { return str_pad("a", "3x", []); });
t("second call runs", function () { return [str_repeat("a", "2x"), str_repeat("b", "x"), str_repeat("c", 2)]; });

// methods: the warning and NULL; constructors: TypeError
t("method", function () { $o = new ArrayObject([]); return $o->setFlags([]); });
t("method ok", function () { $o = new ArrayObject([]); $o->setFlags(2); return $o->getFlags(); });
t("constructor", function () { return new SplFixedArray("x"); });
t("constructor 2", function () { return new DateTime([]); });

// a library routine called inside a library routine's callback
t("nested", function () { return array_map(function ($v) { return str_repeat("a", $v); }, [2, "x", 1]); });

// the handler throws: nothing is called
t("handler throws", function () {
    set_error_handler(function ($no, $str) { throw new Exception("[$no] $str"); });
    try {
        return str_repeat(se("a"), se("x"));
    } finally {
        restore_error_handler();
    }
});

echo "Done.\n";
