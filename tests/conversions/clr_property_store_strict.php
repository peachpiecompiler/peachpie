<?php
declare(strict_types=1);
namespace conversions\clr_property_store_strict;

// Stores to a property of a .NET class from a strict file: #1239
// .NET interop: real PHP cannot run this script. The expected files are real PHP's output (8.4.23, 7.4.33) of this script with the `use` line
// replaced by `class StringBuilder { public int $Capacity = 16; }`: the setter of a CLR int property takes a store as a PHP int property does.
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

use System\Text\StringBuilder;

// public int Capacity { get; set; }: converted to the CLR type of the setter's value in the file's mode
foreach (['5' => 5, '"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true] as $k => $v) {
    row("int property = $k", function () use ($v) { $sb = new StringBuilder; $sb->Capacity = $v; var_dump($sb->Capacity); });
}
row('($sb->Capacity = 40)', function () { $sb = new StringBuilder; var_dump($sb->Capacity = 40); });
row('int property += 2', function () { $sb = new StringBuilder; $sb->Capacity = 30; $sb->Capacity += 2; var_dump($sb->Capacity); });
