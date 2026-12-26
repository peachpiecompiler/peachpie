<?php
// .NET interop, not PHP behaviour: params arrays of .NET methods (params string[] of System\IO\Path::Combine, params object[] of System\String::Concat)
// keep their conversion; only the params arrays of library routines (array_merge, ...) convert their elements as arguments (#1238 (a1)).
// Real PHP cannot run this script: clr_params_arrays.expect is written by hand from PeachPie's output at 5bdc1237c (the commit before #1238 (a1)),
// the same at the PHP 8.4 and 7.4 levels.

function t($label, $f) {
  echo $label, ": ";
  try { var_dump($f()); } catch (\Throwable $e) { echo get_class($e), ": ", $e->getMessage(), "\n"; }
}

function slashes($path) { return str_replace(DIRECTORY_SEPARATOR, '/', $path); }

function combine5($v) { return slashes(\System\IO\Path::Combine("a", "b", "c", "d", $v)); }
function concat5($v) { return \System\String::Concat("a", $v, "c", "d", "e"); }

$null = null;

// params string[]: a null element is skipped by Path.Combine (it is not converted to "")
t("Combine5 string", function () { return combine5("x"); });
t("Combine5 int", function () { return combine5(5); });
t("Combine5 null", function () { return combine5(null); });
t("Combine5 null variable", function () use ($null) { return slashes(\System\IO\Path::Combine("a", "b", "c", "d", $null)); });
t("Combine5 array", function () { return combine5([1]); });

// params object[]: null stays null
t("Concat5 int", function () { return concat5(1); });
t("Concat5 null", function () { return concat5(null); });
t("Concat5 null variable", function () use ($null) { return \System\String::Concat("a", $null, "c", "d", "e"); });
