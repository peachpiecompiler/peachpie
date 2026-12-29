<?php declare(strict_types=1);
// TypeError of a declared type when the caller has strict_types, worded by the runtime from the routine's metadata; direct and dynamic calls.
// An omitted default whose value is known only at run time is converted at the call site, so it is checked as an argument.
// PHP adds ", called in FILE on line N" when user code calls the routine; PeachPie does not (the callee does not know its caller), so it is cut off here.
define('D', 1.5);
function f(int $x) { return $x; }
function u(int|string $x = D) { return $x; }

function t($label, $fn) {
    try { $fn(); echo "$label: no error\n"; }
    catch (\TypeError $e) { echo "$label: ", explode(', called in ', $e->getMessage())[0], "\n"; }
}

t("int", function () { f("5"); });
t("int dynamic", function () { $n = 'f'; $n("5"); });
t("omitted union default", function () { u(); });
t("omitted union default dynamic", function () { $n = 'u'; $n(); });
