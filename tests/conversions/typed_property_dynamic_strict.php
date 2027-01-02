<?php
declare(strict_types=1);
namespace conversions\typed_property_dynamic_strict;

// Stores to typed properties through the runtime binder and reflection, strict file (reflection converts coercively): #1239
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

class A {
    protected int $r = 0;
}

class P extends A {
    use T;
    public int $i = 0;
    public ?int $n = null;
    public float $f = 1;
    public string $s = "";
    public bool $b = false;
    public static int $st = 0;
    public int $r = 0; // redeclared public: the property accessing A's field
}

function store($o, $v) { $o->i = $v; }            // untyped receiver
function store_value($o, $v) { return $o->i = $v; } // the value of the assignment

// the receiver's class is not known at compile time, or the name is dynamic: the runtime binder stores
foreach (['"5"' => "5", '"abc"' => "abc", '1.5' => 1.5, 'null' => null, 'true' => true, '[]' => []] as $k => $v) {
    row("untyped receiver int = $k", function () use ($v) { $p = new P; store($p, $v); var_dump($p->i); });
    foreach (['i' => 'int', 'n' => '?int', 'f' => 'float', 's' => 'string', 'b' => 'bool', 'r' => 'redeclared int'] as $name => $type) {
        row("\$p->\$name $type = $k", function () use ($v, $name) { $p = new P; $p->$name = $v; var_dump($p->$name); });
    }
    row("P::\$\$name int = $k", function () use ($v) { $n = 'st'; P::$$n = $v; var_dump(P::$st); });
    row("trait method int = $k", function () use ($v) { $p = new P; var_dump($p->setTi($v)); });
    row("ReflectionProperty::setValue int = $k", function () use ($v) { $p = new P; (new \ReflectionProperty(P::class, 'i'))->setValue($p, $v); var_dump($p->i); });
    row("ReflectionClass::setStaticPropertyValue int = $k", function () use ($v) { (new \ReflectionClass(P::class))->setStaticPropertyValue('st', $v); var_dump(P::$st); });
}

// the value of the assignment is the value stored
row('untyped receiver (= "5")', function () { var_dump(store_value(new P, "5")); });
row('($p->$name = "5")', function () { $p = new P; $n = 'i'; var_dump($p->$n = "5"); });
row('($p->$name = 5) string', function () { $p = new P; $n = 's'; var_dump($p->$n = 5); });
row('(P::$$name = "7")', function () { $n = 'st'; var_dump(P::$$n = "7"); });
row('$a = $b = $p->$name = "9"', function () { $p = new P; $n = 'i'; $a = $b = $p->$n = "9"; var_dump($a, $b); });

// compound assignments and ++/-- read through the binder, compute in compiled code, store through the binder
row('$p->$name .= "2"', function () { $p = new P; $n = 'i'; $p->$n = 3; $p->$n .= "2"; var_dump($p->i); });
row('($p->$name .= "2")', function () { $p = new P; $n = 'i'; $p->$n = 3; var_dump($p->$n .= "2"); });
row('$p->$name .= "x"', function () { $p = new P; $n = 'i'; $p->$n = 3; $p->$n .= "x"; var_dump($p->i); });
row('$p->$name += 1.5', function () { $p = new P; $n = 'i'; $p->$n = 3; $p->$n += 1.5; var_dump($p->i); });
row('($p->$name += "2")', function () { $p = new P; $n = 'i'; $p->$n = 3; var_dump($p->$n += "2"); });
row('$p->$name string .= 2', function () { $p = new P; $n = 's'; $p->$n = "a"; $p->$n .= 2; var_dump($p->s); });
row('$p->$name++', function () { $p = new P; $n = 'i'; $p->$n = 3; $p->$n++; var_dump($p->i); });
row('(--$p->$name)', function () { $p = new P; $n = 'i'; $p->$n = 3; var_dump(--$p->$n); });
row('?int $p->$name null ++', function () { $p = new P; $n = 'n'; $p->$n++; var_dump($p->n); });
row('P::$$name .= "2"', function () { $n = 'st'; P::$st = 3; P::$$n .= "2"; var_dump(P::$st); });
row('P::$$name++', function () { $n = 'st'; P::$st = 3; P::$$n++; var_dump(P::$st); });
row('untyped receiver .= "2"', function () { $p = new P; $p->i = 3; $o = $p; (function ($o) { $o->i .= "2"; })($o); var_dump($p->i); });
row('list() $p->$name = "8"', function () { $p = new P; $n = 'i'; [$p->$n] = ["8"]; var_dump($p->i); });
row('list() $p->$name = "x"', function () { $p = new P; $n = 'i'; [$p->$n] = ["x"]; var_dump($p->i); });
