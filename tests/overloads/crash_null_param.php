<?php
namespace overloads\crash_null_param;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: null passed to mb_str_split(), substr_replace(), new CachingIterator() or max()/min() through $f() throws NullReferenceException.
error_reporting(0);

try { var_dump(\mb_str_split(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
