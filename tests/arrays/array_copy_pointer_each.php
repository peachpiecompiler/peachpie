<?php
// each() on a copied array (#1322). PHP 7 only: each() was removed in PHP 8.
$a = [1, 2, 3];
next($a);

$b = $a;
echo 'assign: '; var_dump(each($b)['value'], each($b)['value'], each($b));
echo 'original: '; var_dump(each($a)['value']);

function byValue(array $x) { return each($x)['value']; }
echo 'by value: '; var_dump(byValue($a));

echo "Done.\n";
