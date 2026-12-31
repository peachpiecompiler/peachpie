<?php
namespace strings\value_error_no_handler;
// An invalid argument value with no error handler set: PHP 7 raises E_WARNING (not displayed here) and returns NULL, PHP 8 throws ValueError.
try {
    var_dump(str_repeat("ab", -1));
} catch (\ValueError $e) {
    echo get_class($e), ": ", $e->getMessage(), "\n";
}
$f = 'str_repeat';
try {
    var_dump($f("ab", -1));
} catch (\ValueError $e) {
    echo get_class($e), ": ", $e->getMessage(), "\n";
}

echo "Done.\n";
