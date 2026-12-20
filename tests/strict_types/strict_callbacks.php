<?php
declare(strict_types=1);
// calls made by the runtime or a library function are coercive, even from a strict file

function f(int $x) { var_dump($x); return 0; }
class A {
    function m(int $x) { var_dump($x); }
    function __invoke(int $x) { var_dump($x); }
    static function sm(int $x) { var_dump($x); }
}
// which value made it throw; the message wording is #1213, tested in conversions/param_narrow_type
function message($e) { return get_class($e) . (preg_match('/, (\S+) (given|returned)/', $e->getMessage(), $m) ? " ($m[1])" : ""); }

function show($label, $fn) {
    echo $label, ": ";
    try { $fn(); } catch (\TypeError $e) { echo message($e), "\n"; }
}

show('array_map', fn() => array_map('f', ["1"]));
show('usort', function () { $a = ["2", "1"]; usort($a, fn(int $x, int $y) => $x <=> $y); var_dump($a); });
show('ReflectionFunction::invoke', fn() => (new ReflectionFunction('f'))->invoke("1"));
show('ReflectionMethod::invoke', fn() => (new ReflectionMethod('A', 'm'))->invoke(new A, "1"));
show('Closure::call', fn() => (function (int $x) { var_dump($x); })->call(new A, "1"));
show('__invoke', fn() => (new A)->__invoke("1"));
show('$f()', function () { $f = 'f'; $f("1"); });
show('$obj->$m()', function () { $o = new A; $m = 'm'; $o->$m("1"); });
show('[$o, m]()', function () { $c = [new A, 'm']; $c("1"); });
show('$closure()', function () { $c = function (int $x) { var_dump($x); }; $c("1"); });
show('$obj()', function () { $o = new A; $o("1"); });
show("'A::sm'()", function () { $c = 'A::sm'; $c("1"); });
show("['A', 'sm']()", function () { $c = ['A', 'sm']; $c("1"); });
show('Closure::fromCallable()()', function () { $c = Closure::fromCallable('f'); $c("1"); });
show('$f = strlen', function () { $f = 'strlen'; var_dump($f(1)); });
