<?php
namespace conversions\typed_property_eval_pe_known;

// A store from eval() code with strict_types=1 to a typed property of a class of the main script: #1360
// The eval() code is compiled against the main script's assembly: the field of LooseP comes from metadata, whose [PhpDeclaredType] the compiler does not read,
// so the store is not converted (an untyped receiver goes through the runtime binder, which converts: typed_property_eval).
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class LooseP {
    public int $i = 0;
}

eval('declare(strict_types=1); namespace conversions\\typed_property_eval_pe_known; function strict_store(LooseP $o, $v) { $o->i = $v; }');

foreach (['"5"' => "5", '"abc"' => "abc"] as $k => $v) {
    row("loose class, strict store = $k", function () use ($v) { $o = new LooseP; strict_store($o, $v); var_dump($o->i); });
}
