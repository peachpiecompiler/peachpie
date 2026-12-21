<?php
namespace variables\float_type_name_001;

// PHP calls the type "float" everywhere except gettype() and settype(), which say "double" (#1225)
// (no ?float parameter: ReflectionParameter::getType() returns null for it in PeachPie, the #1229 reflection follow-up)

function f(float $x): float { return $x; }

function test() {
    var_dump(1.5, -0.0, [1.0, "k" => 2.25]);
    debug_zval_dump(1.5);

    echo gettype(1.5), "\n";
    echo get_debug_type(1.5), "\n";

    $x = 2.5;
    $r = &$x;
    $a = [&$x];
    echo gettype($r), " ", gettype($a[0]), "\n";
    echo get_debug_type($r), " ", get_debug_type($a[0]), "\n";

    $v = "1.5";
    settype($v, "double");
    var_dump($v);
    settype($v, "float");
    var_dump($v);

    $rf = new \ReflectionFunction(__NAMESPACE__ . '\f');
    foreach ($rf->getParameters() as $p) {
        echo $p->getName(), ": ", $p->getType()->getName(), " (", $p->getType(), ")\n";
    }
    echo "return: ", $rf->getReturnType()->getName(), "\n";

    $rf = new \ReflectionFunction('sqrt');
    echo "sqrt: ", $rf->getParameters()[0]->getType()->getName(), "\n";
}

test();
