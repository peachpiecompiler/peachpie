<?php
namespace conversions\typed_property_dyn_union;

// Stores to union and nullable typed properties through the runtime binder and reflection (PHP 8): #1239
$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) { $GLOBALS['__w'][] = $no == E_DEPRECATED ? 'D' : ($no == E_WARNING ? 'W' : ($no == E_NOTICE ? 'N' : 'E' . $no)); return true; });
function row(string $name, callable $fn) {
    $GLOBALS['__w'] = [];
    try { ob_start(); $fn(); $s = trim(ob_get_clean()); } catch (\Throwable $e) { ob_end_clean(); $s = '!' . get_class($e); }
    echo "$name => ", str_replace("\n", " ", $s), $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
}

class P {
    public int|string $u = 0;
    public ?float $nf = null;
    public static int|bool $su = 0;
}

foreach (['5' => 5, '"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true, '[]' => []] as $k => $v) {
    row("\$p->\$name int|string = $k", function () use ($v) { $p = new P; $n = 'u'; $p->$n = $v; var_dump($p->u); });
    row("\$p->\$name ?float = $k", function () use ($v) { $p = new P; $n = 'nf'; $p->$n = $v; var_dump($p->nf); });
    row("P::\$\$name int|bool = $k", function () use ($v) { $n = 'su'; P::$$n = $v; var_dump(P::$su); });
    row("ReflectionProperty::setValue int|string = $k", function () use ($v) { $p = new P; (new \ReflectionProperty(P::class, 'u'))->setValue($p, $v); var_dump($p->u); });
}
row('($p->$name = 1.5) int|string', function () { $p = new P; $n = 'u'; var_dump($p->$n = 1.5); });
