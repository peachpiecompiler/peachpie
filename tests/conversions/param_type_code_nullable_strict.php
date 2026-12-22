<?php
declare(strict_types=1);
// #1218: nullable declared types (?T, T $x = null), strict file.
// A value that already has one of the declared types passes unchanged (a type code test); others convert as before.
// E_DEPRECATED is not reported: PeachPie does not raise the PHP 8.1+ deprecations yet (#1214, #1215).
error_reporting(E_ALL & ~E_DEPRECATED);

$messages = 0;
set_error_handler(function ($no, $str) use (&$messages) { $messages++; echo "  [message] ", $str, "\n"; return true; }, E_ALL & ~E_DEPRECATED);

// which value made it throw; PHP 7.4 says "bool given" where PHP 8 says "true given" or "false given" (7.x wording: #1230), so both are read as "bool"
function given($e) { return get_class($e) . (preg_match('/, (\S+) given/', $e->getMessage(), $m) ? " (" . strtr($m[1], ["false" => "bool", "true" => "bool"]) . ")" : ""); }

function t($label, callable $c) {
    global $messages;
    $messages = 0;
    echo $label, ": ";
    try {
        $r = $c();
        echo gettype($r), " ", var_export($r, true), "\n"; // not var_dump: PeachPie prints float as "double(...)" (#1225)
    } catch (\TypeError $e) {
        echo given($e), "\n";
    }
    if ($messages) echo "  messages: ", $messages, "\n";
}

function ns(?string $x) { return $x; }
function ns_append(?string $x) { $x .= "!"; return $x; }
function na(?array $x) { return $x; }
function na_set(?array $x) { $x[] = 9; return count($x); }
function nf(?float $x) { return $x; }
function ni(?int $x) { return $x; }
function id(int $x = null) { return $x; }

echo "== a mutable string\n";
$m = "a"; $m .= "b";
t('ns(mutable)', function () use ($m) { return ns($m); });
t('ns_append(mutable)', function () use (&$m) { return ns_append($m); });
echo "  caller: ", $m, "\n";
t('call_user_func ns(mutable)', function () use ($m) { return call_user_func('ns', $m); });
t('ns(5)', function () { return ns(5); });

echo "== arrays\n";
$arr = [1, 2];
t('na([1, 2])', function () use ($arr) { return na($arr); });
t('na_set([1, 2])', function () use ($arr) { return na_set($arr); });
echo "  caller: ", count($arr), "\n";
t('na(null)', function () { return na(null); });
t('na("a")', function () { return na("a"); });

echo "== float\n";
t('nf(5)', function () { return nf(5); });
t('nf(5.5)', function () { return nf(5.5); });
t('nf("5")', function () { return nf("5"); });
t('call_user_func nf(5)', function () { return call_user_func('nf', 5); });

echo "== references\n";
$x = 5; $rx = &$x;
t('ni($x) referenced', function () use (&$x) { return ni($x); });
$a = [5]; $ra = &$a[0];
t('ni($a[0]) referenced element', function () use ($a) { return ni($a[0]); });
t('call_user_func_array ni(referenced element)', function () use ($a) { return call_user_func_array('ni', $a); });
$s = "5"; $rs = &$s;
t('ni($s) referenced "5"', function () use (&$s) { return ni($s); });
$n = null; $rn = &$n;
t('ni($n) referenced null', function () use (&$n) { return ni($n); });
$an = [null]; $ran = &$an[0];
t('ni($an[0]) referenced null element', function () use ($an) { return ni($an[0]); });
t('call_user_func_array ni(referenced null element)', function () use ($an) { return call_user_func_array('ni', $an); });
t('call_user_func_array nf(referenced int element)', function () use ($a) { return call_user_func_array('nf', $a); });

echo "== null\n";
t('ni(null)', function () { return ni(null); });
t('id(null)', function () { return id(null); });
t('id()', function () { return id(); });
t('id(5)', function () { return id(5); });
t('id(false)', function () { return id(false); });
t('call_user_func id(null)', function () { return call_user_func('id', null); });
