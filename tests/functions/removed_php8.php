<?php
namespace functions\removed_php8;

// Functions removed in PHP 8.0 ([PhpLanguageVersion(null, "7.4")], read by the compiler only): declared at 7.x, undefined at 8.x.
// They are in functions containers of their own, which a module compiled at 8.x does not import.
// call_user_func and call_user_func_array rows are in removed_php8_known.php.

function show($label, $f) {
    try {
        $r = $f();
        echo $label, ": ", var_export($r, true), "\n";
    } catch (\Throwable $e) {
        echo $label, ": ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}

$names = ['each', 'create_function', 'money_format', 'convert_cyr_string', 'hebrevc', 'get_magic_quotes_gpc', 'get_magic_quotes_runtime',
    'fgetss', 'gzgetss', 'image2wbmp', 'read_exif_data', 'ezmlm_hash', 'is_real'];

foreach ($names as $n) {
    echo $n, ": function_exists ", var_export(function_exists($n), true), ", is_callable ", var_export(is_callable($n), true), "\n";
}

foreach (['standard' => 'is_real', 'zlib' => 'gzgetss', 'gd' => 'image2wbmp', 'exif' => 'read_exif_data'] as $ext => $n) {
    echo "get_extension_funcs('$ext') has $n: ", var_export(in_array($n, get_extension_funcs($ext) ?: []), true), "\n";
}
echo "function_exists literal: ", var_export(function_exists('each'), true), ", ", var_export(function_exists('is_real'), true), "\n";

$a = ['x' => 1];
show("each direct", function () use ($a) { return \each($a); });
show("is_real direct", function () { return \is_real(1.5); });
show("get_magic_quotes_gpc direct", function () { return \get_magic_quotes_gpc(); });
show("ezmlm_hash direct", function () { return \ezmlm_hash("user@example.com"); });

$calls = ['each' => [$a], 'is_real' => [1.5], 'get_magic_quotes_runtime' => [], 'ezmlm_hash' => ["user@example.com"], 'hebrevc' => ["abc"]];
foreach ($calls as $n => $args) {
    show("$n by variable", function () use ($n, $args) { return $n(...$args); });
}

// a function still in PHP 8 is unaffected
show("is_float direct", function () { return \is_float(1.5); });
