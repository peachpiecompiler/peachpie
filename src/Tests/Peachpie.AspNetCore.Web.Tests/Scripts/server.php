<?php
foreach (array('SCRIPT_NAME', 'SCRIPT_FILENAME', 'PHP_SELF', 'PATH_INFO', 'DOCUMENT_ROOT',
    'REDIRECT_STATUS', 'REDIRECT_URL', 'REMOTE_USER', 'AUTH_TYPE', 'ORDER') as $key) {
    echo $key, '=', isset($_SERVER[$key]) ? $_SERVER[$key] : '<absent>', "\n";
}
echo 'sapi=', php_sapi_name(), "\n";
