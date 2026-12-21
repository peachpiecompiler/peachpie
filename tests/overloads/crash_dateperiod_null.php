<?php
namespace overloads\crash_dateperiod_null;

// Stage 4b characterization: PeachPie crashes here today with a .NET exception PHP code cannot catch
// (left out of lib_overloads.php so the rest of it runs).
// new DatePeriod($start, $interval, null) picks the DateTimeInterface $end overload and throws ArgumentNullException.
error_reporting(0);

try { $p = new \DatePeriod(new \DateTime("2020-01-01"), new \DateInterval("P1D"), null); echo count(\iterator_to_array($p)), "\n"; } catch (\Throwable $e) { echo get_class($e), "\n"; }
