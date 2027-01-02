<?php
namespace conversions\typed_property_assign_value_known;

// The value of an assignment to a typed property: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class P {
    public int $i = 0;
    public static int $st = 0;
}

// the value of the assignment is the value stored: converted to the property's type
row('($p->i = "5")', function () { $p = new P; var_dump($p->i = "5"); });
row('($p->i .= "2")', function () { $p = new P; $p->i = 3; var_dump($p->i .= "2"); });
row('($p->i += "2")', function () { $p = new P; $p->i = 3; var_dump($p->i += "2"); });
row('(P::$st = "5")', function () { var_dump(P::$st = "5"); });
