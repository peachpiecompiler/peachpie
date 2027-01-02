<?php
namespace conversions\typed_property_dynamic_known;

// Stores to typed properties through the runtime binder, loose file: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

trait T {
    public int $ti = 0;
    function setTi($v) { $this->ti = $v; return $this->ti; } // $this of a trait: the runtime binder stores
}

class P {
    use T;
    public int $i = 0;
    public static int $st = 0;
}

function untyped($p, $v) { $p->i = $v; var_dump($p->i); }

// the receiver's class is not known at compile time, or the name is dynamic: the runtime binder stores (PR 2 of #1239)
foreach (['"5"' => "5", '"abc"' => "abc", 'null' => null] as $k => $v) {
    row("untyped receiver int = $k", function () use ($v) { untyped(new P, $v); });
    row("\$p->\$name int = $k", function () use ($v) { $p = new P; $n = 'i'; $p->$n = $v; var_dump($p->i); });
    row("P::\$\$name int = $k", function () use ($v) { $n = 'st'; P::$$n = $v; var_dump(P::$st); });
    row("trait method int = $k", function () use ($v) { $p = new P; var_dump($p->setTi($v)); });
}
