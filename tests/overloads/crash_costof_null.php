<?php
namespace overloads\crash_costof_null;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// A direct call with a literal null to abs/max/min/range/substr_replace throws NotImplementedException from the runtime binder ("costof(System.Object -> ...)").
error_reporting(0);

try { var_dump(\abs(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
