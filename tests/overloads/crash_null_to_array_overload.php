<?php
namespace overloads\crash_null_to_array_overload;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: implode(null), join(null) and strtr("abc", null) throw ArgumentException ("Value does not fall within the expected range").
error_reporting(0);

try { var_dump(\implode(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
