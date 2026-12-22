<?php
namespace operators\div_003;

// A division whose left operand is a typed string or bool and whose right operand is an array.
// The compiler converts the left operand to a number before the division, so the TypeError names it "int".

function show($f) {
  try {
    $r = $f();
    echo \gettype($r), " ", \var_export($r, true);
  } catch (\Throwable $e) {
    echo \get_class($e), ": ", $e->getMessage();
  }
  echo "\n";
}

function string_value(string $a, $b) { return $a / $b; }
function bool_value(bool $a, $b) { return $a / $b; }

echo "string / array: "; show(function () { return string_value("5", [2]); });
echo "bool / array: "; show(function () { return bool_value(true, [2]); });
echo "string / int: "; show(function () { return string_value("5", 2); });
echo "bool / int: "; show(function () { return bool_value(true, 2); });
