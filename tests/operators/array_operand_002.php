<?php
namespace operators\array_operand_002;

// The TypeError of an arithmetic, bitwise or shift operator with an array operand,
// through the forms the compiler emits: values, typed operands, compound assignment,
// references and literals. Operations that succeed are listed too.
// E_DEPRECATED is off: PeachPie doesn't raise the float-to-int deprecation (#1214).

\error_reporting(\E_ALL & ~\E_DEPRECATED);

function show($f) {
  try {
    $r = $f();
    echo \gettype($r), " ", \var_export($r, true);
  } catch (\Throwable $e) {
    echo \get_class($e), ": ", $e->getMessage();
  }
  echo "\n";
}

// each operator on its own, so the first TypeError doesn't hide the others
$ops = [
  '+'  => [function ($a, $b) { return $a + $b; },  function (int $a, $b) { return $a + $b; },  function ($a, int $b) { return $a + $b; },  function (float $a, $b) { return $a + $b; },  function (array $a, int $b) { return $a + $b; },  function ($a, $b) { $a += $b; return $a; },  function (&$a, $b) { $a += $b; return $a; },  function (int $a, $b) { $a += $b; return $a; }],
  '-'  => [function ($a, $b) { return $a - $b; },  function (int $a, $b) { return $a - $b; },  function ($a, int $b) { return $a - $b; },  function (float $a, $b) { return $a - $b; },  function (array $a, int $b) { return $a - $b; },  function ($a, $b) { $a -= $b; return $a; },  function (&$a, $b) { $a -= $b; return $a; },  function (int $a, $b) { $a -= $b; return $a; }],
  '*'  => [function ($a, $b) { return $a * $b; },  function (int $a, $b) { return $a * $b; },  function ($a, int $b) { return $a * $b; },  function (float $a, $b) { return $a * $b; },  function (array $a, int $b) { return $a * $b; },  function ($a, $b) { $a *= $b; return $a; },  function (&$a, $b) { $a *= $b; return $a; },  function (int $a, $b) { $a *= $b; return $a; }],
  '%'  => [function ($a, $b) { return $a % $b; },  function (int $a, $b) { return $a % $b; },  function ($a, int $b) { return $a % $b; },  function (float $a, $b) { return $a % $b; },  function (array $a, int $b) { return $a % $b; },  function ($a, $b) { $a %= $b; return $a; },  function (&$a, $b) { $a %= $b; return $a; },  function (int $a, $b) { $a %= $b; return $a; }],
  '**' => [function ($a, $b) { return $a ** $b; }, function (int $a, $b) { return $a ** $b; }, function ($a, int $b) { return $a ** $b; }, function (float $a, $b) { return $a ** $b; }, function (array $a, int $b) { return $a ** $b; }, function ($a, $b) { $a **= $b; return $a; }, function (&$a, $b) { $a **= $b; return $a; }, function (int $a, $b) { $a **= $b; return $a; }],
  '<<' => [function ($a, $b) { return $a << $b; }, function (int $a, $b) { return $a << $b; }, function ($a, int $b) { return $a << $b; }, function (float $a, $b) { return $a << $b; }, function (array $a, int $b) { return $a << $b; }, function ($a, $b) { $a <<= $b; return $a; }, function (&$a, $b) { $a <<= $b; return $a; }, function (int $a, $b) { $a <<= $b; return $a; }],
  '>>' => [function ($a, $b) { return $a >> $b; }, function (int $a, $b) { return $a >> $b; }, function ($a, int $b) { return $a >> $b; }, function (float $a, $b) { return $a >> $b; }, function (array $a, int $b) { return $a >> $b; }, function ($a, $b) { $a >>= $b; return $a; }, function (&$a, $b) { $a >>= $b; return $a; }, function (int $a, $b) { $a >>= $b; return $a; }],
  '&'  => [function ($a, $b) { return $a & $b; },  function (int $a, $b) { return $a & $b; },  function ($a, int $b) { return $a & $b; },  function (float $a, $b) { return $a & $b; },  function (array $a, int $b) { return $a & $b; },  function ($a, $b) { $a &= $b; return $a; },  function (&$a, $b) { $a &= $b; return $a; },  function (int $a, $b) { $a &= $b; return $a; }],
  '|'  => [function ($a, $b) { return $a | $b; },  function (int $a, $b) { return $a | $b; },  function ($a, int $b) { return $a | $b; },  function (float $a, $b) { return $a | $b; },  function (array $a, int $b) { return $a | $b; },  function ($a, $b) { $a |= $b; return $a; },  function (&$a, $b) { $a |= $b; return $a; },  function (int $a, $b) { $a |= $b; return $a; }],
  '^'  => [function ($a, $b) { return $a ^ $b; },  function (int $a, $b) { return $a ^ $b; },  function ($a, int $b) { return $a ^ $b; },  function (float $a, $b) { return $a ^ $b; },  function (array $a, int $b) { return $a ^ $b; },  function ($a, $b) { $a ^= $b; return $a; },  function (&$a, $b) { $a ^= $b; return $a; },  function (int $a, $b) { $a ^= $b; return $a; }],
];

$values = ['int' => 2, 'float' => 2.5, 'numeric string' => "2", 'null' => null, 'true' => true, 'false' => false];

foreach ($ops as $op => [$vv, $lv, $vl, $dv, $al, $assign, $assign_ref, $assign_long]) {
  echo "operator $op:\n";
  foreach ($values as $name => $v) {
    echo "  [5] $op $name: "; show(function () use ($vv, $v) { return $vv([5], $v); });
    echo "  $name $op [5]: "; show(function () use ($vv, $v) { return $vv($v, [5]); });
  }
  echo "  reference to array $op int: "; show(function () use ($vv) { $x = [5]; $r = &$x; return $vv($r, 2); });
  echo "  typed int $op array: "; show(function () use ($lv) { return $lv(5, [2]); });
  echo "  array $op typed int: "; show(function () use ($vl) { return $vl([5], 2); });
  if ($op !== '%') { // float % array: the TypeError names "int" (array_operand_003)
    echo "  typed float $op array: "; show(function () use ($dv) { return $dv(5.5, [2]); });
  }
  echo "  typed array $op int: "; show(function () use ($al) { return $al([5], 2); });
  echo "  array $op= int: "; show(function () use ($assign) { return $assign([5], 2); });
  echo "  int $op= array: "; show(function () use ($assign) { return $assign(5, [2]); });
  echo "  reference array $op= int: "; show(function () use ($assign_ref) { $x = [5]; return $assign_ref($x, 2); });
  echo "  typed int $op= array: "; show(function () use ($assign_long) { return $assign_long(5, [2]); });
  echo "  succeeds: "; show(function () use ($vv, $lv, $vl, $dv, $assign, $assign_ref, $assign_long) { $x = 6; return [$vv(6, 3), $vv("6", true), $lv(6, 3), $vl(6, 3), $dv(6.0, 3), $assign(6, 3), $assign_ref($x, 3), $assign_long(6, "3")]; });
}

echo "literal operands:\n";
echo "  [5] + 2: "; show(function () { return [5] + 2; });
echo "  5 - [2]: "; show(function () { return 5 - [2]; });
echo "  [5] * 2: "; show(function () { return [5] * 2; });
echo "  5 % [2]: "; show(function () { return 5 % [2]; });
echo "  [5] ** 2: "; show(function () { return [5] ** 2; });
echo "  [5] << 2: "; show(function () { return [5] << 2; });
echo "  5 >> [2]: "; show(function () { return 5 >> [2]; });
echo "  [5] & 2: "; show(function () { return [5] & 2; });
echo "  5 | [2]: "; show(function () { return 5 | [2]; });
echo "  2.5 ^ [2]: "; show(function () { return 2.5 ^ [2]; });

echo "right operand is evaluated before the TypeError:\n";
function f() { echo "f() "; return 1; }
echo "  [5] << f(): "; show(function () { $a = [5]; return $a << f(); });
echo "  [5] & f(): "; show(function () { $a = [5]; return $a & f(); });
echo "  [5] - f(): "; show(function () { $a = [5]; return $a - f(); });

echo "unary operators:\n";
function minus($a) { return -$a; }
function plus($a) { return +$a; }
function bitnot($a) { return ~$a; }
function minus_array(array $a) { return -$a; }
function plus_array(array $a) { return +$a; }
function bitnot_array(array $a) { return ~$a; }
foreach (['minus', 'plus', 'bitnot', 'minus_array', 'plus_array', 'bitnot_array'] as $name) {
  $fn = __NAMESPACE__ . "\\$name";
  echo "  $name([5]): "; show(function () use ($fn) { return $fn([5]); });
  echo "  $name(reference to array): "; show(function () use ($fn) { $x = [5]; $r = &$x; return $fn($r); });
}
echo "  succeeds: "; show(function () { return [minus(5), minus("5"), minus(-2.5), minus(null), minus(true), plus(5), plus("5"), plus(-2.5), plus(null), bitnot(5)]; });
echo "  -[5]: "; show(function () { return -[5]; });
echo "  ~[5]: "; show(function () { return ~[5]; });
