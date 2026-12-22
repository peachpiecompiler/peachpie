<?php
namespace operators\array_operand_001;

// Every arithmetic and bitwise operator with an array operand.
// PHP 8 throws TypeError "Unsupported operand types: ..." for all of them, except array + array (union).

function show($f) {
  try {
    $r = $f();
    echo \gettype($r), " ", \var_export($r, true);
  } catch (\Throwable $e) {
    echo \get_class($e), ": ", $e->getMessage();
  }
  echo "\n";
}

function binary($op, $a, $b) {
  switch ($op) {
    case '+': return $a + $b;
    case '-': return $a - $b;
    case '*': return $a * $b;
    case '/': return $a / $b;
    case '%': return $a % $b;
    case '**': return $a ** $b;
    case '<<': return $a << $b;
    case '>>': return $a >> $b;
    case '&': return $a & $b;
    case '|': return $a | $b;
    case '^': return $a ^ $b;
  }
}

function compound($op, $a, $b) {
  switch ($op) {
    case '+': $a += $b; break;
    case '-': $a -= $b; break;
    case '*': $a *= $b; break;
    case '/': $a /= $b; break;
    case '%': $a %= $b; break;
    case '**': $a **= $b; break;
    case '<<': $a <<= $b; break;
    case '>>': $a >>= $b; break;
    case '&': $a &= $b; break;
    case '|': $a |= $b; break;
    case '^': $a ^= $b; break;
  }
  return $a;
}

function unary($op, $a) {
  switch ($op) {
    case '-': return -$a;
    case '+': return +$a;
    case '~': return ~$a;
  }
}

$cases = [
  'array, int' => [[5], 2],
  'int, array' => [5, [2]],
  'array, array' => [[5], [2]],
];

foreach (['+', '-', '*', '/', '%', '**', '<<', '>>', '&', '|', '^'] as $op) {
  foreach ($cases as $name => [$a, $b]) {
    echo "$name: \$a $op \$b: ";
    show(function () use ($op, $a, $b) { return binary($op, $a, $b); });
    echo "$name: \$a $op= \$b: ";
    show(function () use ($op, $a, $b) { return compound($op, $a, $b); });
  }
}

foreach (['-', '+', '~'] as $op) {
  echo "{$op}array: ";
  show(function () use ($op) { return unary($op, [5]); });
}
