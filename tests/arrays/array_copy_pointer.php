<?php
// The internal pointer of a copied array (#1322).
function show($label, array $a) { echo $label, ': '; var_dump(current($a)); }
function advanced() { $a = [1, 2, 3]; next($a); return $a; }
function exhausted() { $a = [1, 2, 3]; end($a); next($a); return $a; }
function byValue(array $x) { return current($x); }

// 1. a copy keeps the position
$a = advanced();
$b = $a;
show('assign', $b);
echo 'by value: '; var_dump(byValue($a));

// 2. the copy and the original move on their own
next($b);
show('copy moved', $b);
show('original', $a);

// 3. a write to the copy keeps the position
$a = advanced();
$b = $a;
$b[] = 4;
show('copy written', $b);
show('original', $a);

// 4. a copy of an exhausted array, only read
$a = exhausted();
$b = $a;
show('exhausted copy', $b);
echo 'exhausted by value: '; var_dump(byValue($a));

// 5. a copy of an exhausted array, written
$a = exhausted();
$b = $a;
$b[] = 4;
show('exhausted copy written', $b);
show('exhausted original', $a);

// 6. the position is on an element that was removed
$a = [1, 2, 3]; next($a); unset($a[1]);
$b = $a;
show('removed', $b);

// 7. an object's array property, cloned
$o = new stdClass; $o->a = advanced();
$c = clone $o;
show('clone', $c->a);

echo "Done.\n";
