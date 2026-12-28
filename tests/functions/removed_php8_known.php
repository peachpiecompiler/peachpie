<?php
namespace functions\removed_php8_known;

// The 11 functions removed in PHP 8.0 that share a functions container with PHP 8 functions; see removed_php8.php.
// Known differences at 8.x: [PhpLanguageVersion] is read by the compiler only, and the runtime declares every function
// of an imported container, so these are still found at run time by name: function_exists, is_callable,
// get_extension_funcs, a direct call the compiler does not resolve, $f() and call_user_func (#?).
// Also, at 8.x call_user_func with a callback naming an undefined function returns NULL (PHP 8: TypeError) (#1321).

function show($label, $f) {
    try {
        $r = $f();
        echo $label, ": ", var_export($r, true), "\n";
    } catch (\Throwable $e) {
        echo $label, ": ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}

$names = ['money_format', 'convert_cyr_string', 'hebrevc', 'get_magic_quotes_gpc', 'get_magic_quotes_runtime',
    'fgetss', 'gzgetss', 'image2wbmp', 'read_exif_data', 'ezmlm_hash', 'is_real'];

foreach ($names as $n) {
    echo $n, ": function_exists ", var_export(function_exists($n), true), ", is_callable ", var_export(is_callable($n), true), "\n";
}

echo "get_extension_funcs: ", var_export(in_array('is_real', get_extension_funcs('standard')), true), "\n";
echo "function_exists literal: ", var_export(function_exists('is_real'), true), "\n";

show("is_real direct", function () { return \is_real(1.5); });
show("get_magic_quotes_gpc direct", function () { return \get_magic_quotes_gpc(); });
show("ezmlm_hash direct", function () { return \ezmlm_hash("user@example.com"); });

$calls = ['is_real' => [1.5], 'get_magic_quotes_runtime' => [], 'ezmlm_hash' => ["user@example.com"], 'hebrevc' => ["abc"]];
foreach ($calls as $n => $args) {
    show("$n by variable", function () use ($n, $args) { return $n(...$args); });
}
foreach ($calls as $n => $args) {
    show("$n call_user_func_array", function () use ($n, $args) { return call_user_func_array($n, $args); });
}
show("is_real call_user_func", function () { return call_user_func('is_real', 2.0); });
show("each call_user_func", function () { return call_user_func('each', ['x' => 1]); });
