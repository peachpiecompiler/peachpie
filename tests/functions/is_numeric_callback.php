<?php
namespace functions\is_numeric_callback;

// is_numeric() called directly, as a callback and through a variable must agree

$values = ["42", "42 ", " 42", "4.2e1", "0x2A", "abc", "", 42, 4.2, null, true, [1]];

function show($label, $result) {
    echo $label, ": ", json_encode($result), PHP_EOL;
}

show("direct", array_map(function ($v) { return \is_numeric($v); }, $values));
show("array_filter", array_keys(array_filter($values, 'is_numeric')));
show("array_map", array_map('is_numeric', $values));
show("call_user_func", array_map(function ($v) { return call_user_func('is_numeric', $v); }, $values));
show("call_user_func_array", array_map(function ($v) { return call_user_func_array('is_numeric', [$v]); }, $values));

$f = 'is_numeric';
show("\$f()", array_map(function ($v) use ($f) { return $f($v); }, $values));

$c = \Closure::fromCallable('is_numeric');
show("Closure", array_map(function ($v) use ($c) { return $c($v); }, $values));

echo "Done.", PHP_EOL;
