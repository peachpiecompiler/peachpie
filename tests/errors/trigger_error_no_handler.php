<?php
// without a handler, a user warning, notice or deprecation does not end the script
foreach ([E_USER_WARNING, E_USER_NOTICE, E_USER_DEPRECATED] as $level) {
    var_dump(trigger_error("level $level", $level));
    echo "after $level\n";
}
echo "done\n";
