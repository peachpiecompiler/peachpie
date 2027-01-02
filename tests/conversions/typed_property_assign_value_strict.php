<?php
declare(strict_types=1);
namespace conversions\typed_property_assign_value_strict;

// The value of an assignment to a typed property from a strict file: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class P {
    public int $i = 0;
    public ?int $n = 0;
    public float $f = 0.0;
    public string $s = "";
    public static float $sf = 0.0;
}

row('($p->i = 5)', function () { $p = new P; var_dump($p->i = 5); });
row('($p->i = "5")', function () { $p = new P; var_dump($p->i = "5"); });
row('($p->i += 2)', function () { $p = new P; $p->i = 5; var_dump($p->i += 2); });
row('($p->i .= "2")', function () { $p = new P; $p->i = 3; var_dump($p->i .= "2"); });
row('($p->f = 5)', function () { $p = new P; var_dump($p->f = 5); });
row('(P::$sf = 5)', function () { var_dump(P::$sf = 5); });
row('$a = $b = $p->f = 9', function () { $p = new P; $a = $b = $p->f = 9; var_dump($a, $b); });
row('($p->n = null)', function () { $p = new P; var_dump($p->n = null); });
row('($p->s = 12)', function () { $p = new P; var_dump($p->s = 12); });
row('($p->s .= 2)', function () { $p = new P; $p->s = "1"; var_dump($p->s .= 2); });
