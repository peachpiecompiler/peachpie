<?php
// The polyfill pattern of PHP 7 code run at 8.x: declare a removed function when it does not exist.
// At 8.x the library function is not declared (functions removed in PHP 8.0 are in functions containers of their own,
// which a module compiled at 8.x does not import), so the script's function takes its name; at 7.x it is skipped.
// Global namespace, as polyfills are.

if (!function_exists('each')) {
    function each(array &$array) {
        $key = key($array);
        if ($key === null) return false;
        $value = current($array);
        next($array);
        return [1 => $value, 'value' => $value, 0 => $key, 'key' => $key];
    }
    echo "polyfill declared\n";
} else {
    echo "library each\n";
}

$a = ['p' => 'q', 'r' => 's'];
print_r(each($a));
$f = 'each';
print_r($f($a));
var_export(each($a));
echo "\n";

$rf = new ReflectionFunction('each');
echo "user defined: ", var_export($rf->isUserDefined(), true), "\n";

if (!function_exists('is_real')) { function is_real($x) { return "user is_real"; } }
echo "is_real: ", var_export(is_real(1.5), true), "\n";
