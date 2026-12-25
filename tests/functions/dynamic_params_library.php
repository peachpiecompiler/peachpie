<?php
// a library function with a variadic (params) parameter called by name at run time
$g = "array_map";
var_dump($g("strlen", ["ab", "c"]));
var_dump(call_user_func("array_map", "strlen", ["ab"]));
var_dump(call_user_func_array("max", [1, 3, 2]));
$g = "max";
var_dump($g(1, 3, 2));
echo "Done.\n";
