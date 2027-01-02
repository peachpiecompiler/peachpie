<?php
declare(strict_types=1);
namespace conversions\typed_property_php8_strict;

// PHP 8 typed properties (unions, promoted), compiled path, strict file: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class P {
    public int|string $u = 0;
    public int|float $n = 0;
    public ?string $ns = null;
    public static int|string $su = 0;
    function __construct(public int $c = 0, public int|string $cu = 0) {}
}

foreach (['"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true, '[]' => []] as $k => $v) {
    row("int|string = $k", function () use ($v) { $p = new P; $p->u = $v; var_dump($p->u); });
    row("int|float = $k", function () use ($v) { $p = new P; $p->n = $v; var_dump($p->n); });
    row("?string = $k", function () use ($v) { $p = new P; $p->ns = $v; var_dump($p->ns); });
    row("static int|string = $k", function () use ($v) { P::$su = $v; var_dump(P::$su); });
    row("promoted int = $k", function () use ($v) { $p = new P; $p->c = $v; var_dump($p->c); });
    row("promoted int|string = $k", function () use ($v) { $p = new P; $p->cu = $v; var_dump($p->cu); });
}

row('int|string .= "x"', function () { $p = new P; $p->u = 3; $p->u .= "x"; var_dump($p->u); });
row('int|float /= 2', function () { $p = new P; $p->n = 3; $p->n /= 2; var_dump($p->n); });
row('list() int|string = 1.5', function () { $p = new P; [$p->u] = [1.5]; var_dump($p->u); });
row('new P("5", 1.5)', function () { $p = new P("5", 1.5); var_dump($p->c, $p->cu); });
