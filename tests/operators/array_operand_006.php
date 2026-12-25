<?php
namespace operators\array_operand_006;

// The rows of array_operand_005 that hit other issues at PHP 7.4:
// a non-numeric or leading-numeric string next to an array (PHP 7.4 warns or notices before the result, #1296),
// and % whose divisor converts to 0 (PHP 7.4: DivisionByZeroError "Modulo by zero", #1297).
// PHP 8 throws TypeError "Unsupported operand types" for all of them, before converting the other operand.
// Each row runs directly, through $f(), call_user_func() and eval(); a path that differs from the direct call is printed.

\error_reporting(\E_ALL & ~\E_DEPRECATED);
\set_error_handler(function ($no, $str) { echo "[", $no === \E_WARNING ? "Warning" : ($no === \E_NOTICE ? "Notice" : "E$no"), ": $str] "; return true; }, \E_ALL & ~\E_DEPRECATED);

function result($f) {
  \ob_start();
  try {
    $r = $f();
    $s = \gettype($r) . " " . \str_replace("\n", " ", \var_export($r, true));
  } catch (\Throwable $e) {
    $s = \get_class($e) . ": " . $e->getMessage();
  }
  return \ob_get_clean() . $s;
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

function row($label, $name, array $args, $code) {
  $direct = result(function () use ($name, $args) { return $name === 'bin' ? bin(...$args) : compound(...$args); });
  $paths = [
    '$f()' => result(function () use ($name, $args) { $f = __NAMESPACE__ . "\\$name"; return $f(...$args); }),
    'call_user_func' => result(function () use ($name, $args) { return \call_user_func(__NAMESPACE__ . "\\$name", ...$args); }),
    'eval' => result(function () use ($args, $code) { [$op, $a, $b] = $args; return eval($code); }),
  ];
  echo $label, ": ", $direct;
  foreach ($paths as $p => $r) {
    if ($r !== $direct) echo " ### $p: $r";
  }
  echo "\n";
}

$ops = ['+', '-', '*', '/', '%', '**', '<<', '>>', '&', '|', '^'];
$arrays = ['[5]' => [5], '[]' => [], '[1,2]' => [1, 2]];

echo "== non-numeric and leading-numeric strings (#1296)\n";
foreach ($ops as $op) {
  foreach ($arrays as $an => $a) {
    foreach (['string "ab"' => "ab", 'string "5 apples"' => "5 apples"] as $on => $o) {
      row("$an $op $on", 'bin', [$op, $a, $o], "return \$a $op \$b;");
      row("$on $op $an", 'bin', [$op, $o, $a], "return \$a $op \$b;");
      row("$on $op= $an", 'compound', [$op, $o, $a], "\$a $op= \$b; return \$a;");
    }
  }
}

echo "== % by zero (#1297)\n";
foreach (['int 3' => 3, 'null' => null, 'false' => false, 'string "0"' => "0", '[5]' => [5], '[]' => []] as $xn => $x) {
  foreach (['[]' => [], 'null' => null, 'false' => false, 'int 0' => 0] as $yn => $y) {
    if (!\is_array($x) && !\is_array($y)) continue;
    row("$xn % $yn", 'bin', ['%', $x, $y], "return \$a % \$b;");
    row("$xn %= $yn", 'compound', ['%', $x, $y], "\$a %= \$b; return \$a;");
  }
}
