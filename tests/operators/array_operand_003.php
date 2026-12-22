<?php
namespace operators\array_operand_003;

// An operator whose left operand is typed (string, bool, float) and whose right operand is an array.
// PHP names the left operand's own type in the TypeError. PeachPie converts some typed operands
// to a number before the operation, so the message names "int" (as in div_003).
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

$ops = [
  '+'  => [function (string $a, $b) { return $a + $b; },  function (bool $a, $b) { return $a + $b; },  function (float $a, $b) { return $a + $b; }],
  '-'  => [function (string $a, $b) { return $a - $b; },  function (bool $a, $b) { return $a - $b; },  function (float $a, $b) { return $a - $b; }],
  '*'  => [function (string $a, $b) { return $a * $b; },  function (bool $a, $b) { return $a * $b; },  function (float $a, $b) { return $a * $b; }],
  '%'  => [function (string $a, $b) { return $a % $b; },  function (bool $a, $b) { return $a % $b; },  function (float $a, $b) { return $a % $b; }],
  '**' => [function (string $a, $b) { return $a ** $b; }, function (bool $a, $b) { return $a ** $b; }, function (float $a, $b) { return $a ** $b; }],
  '<<' => [function (string $a, $b) { return $a << $b; }, function (bool $a, $b) { return $a << $b; }, function (float $a, $b) { return $a << $b; }],
  '>>' => [function (string $a, $b) { return $a >> $b; }, function (bool $a, $b) { return $a >> $b; }, function (float $a, $b) { return $a >> $b; }],
  '&'  => [function (string $a, $b) { return $a & $b; },  function (bool $a, $b) { return $a & $b; },  function (float $a, $b) { return $a & $b; }],
  '|'  => [function (string $a, $b) { return $a | $b; },  function (bool $a, $b) { return $a | $b; },  function (float $a, $b) { return $a | $b; }],
  '^'  => [function (string $a, $b) { return $a ^ $b; },  function (bool $a, $b) { return $a ^ $b; },  function (float $a, $b) { return $a ^ $b; }],
];

foreach ($ops as $op => [$s, $b, $d]) {
  echo "string $op array: "; show(function () use ($s) { return $s("5", [2]); });
  echo "bool $op array: "; show(function () use ($b) { return $b(true, [2]); });
  echo "float $op array: "; show(function () use ($d) { return $d(5.5, [2]); });
  echo "string, bool, float $op int: "; show(function () use ($s, $b, $d) { return [$s("6", 3), $b(true, 3), $d(6.5, 3)]; });
}
