<?php
declare(strict_types=1);
// a library parameter of CLR type int (str_repeat's $times) converts as PHP int, in the calling file's mode
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }
function show($label, $v) {
    echo $label, ": ";
    try { var_dump(str_repeat("a", $v)); } catch (\TypeError $e) { echo message($e), "\n"; }
}
set_error_handler(function ($no, $str) { echo "[", $no == E_DEPRECATED ? "deprecated" : ($no == E_WARNING ? "warning" : $no), "] "; return true; });
show('3', 3);
show('"3"', "3");
show('"3abc"', "3abc");
show('"abc"', "abc");
show('3.0', 3.0);
show('3.5', 3.5);
show('null', null);
show('true', true);
// literal arguments
echo "literal: ";
try { var_dump(str_repeat("a", "3")); } catch (\TypeError $e) { echo message($e), "\n"; }
