<?php
namespace strings\value_error_nullable_result_known;
// The NULL result of str_repeat() at PHP 7 passed to a user function with a string parameter: TypeError worded as PHP 7 (#1330).
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function user_string(string $s) { return $s; }

try {
    var_dump(user_string(str_repeat("a", -1)));
} catch (\Throwable $e) {
    echo get_class($e), ": ", $e->getMessage(), "\n";
}

echo "Done.\n";
