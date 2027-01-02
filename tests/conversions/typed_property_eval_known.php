<?php
namespace conversions\typed_property_eval_known;

// The strict_types of the file of the assignment decides: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

// classes and functions declared in eval() code that declares strict_types=1; PHP: the file of the assignment decides
eval('declare(strict_types=1); namespace conversions\typed_property_eval_known; class StrictP { public int $i = 0; function set($v) { $this->i = $v; } } function strict_store(LooseP $o, $v) { $o->i = $v; }');

class LooseP {
    public int $i = 0;
    function set($v) { $this->i = $v; }
}

function loose_store(StrictP $o, $v) { $o->i = $v; }

foreach (['"5"' => "5", '"abc"' => "abc"] as $k => $v) {
    row("strict class, loose store = $k", function () use ($v) { $o = new StrictP; loose_store($o, $v); var_dump($o->i); });
    row("strict class, own method = $k", function () use ($v) { $o = new StrictP; $o->set($v); var_dump($o->i); });
    row("loose class, strict store = $k", function () use ($v) { $o = new LooseP; strict_store($o, $v); var_dump($o->i); });
    row("loose class, own method = $k", function () use ($v) { $o = new LooseP; $o->set($v); var_dump($o->i); });
}
