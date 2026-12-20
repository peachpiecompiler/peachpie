<?php
// a coercive file and a strict one (eval'd code declares its own strict_types):
// the caller decides for arguments, the declaring file for return values

eval('declare(strict_types=1);
function strict_callee(int $x) { var_dump($x); }
function strict_return($v): int { return $v; }
function strict_call_coercive($v) { coercive_callee($v); }');

function coercive_callee(int $x) { var_dump($x); }
function coercive_return($v): int { return $v; }

// which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

echo "-- coercive caller, strict callee\n";
try { strict_callee("5"); } catch (\TypeError $e) { echo message($e), "\n"; }
try { strict_callee("abc"); } catch (\TypeError $e) { echo message($e), "\n"; }
echo "-- return of a strict routine\n";
try { var_dump(strict_return("5")); } catch (\TypeError $e) { echo message($e), "\n"; }
echo "-- return of a coercive routine\n";
try { var_dump(coercive_return("5")); } catch (\TypeError $e) { echo message($e), "\n"; }
echo "-- strict caller, coercive callee\n";
try { strict_call_coercive("5"); } catch (\TypeError $e) { echo message($e), "\n"; }
