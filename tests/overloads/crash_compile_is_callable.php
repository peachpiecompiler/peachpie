<?php
namespace overloads\crash_compile_is_callable;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: A direct is_callable() call with a literal bool or float does not compile ("Boolean cannot be converted to a class of type IPhpCallable").
error_reporting(0);

var_dump(\is_callable(true));
var_dump(\is_callable(5.5));
