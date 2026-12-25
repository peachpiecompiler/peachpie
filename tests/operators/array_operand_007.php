<?php
namespace operators\array_operand_007;

// ++ and -- on an array. PHP 7.4: no effect and no message, the variable keeps the array.
// PHP 8: TypeError "Cannot increment array" / "Cannot decrement array" (PeachPie gives another message, #1298).
// Each row runs directly, through $f() and call_user_func() of a function containing the operator, and through eval().

\error_reporting(\E_ALL & ~\E_DEPRECATED);

function result($f) {
  try {
    $r = $f();
    return \gettype($r) . " " . \str_replace("\n", " ", \var_export($r, true));
  } catch (\Throwable $e) {
    return \get_class($e) . ": " . $e->getMessage();
  }
}

function post_inc($a) { $r = $a++; return [$r, $a]; }
function pre_inc($a) { $r = ++$a; return [$r, $a]; }
function post_dec($a) { $r = $a--; return [$r, $a]; }
function pre_dec($a) { $r = --$a; return [$r, $a]; }
function inc_ref($a) { $r = &$a; $r++; return $a; }
function inc_twice($a) { $a++; $a++; return $a; }
function inc_then_count($a) { $a++; return \count($a); }
class C { public $p = [5]; static $s = [5]; }
function inc_prop($a) { $o = new C; $o->p = $a; $o->p++; return $o->p; }
function dec_elem($a) { $x = ['k' => $a]; $x['k']--; return $x['k']; }
function inc_static($a) { C::$s = $a; C::$s++; return C::$s; }

$codes = [
  'post_inc' => '$r = $a++; return [$r, $a];',
  'pre_inc' => '$r = ++$a; return [$r, $a];',
  'post_dec' => '$r = $a--; return [$r, $a];',
  'pre_dec' => '$r = --$a; return [$r, $a];',
  'inc_ref' => '$r = &$a; $r++; return $a;',
  'inc_twice' => '$a++; $a++; return $a;',
  'inc_then_count' => '$a++; return count($a);',
  'inc_prop' => '$o = new \operators\array_operand_007\C; $o->p = $a; $o->p++; return $o->p;',
  'dec_elem' => '$x = ["k" => $a]; $x["k"]--; return $x["k"];',
  'inc_static' => '\operators\array_operand_007\C::$s = $a; \operators\array_operand_007\C::$s++; return \operators\array_operand_007\C::$s;',
];

foreach ($codes as $fn => $code) {
  foreach (['[5]' => [5], '[]' => [], '[1,2]' => [1, 2]] as $an => $a) {
    $f = __NAMESPACE__ . "\\$fn";
    $direct = result(function () use ($fn, $a) {
      switch ($fn) {
        case 'post_inc': return post_inc($a);   case 'pre_inc': return pre_inc($a);
        case 'post_dec': return post_dec($a);   case 'pre_dec': return pre_dec($a);
        case 'inc_ref': return inc_ref($a);     case 'inc_twice': return inc_twice($a);
        case 'inc_then_count': return inc_then_count($a);
        case 'inc_prop': return inc_prop($a);   case 'dec_elem': return dec_elem($a);
        case 'inc_static': return inc_static($a);
      }
    });
    $paths = [
      '$f()' => result(function () use ($f, $a) { return $f($a); }),
      'call_user_func' => result(function () use ($f, $a) { return \call_user_func($f, $a); }),
      'eval' => result(function () use ($a, $code) { return eval($code); }),
    ];
    echo "$fn($an): $direct";
    foreach ($paths as $p => $r) {
      if ($r !== $direct) echo " ### $p: $r";
    }
    echo "\n";
  }
}
