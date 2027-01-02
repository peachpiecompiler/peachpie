<?php
declare(strict_types=1);
namespace conversions\clr_dynamic_store_strict;

// Stores to fields and properties of a .NET class through the runtime binder, strict file: #1239
// .NET interop: real PHP cannot run this script. The expected files are real PHP's output (8.4.23, 7.4.33) of this script with the `use` lines replaced by
// `class ZStream { public int $total_in = 0; public int $avail_in = 0; } class StringBuilder { public int $Capacity = 16; }`:
// a CLR long or int field, and the setter of a CLR int property, take a store as a PHP int property does.
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

use ComponentAce\Compression\Libs\zlib\ZStream;
use System\Text\StringBuilder;

function store_field($o, $v) { $o->total_in = $v; }   // untyped receiver
function store_property($o, $v) { $o->Capacity = $v; }

// public long total_in; public int avail_in; public int Capacity { get; set; }: through the runtime binder, converted to the CLR type in the file's mode
foreach (['"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true] as $k => $v) {
    row("untyped receiver long field = $k", function () use ($v) { $z = new ZStream; store_field($z, $v); var_dump($z->total_in); });
    row("\$z->\$name int field = $k", function () use ($v) { $z = new ZStream; $n = 'avail_in'; $z->$n = $v; var_dump($z->avail_in); });
    row("untyped receiver int property = $k", function () use ($v) { $sb = new StringBuilder; store_property($sb, $v); var_dump($sb->Capacity); });
    row("\$sb->\$name int property = $k", function () use ($v) { $sb = new StringBuilder; $n = 'Capacity'; $sb->$n = $v; var_dump($sb->Capacity); });
}
row('($z->$name = "5")', function () { $z = new ZStream; $n = 'total_in'; var_dump($z->$n = "5"); });
row('$z->$name .= "2"', function () { $z = new ZStream; $n = 'total_in'; $z->total_in = 3; $z->$n .= "2"; var_dump($z->total_in); });
row('$sb->$name++', function () { $sb = new StringBuilder; $n = 'Capacity'; $sb->Capacity = 30; $sb->$n++; var_dump($sb->Capacity); });
