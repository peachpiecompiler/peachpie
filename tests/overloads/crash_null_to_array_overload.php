<?php
namespace overloads\crash_null_to_array_overload;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// implode(null), join(null) and strtr("abc", null) throw ArgumentException ("Value does not fall within the expected range").
error_reporting(0);

try { var_dump(\implode(null)); } catch (\Throwable $e) { echo get_class($e), "\n"; }
