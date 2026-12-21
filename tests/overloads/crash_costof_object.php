<?php
namespace overloads\crash_costof_object;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: A direct call with an object to abs/max/min/range/substr_replace throws NotImplementedException from the runtime binder ("costof(stdClass -> ...)").
error_reporting(0);

try { var_dump(\max(new \stdClass, 3)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
