<?php
// Characterization of the overload the compiler picks today for library functions with CLR overloads (stage 4b report).
// "runtime" means the choice is left to the runtime binder (call site).

function overloads($v) {
  $m = "a"; $m .= "bc";
  $o = new stdClass;
  $x = 5; $r = &$x;

  abs(null)/*{overload:runtime}*/; // null
  abs(true)/*{overload:runtime}*/; // bool
  abs(5)/*{overload:abs(long)}*/; // int
  abs(5.5)/*{overload:abs(double)}*/; // float
  abs("5")/*{overload:runtime}*/; // numeric-string
  abs("abc")/*{overload:runtime}*/; // string
  abs($m)/*{overload:runtime}*/; // mutable-string
  abs([1, 2])/*{overload:runtime}*/; // array
  abs($o)/*{overload:runtime}*/; // object
  abs($r)/*{overload:runtime}*/; // reference
  abs($v)/*{overload:runtime}*/; // mixed

  count_chars(null)/*{overload:count_chars(PhpString)}*/; // null
  count_chars(true)/*{overload:count_chars(PhpString)}*/; // bool
  count_chars(5)/*{overload:count_chars(PhpString)}*/; // int
  count_chars(5.5)/*{overload:count_chars(PhpString)}*/; // float
  count_chars("5")/*{overload:count_chars(PhpString)}*/; // numeric-string
  count_chars("abc")/*{overload:count_chars(PhpString)}*/; // string
  count_chars($m)/*{overload:count_chars(PhpString)}*/; // mutable-string
  count_chars([1, 2])/*{overload:count_chars(PhpString)}*/; // array
  count_chars($o)/*{overload:count_chars(PhpString)}*/; // object
  count_chars($r)/*{overload:count_chars(PhpString)}*/; // reference
  count_chars($v)/*{overload:count_chars(PhpString)}*/; // mixed
  count_chars(null, 1)/*{overload:count_chars(Byte[], int)}*/; // null
  count_chars(true, 1)/*{overload:count_chars(Byte[], int)}*/; // bool
  count_chars(5, 1)/*{overload:count_chars(Byte[], int)}*/; // int
  count_chars(5.5, 1)/*{overload:count_chars(Byte[], int)}*/; // float
  count_chars("5", 1)/*{overload:count_chars(Byte[], int)}*/; // numeric-string
  count_chars("abc", 1)/*{overload:count_chars(Byte[], int)}*/; // string
  count_chars($m, 1)/*{overload:count_chars(Byte[], int)}*/; // mutable-string
  count_chars([1, 2], 1)/*{overload:count_chars(Byte[], int)}*/; // array
  count_chars($o, 1)/*{overload:count_chars(Byte[], int)}*/; // object
  count_chars($r, 1)/*{overload:count_chars(Byte[], int)}*/; // reference
  count_chars($v, 1)/*{overload:count_chars(Byte[], int)}*/; // mixed

  implode(null)/*{overload:implode(PhpArray)}*/; // null
  implode(true)/*{overload:implode(PhpArray)}*/; // bool
  implode(5)/*{overload:implode(PhpArray)}*/; // int
  implode(5.5)/*{overload:implode(PhpArray)}*/; // float
  implode("5")/*{overload:implode(PhpArray)}*/; // numeric-string
  implode("abc")/*{overload:implode(PhpArray)}*/; // string
  implode($m)/*{overload:implode(PhpArray)}*/; // mutable-string
  implode([1, 2])/*{overload:implode(PhpArray)}*/; // array
  implode($o)/*{overload:implode(PhpArray)}*/; // object
  implode($r)/*{overload:implode(PhpArray)}*/; // reference
  implode($v)/*{overload:implode(PhpArray)}*/; // mixed
  implode(null, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // null
  implode(true, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // bool
  implode(5, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // int
  implode(5.5, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // float
  implode("5", ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // numeric-string
  implode("abc", ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // string
  implode($m, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // mutable-string
  implode([1, 2], ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // array
  implode($o, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // object
  implode($r, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // reference
  implode($v, ["a"])/*{overload:implode(PhpValue, PhpValue)}*/; // mixed

  max(null)/*{overload:runtime}*/; // null
  max(true)/*{overload:runtime}*/; // bool
  max(5)/*{overload:runtime}*/; // int
  max(5.5)/*{overload:runtime}*/; // float
  max("5")/*{overload:runtime}*/; // numeric-string
  max("abc")/*{overload:runtime}*/; // string
  max($m)/*{overload:runtime}*/; // mutable-string
  max([1, 2])/*{overload:runtime}*/; // array
  max($o)/*{overload:runtime}*/; // object
  max($r)/*{overload:runtime}*/; // reference
  max($v)/*{overload:runtime}*/; // mixed
  max(null, 1)/*{overload:runtime}*/; // null
  max(true, 1)/*{overload:runtime}*/; // bool
  max(5, 1)/*{overload:max(long, long)}*/; // int
  max(5.5, 1)/*{overload:runtime}*/; // float
  max("5", 1)/*{overload:runtime}*/; // numeric-string
  max("abc", 1)/*{overload:runtime}*/; // string
  max($m, 1)/*{overload:runtime}*/; // mutable-string
  max([1, 2], 1)/*{overload:runtime}*/; // array
  max($o, 1)/*{overload:runtime}*/; // object
  max($r, 1)/*{overload:runtime}*/; // reference
  max($v, 1)/*{overload:runtime}*/; // mixed

  min(null)/*{overload:runtime}*/; // null
  min(true)/*{overload:runtime}*/; // bool
  min(5)/*{overload:runtime}*/; // int
  min(5.5)/*{overload:runtime}*/; // float
  min("5")/*{overload:runtime}*/; // numeric-string
  min("abc")/*{overload:runtime}*/; // string
  min($m)/*{overload:runtime}*/; // mutable-string
  min([1, 2])/*{overload:runtime}*/; // array
  min($o)/*{overload:runtime}*/; // object
  min($r)/*{overload:runtime}*/; // reference
  min($v)/*{overload:runtime}*/; // mixed
  min(null, 1)/*{overload:runtime}*/; // null
  min(true, 1)/*{overload:runtime}*/; // bool
  min(5, 1)/*{overload:min(long, long)}*/; // int
  min(5.5, 1)/*{overload:runtime}*/; // float
  min("5", 1)/*{overload:runtime}*/; // numeric-string
  min("abc", 1)/*{overload:runtime}*/; // string
  min($m, 1)/*{overload:runtime}*/; // mutable-string
  min([1, 2], 1)/*{overload:runtime}*/; // array
  min($o, 1)/*{overload:runtime}*/; // object
  min($r, 1)/*{overload:runtime}*/; // reference
  min($v, 1)/*{overload:runtime}*/; // mixed

  range(null, 3)/*{overload:runtime}*/; // null
  range(true, 3)/*{overload:runtime}*/; // bool
  range(5, 3)/*{overload:range(long, long)}*/; // int
  range(5.5, 3)/*{overload:runtime}*/; // float
  range("5", 3)/*{overload:runtime}*/; // numeric-string
  range("abc", 3)/*{overload:runtime}*/; // string
  range($m, 3)/*{overload:runtime}*/; // mutable-string
  range([1, 2], 3)/*{overload:runtime}*/; // array
  range($o, 3)/*{overload:runtime}*/; // object
  range($r, 3)/*{overload:runtime}*/; // reference
  range($v, 3)/*{overload:runtime}*/; // mixed
  range(1, null)/*{overload:runtime}*/; // null
  range(1, true)/*{overload:runtime}*/; // bool
  range(1, 5)/*{overload:range(long, long)}*/; // int
  range(1, 5.5)/*{overload:runtime}*/; // float
  range(1, "5")/*{overload:runtime}*/; // numeric-string
  range(1, "abc")/*{overload:runtime}*/; // string
  range(1, $m)/*{overload:runtime}*/; // mutable-string
  range(1, [1, 2])/*{overload:runtime}*/; // array
  range(1, $o)/*{overload:runtime}*/; // object
  range(1, $r)/*{overload:runtime}*/; // reference
  range(1, $v)/*{overload:runtime}*/; // mixed
  range(null, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // null
  range(true, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // bool
  range(5, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // int
  range(5.5, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // float
  range("5", 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // numeric-string
  range("abc", 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // string
  range($m, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // mutable-string
  range([1, 2], 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // array
  range($o, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // object
  range($r, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // reference
  range($v, 3, 1)/*{overload:range(PhpValue, PhpValue, PhpValue)}*/; // mixed

  strtr("abc", null)/*{overload:strtr(string, PhpArray)}*/; // null
  strtr("abc", true)/*{overload:strtr(string, PhpArray)}*/; // bool
  strtr("abc", 5)/*{overload:strtr(string, PhpArray)}*/; // int
  strtr("abc", 5.5)/*{overload:strtr(string, PhpArray)}*/; // float
  strtr("abc", "5")/*{overload:strtr(string, PhpArray)}*/; // numeric-string
  strtr("abc", "abc")/*{overload:strtr(string, PhpArray)}*/; // string
  strtr("abc", $m)/*{overload:strtr(string, PhpArray)}*/; // mutable-string
  strtr("abc", [1, 2])/*{overload:strtr(string, PhpArray)}*/; // array
  strtr("abc", $o)/*{overload:strtr(string, PhpArray)}*/; // object
  strtr("abc", $r)/*{overload:strtr(string, PhpArray)}*/; // reference
  strtr("abc", $v)/*{overload:strtr(string, PhpArray)}*/; // mixed
  strtr("abc", null, "x")/*{overload:strtr(string, string, string)}*/; // null
  strtr("abc", true, "x")/*{overload:strtr(string, string, string)}*/; // bool
  strtr("abc", 5, "x")/*{overload:strtr(string, string, string)}*/; // int
  strtr("abc", 5.5, "x")/*{overload:strtr(string, string, string)}*/; // float
  strtr("abc", "5", "x")/*{overload:strtr(string, string, string)}*/; // numeric-string
  strtr("abc", "abc", "x")/*{overload:strtr(string, string, string)}*/; // string
  strtr("abc", $m, "x")/*{overload:strtr(string, string, string)}*/; // mutable-string
  strtr("abc", [1, 2], "x")/*{overload:strtr(string, string, string)}*/; // array
  strtr("abc", $o, "x")/*{overload:strtr(string, string, string)}*/; // object
  strtr("abc", $r, "x")/*{overload:strtr(string, string, string)}*/; // reference
  strtr("abc", $v, "x")/*{overload:strtr(string, string, string)}*/; // mixed

  strip_tags("<b>a</b>", null)/*{overload:runtime}*/; // null
  strip_tags("<b>a</b>", true)/*{overload:runtime}*/; // bool
  strip_tags("<b>a</b>", 5)/*{overload:runtime}*/; // int
  strip_tags("<b>a</b>", 5.5)/*{overload:runtime}*/; // float
  strip_tags("<b>a</b>", "5")/*{overload:strip_tags(string, string=)}*/; // numeric-string
  strip_tags("<b>a</b>", "abc")/*{overload:strip_tags(string, string=)}*/; // string
  strip_tags("<b>a</b>", $m)/*{overload:runtime}*/; // mutable-string
  strip_tags("<b>a</b>", [1, 2])/*{overload:runtime}*/; // array
  strip_tags("<b>a</b>", $o)/*{overload:runtime}*/; // object
  strip_tags("<b>a</b>", $r)/*{overload:runtime}*/; // reference
  strip_tags("<b>a</b>", $v)/*{overload:runtime}*/; // mixed

  substr_replace(null, "x", 1)/*{overload:runtime}*/; // null
  substr_replace(true, "x", 1)/*{overload:runtime}*/; // bool
  substr_replace(5, "x", 1)/*{overload:runtime}*/; // int
  substr_replace(5.5, "x", 1)/*{overload:runtime}*/; // float
  substr_replace("5", "x", 1)/*{overload:substr_replace(string, string, int, int=)}*/; // numeric-string
  substr_replace("abc", "x", 1)/*{overload:substr_replace(string, string, int, int=)}*/; // string
  substr_replace($m, "x", 1)/*{overload:runtime}*/; // mutable-string
  substr_replace([1, 2], "x", 1)/*{overload:runtime}*/; // array
  substr_replace($o, "x", 1)/*{overload:runtime}*/; // object
  substr_replace($r, "x", 1)/*{overload:runtime}*/; // reference
  substr_replace($v, "x", 1)/*{overload:runtime}*/; // mixed
  substr_replace("abc", null, 1)/*{overload:runtime}*/; // null
  substr_replace("abc", true, 1)/*{overload:runtime}*/; // bool
  substr_replace("abc", 5, 1)/*{overload:runtime}*/; // int
  substr_replace("abc", 5.5, 1)/*{overload:runtime}*/; // float
  substr_replace("abc", "5", 1)/*{overload:substr_replace(string, string, int, int=)}*/; // numeric-string
  substr_replace("abc", "abc", 1)/*{overload:substr_replace(string, string, int, int=)}*/; // string
  substr_replace("abc", $m, 1)/*{overload:runtime}*/; // mutable-string
  substr_replace("abc", [1, 2], 1)/*{overload:runtime}*/; // array
  substr_replace("abc", $o, 1)/*{overload:runtime}*/; // object
  substr_replace("abc", $r, 1)/*{overload:runtime}*/; // reference
  substr_replace("abc", $v, 1)/*{overload:runtime}*/; // mixed

  mb_strpos(null, "a")/*{overload:mb_strpos(string, string, int=)}*/; // null
  mb_strpos(true, "a")/*{overload:mb_strpos(string, string, int=)}*/; // bool
  mb_strpos(5, "a")/*{overload:mb_strpos(string, string, int=)}*/; // int
  mb_strpos(5.5, "a")/*{overload:mb_strpos(string, string, int=)}*/; // float
  mb_strpos("5", "a")/*{overload:mb_strpos(string, string, int=)}*/; // numeric-string
  mb_strpos("abc", "a")/*{overload:mb_strpos(string, string, int=)}*/; // string
  mb_strpos($m, "a")/*{overload:mb_strpos(string, string, int=)}*/; // mutable-string
  mb_strpos([1, 2], "a")/*{overload:mb_strpos(string, string, int=)}*/; // array
  mb_strpos($o, "a")/*{overload:mb_strpos(string, string, int=)}*/; // object
  mb_strpos($r, "a")/*{overload:mb_strpos(string, string, int=)}*/; // reference
  mb_strpos($v, "a")/*{overload:mb_strpos(string, string, int=)}*/; // mixed

  mb_str_split(null)/*{overload:runtime}*/; // null
  mb_str_split(true)/*{overload:runtime}*/; // bool
  mb_str_split(5)/*{overload:runtime}*/; // int
  mb_str_split(5.5)/*{overload:runtime}*/; // float
  mb_str_split("5")/*{overload:mb_str_split(string)}*/; // numeric-string
  mb_str_split("abc")/*{overload:mb_str_split(string)}*/; // string
  mb_str_split($m)/*{overload:mb_str_split(PhpString, int=, string=)}*/; // mutable-string
  mb_str_split([1, 2])/*{overload:runtime}*/; // array
  mb_str_split($o)/*{overload:runtime}*/; // object
  mb_str_split($r)/*{overload:runtime}*/; // reference
  mb_str_split($v)/*{overload:runtime}*/; // mixed

  is_callable(null)/*{overload:is_callable(IPhpCallable, bool=)}*/; // null
  is_callable(true)/*{overload:is_callable(IPhpCallable, bool=)}*/; // bool
  is_callable(5)/*{overload:is_callable(IPhpCallable, bool=)}*/; // int
  is_callable(5.5)/*{overload:is_callable(IPhpCallable, bool=)}*/; // float
  is_callable("5")/*{overload:is_callable(IPhpCallable, bool=)}*/; // numeric-string
  is_callable("abc")/*{overload:is_callable(IPhpCallable, bool=)}*/; // string
  is_callable($m)/*{overload:is_callable(IPhpCallable, bool=)}*/; // mutable-string
  is_callable([1, 2])/*{overload:is_callable(IPhpCallable, bool=)}*/; // array
  is_callable($o)/*{overload:is_callable(IPhpCallable, bool=)}*/; // object
  is_callable($r)/*{overload:is_callable(IPhpCallable, bool=)}*/; // reference
  is_callable($v)/*{overload:is_callable(IPhpCallable, bool=)}*/; // mixed

}
