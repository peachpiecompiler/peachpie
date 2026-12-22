<?php
namespace operators\array_operand_004;

// Bitwise and shift operators where one operand is known to be an integer and the
// other may be an array, plus & | ^ on strings, which must stay bytewise string operations.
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

function f($v) { echo "f called; "; return $v; }

// & | ^ on strings: bytewise, result is a string
function strings($a, $b) {
  show(function () use ($a, $b) { return $a & $b; });
  show(function () use ($a, $b) { return $a | $b; });
  show(function () use ($a, $b) { return $a ^ $b; });
  show(function () use ($a) { return $a & "12"; });
  show(function () use ($b) { $s = "5"; return $s | $b; });
  show(function () use ($a, $b) { $x = $a; $x ^= $b; return $x; });
  show(function () use ($a, $b) { $x = $a; $r = &$x; $r &= $b; return $x; });
}
echo "strings:\n";
strings("ab", "cd");
strings("12", "3");
strings("5", 3);
strings(3, "5");

// integer literal or integer variable on one side
// (no literal on the left of & | ^: PHP's compiler moves it to the right, so its message reads "array & int")
function mixed($v) {
  show(function () use ($v) { return $v << 2; });
  show(function () use ($v) { return 5 << $v; });
  show(function () use ($v) { return $v >> 1; });
  show(function () use ($v) { return 64 >> $v; });
  show(function () use ($v) { return $v & 0xff; });
  show(function () use ($v) { $i = \count([1, 2, 3]); return $i & $v; });
  show(function () use ($v) { return $v | 8; });
  show(function () use ($v) { $i = \strlen("abcd"); return $i | $v; });
  show(function () use ($v) { return $v ^ 1; });
  show(function () use ($v) { $i = \intdiv(7, 2); return $i ^ $v; });
  show(function () use ($v) { $x = $v; $x <<= 3; return $x; });
  show(function () use ($v) { $x = $v; $x &= 6; return $x; });
  show(function () use ($v) { $i = 7; $i |= $v; return $i; });
  show(function () use ($v) { return $v << f(1); });
  show(function () use ($v) { return f(1) << $v; });
}
foreach ([3, 3.7, "6", null, true, false, [5], []] as $v) {
  echo \var_export($v, true), ":\n";
  mixed($v);
}
