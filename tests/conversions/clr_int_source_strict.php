<?php
declare(strict_types=1);
namespace conversions\clr_int_source_strict;

// A CLR int (a library's return value, strlen) passed to typed parameters, returned from typed functions and stored to typed properties from a strict file: a PHP int
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

function p_string(string $x) { var_dump($x); }
function p_nstring(?string $x) { var_dump($x); }
function p_float(float $x) { var_dump($x); }
function p_bool(bool $x) { var_dump($x); }
function p_int(int $x) { var_dump($x); }
function r_string($a): string { return strlen($a); }
function r_nstring($a): ?string { return strlen($a); }
function r_float($a): float { return strlen($a); }
function r_bool($a): bool { return strlen($a); }
function r_int($a): int { return strlen($a); }
class P { public string $s = ""; public ?string $n = null; public float $d = 0.0; public bool $b = false; public int $i = 0; }
function store(P $p, string $name, $a) {
    switch ($name) {
        case 's': $p->s = strlen($a); var_dump($p->s); break;
        case 'n': $p->n = strlen($a); var_dump($p->n); break;
        case 'd': $p->d = strlen($a); var_dump($p->d); break;
        case 'b': $p->b = strlen($a); var_dump($p->b); break;
        case 'i': $p->i = strlen($a); var_dump($p->i); break;
    }
}

$a = "ab";
row("string param <- strlen", function () use ($a) { p_string(strlen($a)); });
row("?string param <- strlen", function () use ($a) { p_nstring(strlen($a)); });
row("float param <- strlen", function () use ($a) { p_float(strlen($a)); });
row("bool param <- strlen", function () use ($a) { p_bool(strlen($a)); });
row("int param <- strlen", function () use ($a) { p_int(strlen($a)); });
row("string return <- strlen", function () use ($a) { var_dump(r_string($a)); });
row("?string return <- strlen", function () use ($a) { var_dump(r_nstring($a)); });
row("float return <- strlen", function () use ($a) { var_dump(r_float($a)); });
row("bool return <- strlen", function () use ($a) { var_dump(r_bool($a)); });
row("int return <- strlen", function () use ($a) { var_dump(r_int($a)); });
foreach (['s' => 'string', 'n' => '?string', 'd' => 'float', 'b' => 'bool', 'i' => 'int'] as $name => $type) {
    row("$type property <- strlen", function () use ($a, $name) { store(new P, $name, $a); });
}
