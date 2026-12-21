<?php
namespace overloads\crash_costof_null;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: A direct call with a literal null to abs/max/min/range/substr_replace throws NotImplementedException from the runtime binder ("costof(System.Object -> ...)").
error_reporting(0);

try { var_dump(\abs(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
