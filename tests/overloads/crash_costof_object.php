<?php
namespace overloads\crash_costof_object;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// A direct call with an object to abs/max/min/range/substr_replace throws NotImplementedException from the runtime binder ("costof(stdClass -> ...)").
error_reporting(0);

try { var_dump(\max(new \stdClass, 3)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
