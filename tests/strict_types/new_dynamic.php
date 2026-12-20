<?php
declare(strict_types=1);
// new $c(...) from a strict file checks the constructor arguments in this file's mode

class A { function __construct(int $x) { var_dump($x); } }
class N { function __construct(?int $x) { var_dump($x); } }
class B {
    private function __construct(int $x) { var_dump($x); }
    static function make($v) { $c = 'B'; return new $c($v); } // private constructor, visible from B
}
// which value made it throw; the message wording is #1213
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

function show($label, $fn) {
    echo $label, ": ";
    try { $fn(); } catch (\TypeError $e) { echo message($e), "\n"; }
}

show('new $c("1")', function () { $c = 'A'; new $c("1"); });
show('new $c(1)', function () { $c = 'A'; new $c(1); });
show('new $c(1.0)', function () { $c = 'A'; new $c(1.0); });
show('new $c(null) ?int', function () { $c = 'N'; new $c(null); });
show('new $c("1") ?int', function () { $c = 'N'; new $c("1"); });
show('private new $c("1")', fn() => B::make("1"));
show('private new $c(1)', fn() => B::make(1));
// a file without strict_types converts
show('coercive new $c("1")', fn() => eval('$c = "A"; new $c("1");'));
