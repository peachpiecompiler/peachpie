<?php
function handler($errno, $errstr) {
    echo "handler: $errno $errstr\n";
    return true;
}
set_error_handler('handler');

foreach ([E_USER_WARNING, E_USER_NOTICE, E_USER_DEPRECATED] as $level) {
    var_dump(trigger_error("level $level", $level));
    echo "after $level\n";
}

var_dump(user_error("alias", E_USER_WARNING));
echo "done\n";
