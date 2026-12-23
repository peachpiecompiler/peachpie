<?php
// values of the E_* constants (E_STRICT is left out: reading it is deprecated in PHP 8.4)
foreach (['E_ERROR', 'E_WARNING', 'E_PARSE', 'E_NOTICE', 'E_CORE_ERROR', 'E_CORE_WARNING',
          'E_COMPILE_ERROR', 'E_COMPILE_WARNING', 'E_USER_ERROR', 'E_USER_WARNING', 'E_USER_NOTICE',
          'E_RECOVERABLE_ERROR', 'E_DEPRECATED', 'E_USER_DEPRECATED', 'E_ALL'] as $name) {
    echo $name, " = ", constant($name), "\n";
}
