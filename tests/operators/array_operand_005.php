<?php
namespace operators\array_operand_005;

// Arithmetic and bitwise operators with an array operand, beyond array_operand_001:
// empty arrays and arrays with more than one element, every scalar type on either side,
// compound assignment on a variable, a reference, a property, an array element and a static,
// unary operators, typed int parameters and the order of side effects.
// PHP 7.4: + - * / and unary - + ~ throw Error "Unsupported operand types" (array + array is the union),
// % << >> & | ^ convert an array as (int) does, ** gives 0 for an array base and 1 for an array exponent.
// PHP 8: TypeError "Unsupported operand types: <type> <op> <type>", except array + array.
// Each row runs directly, through $f(), call_user_func() and eval(); a path that differs from the direct call is printed.
// Not here: non-numeric strings (#1296), % by zero (#1297), ++/-- (array_operand_007),
// float, string and bool typed operands (array_operand_003).
// Operands written as literals (e.g. [5] - 2) are a compile-time fatal error in PHP 7.4; PeachPie throws the
// catchable Error at run time instead, a known difference, so they are not tested here.

\error_reporting(\E_ALL & ~\E_DEPRECATED);

function result($f) {
  try {
    $r = $f();
    return \gettype($r) . " " . \str_replace("\n", " ", \var_export($r, true));
  } catch (\Throwable $e) {
    return \get_class($e) . ": " . $e->getMessage();
  }
}

function bin($op, $a, $b) {
  switch ($op) {
    case '+': return $a + $b;   case '-': return $a - $b;
    case '*': return $a * $b;   case '/': return $a / $b;
    case '%': return $a % $b;   case '**': return $a ** $b;
    case '<<': return $a << $b; case '>>': return $a >> $b;
    case '&': return $a & $b;   case '|': return $a | $b;
    case '^': return $a ^ $b;
  }
}

function compound($op, $a, $b) {
  switch ($op) {
    case '+': $a += $b; break;   case '-': $a -= $b; break;
    case '*': $a *= $b; break;   case '/': $a /= $b; break;
    case '%': $a %= $b; break;   case '**': $a **= $b; break;
    case '<<': $a <<= $b; break; case '>>': $a >>= $b; break;
    case '&': $a &= $b; break;   case '|': $a |= $b; break;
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

// an integer literal on one side: the (PhpValue, long) and (long, PhpValue) forms
function lit($op, $a, $left) {
  switch ($op) {
    case '+': return $left ? $a + 2 : 2 + $a;
    case '-': return $left ? $a - 2 : 2 - $a;
    case '*': return $left ? $a * 2 : 2 * $a;
    case '/': return $left ? $a / 2 : 2 / $a;
    case '%': return $left ? $a % 2 : 2 % $a;
  }
}

// prints the direct call's result, and each other path whose result differs
function row($label, $name, array $args, $code) {
  $direct = result(function () use ($name, $args) { return call($name, $args); });
  $paths = [
    '$f()' => result(function () use ($name, $args) { $f = __NAMESPACE__ . "\\$name"; return $f(...$args); }),
    'call_user_func' => result(function () use ($name, $args) { return \call_user_func(__NAMESPACE__ . "\\$name", ...$args); }),
    'eval' => result(function () use ($args, $code) { [$op, $a, $b] = $args + [null, null, null]; return eval($code); }),
  ];
  echo $label, ": ", $direct;
  foreach ($paths as $p => $r) {
    if ($r !== $direct) echo " ### $p: $r";
  }
  echo "\n";
}

function call($name, $args) {
  switch ($name) {
    case 'bin': return bin(...$args);
    case 'compound': return compound(...$args);
    case 'unary': return unary(...$args);
    case 'lit': return lit(...$args);
  }
}

$ops = ['+', '-', '*', '/', '%', '**', '<<', '>>', '&', '|', '^'];
$others = ['int 3' => 3, 'float 2.5' => 2.5, 'string "3"' => "3", 'null' => null, 'true' => true, 'false' => false];
$arrays = ['[5]' => [5], '[]' => [], '[0]' => [0], '[1,2]' => [1, 2]];

// % by zero is #1297
function zero($op, $b) { return $op === '%' && (\is_array($b) ? !$b : (int)$b == 0); }

echo "== array OP other, other OP array\n";
foreach ($ops as $op) {
  foreach ($arrays as $an => $a) {
    foreach ($others as $on => $o) {
      if (!zero($op, $o)) {
        row("$an $op $on", 'bin', [$op, $a, $o], "return \$a $op \$b;");
        row("$an $op= $on", 'compound', [$op, $a, $o], "\$a $op= \$b; return \$a;");
      }
      if (!zero($op, $a)) {
        row("$on $op $an", 'bin', [$op, $o, $a], "return \$a $op \$b;");
        row("$on $op= $an", 'compound', [$op, $o, $a], "\$a $op= \$b; return \$a;");
      }
    }
  }
}

echo "== array OP array\n";
foreach ($ops as $op) {
  foreach ($arrays as $an => $a) {
    foreach ($arrays as $bn => $b) {
      if (zero($op, $b)) continue;
      row("$an $op $bn", 'bin', [$op, $a, $b], "return \$a $op \$b;");
      row("$an $op= $bn", 'compound', [$op, $a, $b], "\$a $op= \$b; return \$a;");
    }
  }
}

echo "== unary\n";
foreach (['-', '+', '~'] as $op) {
  foreach ($arrays as $an => $a) {
    row("$op$an", 'unary', [$op, $a], "return $op\$a;");
  }
}

// At 7.x, + - * / % unary - + ~ and & | ^ run copies of the 8.x operator bodies (only the array branch differs),
// so their non-array operands are compared at both levels here (an operand converting to 0 is not a divisor).
echo "== + - * / %, non-array operands\n";
foreach (['+', '-', '*', '/', '%'] as $op) {
  foreach ($others as $an => $a) {
    foreach ($others as $bn => $b) {
      if (($op === '/' && !$b) || zero($op, $b)) continue;
      row("$an $op $bn", 'bin', [$op, $a, $b], "return \$a $op \$b;");
    }
    row("$an $op 2", 'lit', [$op, $a, true], "return \$a $op 2;");
    if (($op !== '/' || $a) && !zero($op, $a)) row("2 $op $an", 'lit', [$op, $a, false], "return 2 $op \$a;");
  }
}

// Not here: ~ on null, bool and string (PeachPie gives NULL or fails where PHP throws, or inverts the bytes),
// ~ on a float through eval() (the compiled eval code reads the float as an integer; a Debug build stops on an assertion).
echo "== unary, non-array operands\n";
foreach (['-', '+'] as $op) {
  foreach ($others as $on => $o) {
    row("$op$on", 'unary', [$op, $o], "return $op\$a;");
  }
}
foreach (['int 3' => 3, 'int -1' => -1] as $on => $o) {
  row("~$on", 'unary', ['~', $o], "return ~\$a;");
}

echo "== & | ^, non-array operands\n";
$bitwise = ['int 6' => 6, 'float 2.5' => 2.5, 'string "3"' => "3", 'string "ab"' => "ab", 'string "  x"' => "  x", 'null' => null, 'true' => true];
foreach (['&', '|', '^'] as $op) {
  foreach ($bitwise as $an => $a) {
    foreach ($bitwise as $bn => $b) {
      $nn = function ($v) { return \is_string($v) && !\is_numeric($v); };
      if (!(\is_string($a) && \is_string($b)) && ($nn($a) || $nn($b))) continue; // a non-numeric string as a number is #1296
      if ($op === '^' && \is_string($a) && $a === $b) continue; // NUL bytes: PeachPie's var_export() writes them as a plain character
      row("$an $op $bn", 'bin', [$op, $a, $b], "return \$a $op \$b;");
    }
  }
}

echo "== compound assignment on places\n";
class C { public $p; static $s; }
function show($label, $f) { echo $label, ": ", result($f), "\n"; }
foreach (['-', '+', '%', '**', '<<', '&'] as $op) {
  show("reference $op= 2", function () use ($op) { $a = [5]; $r = &$a; switch ($op) { case '-': $r -= 2; break; case '+': $r += 2; break; case '%': $r %= 2; break; case '**': $r **= 2; break; case '<<': $r <<= 2; break; case '&': $r &= 2; break; } return $a; });
  show("property $op= 2", function () use ($op) { $o = new C; $o->p = [5]; switch ($op) { case '-': $o->p -= 2; break; case '+': $o->p += 2; break; case '%': $o->p %= 2; break; case '**': $o->p **= 2; break; case '<<': $o->p <<= 2; break; case '&': $o->p &= 2; break; } return $o->p; });
  show("element $op= 2", function () use ($op) { $x = ['k' => [5]]; switch ($op) { case '-': $x['k'] -= 2; break; case '+': $x['k'] += 2; break; case '%': $x['k'] %= 2; break; case '**': $x['k'] **= 2; break; case '<<': $x['k'] <<= 2; break; case '&': $x['k'] &= 2; break; } return $x['k']; });
  show("static $op= 2", function () use ($op) { C::$s = [5]; switch ($op) { case '-': C::$s -= 2; break; case '+': C::$s += 2; break; case '%': C::$s %= 2; break; case '**': C::$s **= 2; break; case '<<': C::$s <<= 2; break; case '&': C::$s &= 2; break; } return C::$s; });
  show("int $op= array element", function () use ($op) { $i = 7; $x = [[1, 2]]; switch ($op) { case '-': $i -= $x[0]; break; case '+': $i += $x[0]; break; case '%': $i %= $x[0]; break; case '**': $i **= $x[0]; break; case '<<': $i <<= $x[0]; break; case '&': $i &= $x[0]; break; } return $i; });
}

echo "== typed int operand\n";
function int_add(int $i, $a) { return $i + $a; }
function int_div(int $i, $a) { return $a / $i; }
function int_mod(int $i, $a) { return $i % $a; }
function int_pow(int $i, $a) { return $a ** $i; }
function int_shl(int $i, $a) { return $i << $a; }
function int_xor(int $i, $a) { return $a ^ $i; }
foreach (['int_add', 'int_div', 'int_mod', 'int_pow', 'int_shl', 'int_xor'] as $fn) {
  foreach ($arrays as $an => $a) {
    if ($fn === 'int_mod' && !$a) continue;
    $f = __NAMESPACE__ . "\\$fn";
    show("$fn(3, $an)", function () use ($f, $a) { return $f(3, $a); });
    show("call_user_func $fn(3, $an)", function () use ($f, $a) { return \call_user_func($f, 3, $a); });
  }
}

echo "== side-effect order\n";
function f($v) { echo "f(", \json_encode($v), ") "; return $v; }
show("f([5]) + f(1)", function () { return f([5]) + f(1); });
show("f(1) / f([])", function () { return f(1) / f([]); });
show("f([5]) * f([2])", function () { return f([5]) * f([2]); });
show("f([1,2]) ** f(3)", function () { return f([1, 2]) ** f(3); });
show("f(2.5) ** f([5])", function () { return f(2.5) ** f([5]); });
show("f([]) | f(4)", function () { return f([]) | f(4); });
show("f(9) % f([1,2])", function () { return f(9) % f([1, 2]); });
show("-f([5])", function () { return -f([5]); });
show("f([1]) + f([2, 3])", function () { return f([1]) + f([2, 3]); });
