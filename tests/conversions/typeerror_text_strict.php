<?php declare(strict_types=1);
namespace NS;
// TypeError messages of declared parameter and return types, as PHP 8.4 words them (#1213), from a strict file.
// PHP adds ", called in FILE on line N" when user code calls the routine; PeachPie does not (the callee does not know its caller), so it is cut off here.
function m($e) { echo get_class($e), ": ", explode(', called in ', $e->getMessage())[0], "\n"; }
function f(?int $x) {}
function g(int|string $x) {}
function h(int $a, string $b, float $c = 1.0, bool $d = true, array $e = [], ?\stdClass $o = null, int|float $n = 0, object $p = null) {}
function r($v): int { return $v; }
function rs($v): string { return $v; }
function rn($v): ?array { return $v; }
function ru($v): int|string|null { return $v; }
function rc($v): \stdClass { return $v; }
class A { function m(int $x) {} static function s(string $x) {} function __construct(int $x = 0) {} }
class B extends A {}
trait T { function t(int $x) {} }
class C { use T; }
$fp = fopen('php://memory', 'r');
$cases = [
  ["NS\\f", ["1"]], ["NS\\f", [true]], ["NS\\f", [false]], ["NS\\f", [1.5]], ["NS\\f", [[]]], ["NS\\f", [new \ArrayObject]], ["NS\\f", [$fp]],
  ["NS\\g", [1.5]], ["NS\\g", [false]], ["NS\\g", [null]],
  ["NS\\h", ["1", "b"]], ["NS\\h", [1, 2]], ["NS\\h", [1, "b", "1.0"]], ["NS\\h", [1, "b", 1.0, 1]], ["NS\\h", [1, "b", 1.0, true, "x"]],
  ["NS\\h", [1, "b", 1.0, true, [], 1]], ["NS\\h", [1, "b", 1.0, true, [], new \ArrayObject]], ["NS\\h", [1, "b", 1.0, true, [], null, "1"]], ["NS\\h", [1, "b", 1.0, true, [], null, 1, 1]],
];
foreach ($cases as [$fn, $args]) {
  try { $fn(...$args); } catch (\TypeError $e) { m($e); }
  try { call_user_func_array($fn, $args); } catch (\TypeError $e) { m($e); }
}
echo "direct:\n";
try { f("1"); } catch (\TypeError $e) { m($e); }
$null = null; try { g($null); } // a literal null is a compile error in PeachPie (#1224)
 catch (\TypeError $e) { m($e); }
try { h(1, 2); } catch (\TypeError $e) { m($e); }
try { h(1, "b", 1.0, 0); } catch (\TypeError $e) { m($e); }
try { h(1, "b", 1.0, true, [], null, "1"); } catch (\TypeError $e) { m($e); }
echo "return:\n";
try { r("1"); } catch (\TypeError $e) { m($e); }
try { r(1.0); } catch (\TypeError $e) { m($e); }
try { r(false); } catch (\TypeError $e) { m($e); }
try { rs(1); } catch (\TypeError $e) { m($e); }
try { rn("a"); } catch (\TypeError $e) { m($e); }
try { ru(1.5); } catch (\TypeError $e) { m($e); }
try { rc([]); } catch (\TypeError $e) { m($e); }
echo "methods:\n";
try { (new A)->m("1"); } catch (\TypeError $e) { m($e); }
try { (new B)->m("1"); } catch (\TypeError $e) { m($e); }
try { A::s(1); } catch (\TypeError $e) { m($e); }
try { new A("1"); } catch (\TypeError $e) { m($e); }
try { (new C)->t("1"); } catch (\TypeError $e) { m($e); }
try { [new A, 'm']("1"); } catch (\TypeError $e) { m($e); }
try { call_user_func('NS\A::s', 1); } catch (\TypeError $e) { m($e); }
$c = 'NS\A'; try { new $c("1"); } catch (\TypeError $e) { m($e); }
try { array_map('NS\f', ["1"]); } catch (\TypeError $e) { m($e); }
