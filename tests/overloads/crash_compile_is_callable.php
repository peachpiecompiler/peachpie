<?php
namespace overloads\crash_compile_is_callable;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// A direct is_callable() call with a literal bool or float does not compile ("Boolean cannot be converted to a class of type IPhpCallable").
error_reporting(0);

var_dump(\is_callable(true));
var_dump(\is_callable(5.5));
