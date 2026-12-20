<?php
declare(strict_types=1);
// eval'd code does not inherit strict_types; it can declare its own

function f(int $x) { var_dump($x); }
// which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

try { eval('f("1");'); } catch (\TypeError $e) { echo message($e), "\n"; }
try { eval('declare(strict_types=1); f("2");'); } catch (\TypeError $e) { echo message($e), "\n"; }
try { f("3"); } catch (\TypeError $e) { echo message($e), "\n"; }
