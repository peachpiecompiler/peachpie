<?php
namespace classes\php8_classes_by_level_known;

// Classes added in PHP 8.0 instantiated by name; see php8_classes_by_level.php.
// Known difference, not of the level selection: at 7.4, new $name of a class that does not exist throws
// a .NET ArgumentNullException instead of Error (#1022).

foreach (['WeakMap', 'Attribute'] as $n) {
    try {
        $x = new $n;
        echo "new $n: ", get_class($x), "\n";
    } catch (\Throwable $e) {
        echo "new $n: ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}
