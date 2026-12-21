<?php
namespace overloads\crash_dateperiod_null;

// Stage 4b characterization: PeachPie crashed here with a .NET exception PHP code cannot catch (fixed in stage 4b step 1)
// (lib_overloads.php now runs these calls too).
// Before step 1: new DatePeriod($start, $interval, null) picks the DateTimeInterface $end overload and throws ArgumentNullException.
error_reporting(0);

try { $p = new \DatePeriod(new \DateTime("2020-01-01"), new \DateInterval("P1D"), null); echo count(\iterator_to_array($p)), "\n"; } catch (\Throwable $e) { echo get_class($e), "\n"; }
