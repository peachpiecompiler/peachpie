<?php
declare(strict_types=1);
namespace conversions\clr_field_store_strict;

// Stores to fields of a .NET class from a strict file: #1239
// .NET interop: real PHP cannot run this script. The expected files are real PHP's output (8.4.23, 7.4.33) of this script with the `use` line
// replaced by `class ZStream { public int $total_in = 0; public int $avail_in = 0; }`: a CLR long or int field takes a store as a PHP int property does.
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

use ComponentAce\Compression\Libs\zlib\ZStream;

// public long total_in; public int avail_in: fields of a .NET class, converted to their CLR type in the file's mode
foreach (['"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true] as $k => $v) {
    row("long field = $k", function () use ($v) { $z = new ZStream; $z->total_in = $v; var_dump($z->total_in); });
    row("int field = $k", function () use ($v) { $z = new ZStream; $z->avail_in = $v; var_dump($z->avail_in); });
}
row('long field .= "2"', function () { $z = new ZStream; $z->total_in = 3; $z->total_in .= "2"; var_dump($z->total_in); });
row('long field++', function () { $z = new ZStream; $z->total_in = 3; $z->total_in++; var_dump($z->total_in); });
