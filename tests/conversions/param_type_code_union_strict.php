<?php
declare(strict_types=1);
// #1218: union declared types (PHP 8), strict file.
// A value that already has one of the declared types passes unchanged (a type code test); others convert as before.
// E_DEPRECATED is not reported: PeachPie does not raise the PHP 8.1+ deprecations yet (#1214, #1215).
error_reporting(E_ALL & ~E_DEPRECATED);

$messages = 0;
set_error_handler(function ($no, $str) use (&$messages) { $messages++; echo "  [message] ", $str, "\n"; return true; }, E_ALL & ~E_DEPRECATED);

// which value made it throw; the message wording is #1213 (PHP 8 says "false given" or "true given" where PeachPie says "bool given")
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

function s_or_i(string|int $x) { return $x; }
function s_or_i_append(string|int $x) { $x .= "!"; return $x; }
function i_or_f(int|float $x) { return $x; }
function i_or_b(int|bool $x) { return $x; }
function i_or_false(int|false $x) { return $x; }
function i_s_n(int|string|null $x) { return $x; }

echo "== unions: a mutable string\n";
$m = "a"; $m .= "b";
t('s_or_i(mutable)', function () use ($m) { return s_or_i($m); });
t('s_or_i_append(mutable)', function () use (&$m) { return s_or_i_append($m); });
echo "  caller: ", $m, "\n";
t('call_user_func s_or_i(mutable)', function () use ($m) { return call_user_func('s_or_i', $m); });
t('s_or_i("5")', function () { return s_or_i("5"); });
t('s_or_i(5.5)', function () { return s_or_i(5.5); });

echo "== unions: int and float\n";
t('i_or_f(5)', function () { return i_or_f(5); });
t('i_or_f(5.5)', function () { return i_or_f(5.5); });
t('i_or_f("5")', function () { return i_or_f("5"); });
t('i_or_f("5.5")', function () { return i_or_f("5.5"); });
t('call_user_func i_or_f(5)', function () { return call_user_func('i_or_f', 5); });

echo "== unions: bool and false\n";
t('i_or_b(true)', function () { return i_or_b(true); });
t('i_or_b(5)', function () { return i_or_b(5); });
t('i_or_b("5")', function () { return i_or_b("5"); });
t('i_or_false(false)', function () { return i_or_false(false); });
t('i_or_false(5)', function () { return i_or_false(5); });
t('call_user_func i_or_false(false)', function () { return call_user_func('i_or_false', false); });

echo "== unions: null and references\n";
t('i_s_n(null)', function () { return i_s_n(null); });
$x = 5; $rx = &$x;
t('i_s_n($x) referenced', function () use (&$x) { return i_s_n($x); });
$a = ["5"]; $ra = &$a[0];
t('call_user_func_array i_s_n(referenced element)', function () use ($a) { return call_user_func_array('i_s_n', $a); });
$an = [null]; $ran = &$an[0];
t('call_user_func_array i_s_n(referenced null element)', function () use ($an) { return call_user_func_array('i_s_n', $an); });
