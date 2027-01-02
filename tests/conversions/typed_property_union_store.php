<?php
namespace conversions\typed_property_union_store;

// Stores to union-typed properties (PHP 8): a value that converts to no member is a TypeError worded by the runtime from the property: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

trait T {
    public int|string $tu = 0;
}

class P {
    use T;
    public int|string $u = 0;
    public int|string|null $un = null;
    public static int|float $su = 0;
}

foreach (['5' => 5, '"5"' => "5", '1.5' => 1.5, '"x"' => "x", 'true' => true, 'null' => null, '[]' => []] as $k => $v) {
    row("int|string = $k", function () use ($v) { $p = new P; $p->u = $v; var_dump($p->u); });
    row("int|string|null = $k", function () use ($v) { $p = new P; $p->un = $v; var_dump($p->un); });
    row("static int|float = $k", function () use ($v) { P::$su = $v; var_dump(P::$su); });
    row("trait int|string = $k", function () use ($v) { $p = new P; $p->tu = $v; var_dump($p->tu); });
}
row('($p->u = 1.0)', function () { $p = new P; var_dump($p->u = 1.0); });
row('($p->u = [])', function () { $p = new P; var_dump($p->u = []); });
row('TypeError message', function () { $p = new P; try { $p->u = []; } catch (\TypeError $e) { echo strpos($e->getMessage(), 'int') !== false ? 'names the type' : 'no type'; } });
