<?php
declare(strict_types = 2)/*!PHP4094!*/;
declare(strict_types = "1")/*!PHP4094!*/;
declare(strict_types = FOO)/*!PHP4091!*/;
declare(strict_types = -1)/*!PHP4091!*/;
declare(strict_types = 1)/*!PHP4093!*/ {
}

echo 1;

declare(strict_types = 1)/*!PHP4092!*/;

function foo() {
  declare(strict_types = 0)/*!PHP4092!*/;
}
