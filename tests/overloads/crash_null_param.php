<?php
namespace overloads\crash_null_param;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// null passed to mb_str_split(), substr_replace(), new CachingIterator() or max()/min() through $f() throws NullReferenceException.
error_reporting(0);

try { var_dump(\mb_str_split(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
