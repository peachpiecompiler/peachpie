<?php
declare(strict_types = 1);
declare(ticks = 1)/*!PHP5012!*/;

function foo(int $x): int { return $x; }

echo foo(1);
