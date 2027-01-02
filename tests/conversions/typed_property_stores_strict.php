<?php
declare(strict_types=1);
namespace conversions\typed_property_stores_strict;

// Stores to typed properties on the compiled path (the receiver's class is known), strict file: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

trait T { public int $t = 0; }

class P {
    use T;
    public int $i = 0;
    public ?int $n = null;
    public float $f = 1;
    public string $s = "";
    public bool $b = false;
    public static int $st = 0;
}

foreach (['"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true, '[]' => []] as $k => $v) {
    row("int = $k", function () use ($v) { $p = new P; $p->i = $v; var_dump($p->i); });
    row("?int = $k", function () use ($v) { $p = new P; $p->n = $v; var_dump($p->n); });
    row("float = $k", function () use ($v) { $p = new P; $p->f = $v; var_dump($p->f); });
    row("string = $k", function () use ($v) { $p = new P; $p->s = $v; var_dump($p->s); });
    row("bool = $k", function () use ($v) { $p = new P; $p->b = $v; var_dump($p->b); });
    row("static int = $k", function () use ($v) { P::$st = $v; var_dump(P::$st); });
    row("trait int = $k", function () use ($v) { $p = new P; $p->t = $v; var_dump($p->t); });
}

row('initializer float = 1', function () { $p = new P; var_dump($p->f); });
row('initializer ?int = null', function () { $p = new P; var_dump($p->n); });
row('int .= "2"', function () { $p = new P; $p->i = 3; $p->i .= "2"; var_dump($p->i); });
row('int .= "x"', function () { $p = new P; $p->i = 3; $p->i .= "x"; var_dump($p->i); });
row('string .= 2', function () { $p = new P; $p->s = "a"; $p->s .= 2; var_dump($p->s); });
row('int += 1.5', function () { $p = new P; $p->i = 3; $p->i += 1.5; var_dump($p->i); });
row('int /= 2', function () { $p = new P; $p->i = 3; $p->i /= 2; var_dump($p->i); });
row('float += 1', function () { $p = new P; $p->f += 1; var_dump($p->f); });
row('static int .= "2"', function () { P::$st = 3; P::$st .= "2"; var_dump(P::$st); });
row('static int .= "x"', function () { P::$st = 3; P::$st .= "x"; var_dump(P::$st); });
row('int++', function () { $p = new P; $p->i = 3; $p->i++; var_dump($p->i); });
row('--int', function () { $p = new P; $p->i = 3; --$p->i; var_dump($p->i); });
row('?int null ++', function () { $p = new P; $p->n++; var_dump($p->n); });
row('static int++', function () { P::$st = 3; P::$st++; var_dump(P::$st); });
row('list() int, ?int = "8", "9"', function () { $p = new P; [$p->i, $p->n] = ["8", "9"]; var_dump($p->i, $p->n); });
row('list() int = "x"', function () { $p = new P; [$p->i] = ["x"]; var_dump($p->i); });
row('list() static int = "7"', function () { [P::$st] = ["7"]; var_dump(P::$st); });
