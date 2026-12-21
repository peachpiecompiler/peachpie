<?php
namespace overloads\crash_is_callable_dynamic;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// is_callable called through $f() or call_user_func throws ArgumentException ("Argument must be array").
error_reporting(0);

$f = "is_callable";
try { var_dump($f("strlen")); } catch (\Throwable $e) { echo get_class($e), "\n"; }
try { var_dump(\call_user_func("is_callable", "strlen")); } catch (\Throwable $e) { echo get_class($e), "\n"; }
