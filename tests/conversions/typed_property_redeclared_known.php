<?php
namespace conversions\typed_property_redeclared_known;

// A typed property redeclared with wider visibility: #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class A {
    protected int $i = 0;
}

class B extends A {
    public int $i = 0; // redeclared public: stored through a synthesized property
}

foreach (['"5"' => "5", '"abc"' => "abc"] as $k => $v) {
    row("redeclared int = $k", function () use ($v) { $b = new B; $b->i = $v; var_dump($b->i); });
}
