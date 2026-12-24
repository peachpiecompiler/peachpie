<?php declare(strict_types=1);
// #1230: in strict mode a library routine's argument that is not of the parameter's type throws TypeError,
// at PHP 7 with the text "f() expects parameter N to be T, U given" (PHP 8's wording is not checked here).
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

t("int <- string", function () { return str_repeat("a", "2"); });
t("int <- float", function () { return str_repeat("a", 2.0); });
t("int <- bool", function () { return str_repeat("a", true); });
t("int <- array", function () { return str_repeat("a", []); });
t("float <- int", function () { return sqrt(4); });
t("float <- string", function () { return sqrt("4"); });
t("string <- int", function () { return strlen(5); });
t("string <- object", function () { return strlen(new stdClass); });
// a variable array: PHP compiles in_array() with a literal array to an opcode that does not check the arguments
t("bool <- int", function () { $a = [1]; return in_array(1, $a, 1); });
t("array <- string", function () { return array_sum("x"); });
t("method", function () { $o = new ArrayObject([]); return $o->setFlags("2"); });
t("constructor", function () { return new SplFixedArray("2"); });
t("dynamic", function () { $f = "str_repeat"; return $f("a", "2"); });
t("unpacked", function () { $args = ["a", "2"]; return str_repeat(...$args); });

echo "Done.\n";
