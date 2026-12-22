<?php
namespace operators\div_002;

// The TypeError text of a division with an array operand, through every form the compiler emits.

function show($f) {
  try {
    $r = $f();
    echo \gettype($r), " ", \var_export($r, true);
  } catch (\Throwable $e) {
    echo \get_class($e), ": ", $e->getMessage();
  }
  echo "\n";
}

function value_value($a, $b) { return $a / $b; }
function long_value(int $a, $b) { return $a / $b; }
function double_value(float $a, $b) { return $a / $b; }
function number_value(int $a, $b) { return ($a + 1) / $b; }
function array_long(array $a, int $b) { return $a / $b; }
function array_array(array $a, array $b) { return $a / $b; }
function assign_value($a, $b) { $a /= $b; return $a; }
function assign_long($a, int $b) { $a /= $b; return $a; }
function assign_ref(&$a, $b) { $a /= $b; return $a; }

$res = \fopen("php://memory", "r");
$values = ['int' => 2, 'float' => 2.5, 'string' => "2", 'null' => null, 'true' => true, 'false' => false,
  'array' => [2], 'object' => new \stdClass, 'resource' => $res];

echo "value / value:\n";
foreach ($values as $name => $v) {
  echo "  [5] / $name: "; show(function () use ($v) { return value_value([5], $v); });
  echo "  $name / [5]: "; show(function () use ($v) { return value_value($v, [5]); });
}

echo "typed left operand:\n";
echo "  int / array: "; show(function () { return long_value(5, [2]); });
echo "  float / array: "; show(function () { return double_value(5.5, [2]); });
echo "  number / array: "; show(function () { return number_value(5, [2]); });
echo "  array / int: "; show(function () { return array_long([5], 2); });
echo "  array / array: "; show(function () { return array_array([5], [2]); });

echo "compound assignment:\n";
echo "  array /= int: "; show(function () { return assign_value([5], 2); });
echo "  int /= array: "; show(function () { return assign_value(5, [2]); });
echo "  array /= typed int: "; show(function () { return assign_long([5], 2); });
echo "  reference array /= int: "; show(function () { $x = [5]; return assign_ref($x, 2); });

echo "literal operands:\n";
echo "  [5] / 2: "; show(function () { return [5] / 2; });
echo "  5 / [2]: "; show(function () { return 5 / [2]; });
echo "  2.5 / [2]: "; show(function () { return 2.5 / [2]; });

echo "division that succeeds:\n";
echo "  6 / 3: "; show(function () { return value_value(6, 3); });
echo "  7 / 2: "; show(function () { return long_value(7, 2); });
echo "  7.0 / \"2\": "; show(function () { return double_value(7.0, "2"); });
