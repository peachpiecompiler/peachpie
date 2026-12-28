<?php
namespace classes\php8_classes_by_level;

// Classes added in PHP 8.0 (Stringable, Attribute, WeakMap; [PhpLanguageVersion("8.0", null)]) exist at 8.x only.
// Instantiation by name is in php8_classes_by_level_known.php.

class WithToString {
    function __toString() { return "s"; }
}

foreach (['Stringable', 'Attribute', 'WeakMap'] as $n) {
    echo $n, ": class_exists ", var_export(class_exists($n), true), ", interface_exists ", var_export(interface_exists($n), true), "\n";
}
echo "class_exists literal: ", var_export(class_exists('WeakMap'), true), " ", var_export(interface_exists('Stringable'), true), "\n";

$o = new WithToString;
echo "instanceof Stringable: ", var_export($o instanceof \Stringable, true), "\n";
echo "implements: ", implode(",", class_implements($o)), "\n";
