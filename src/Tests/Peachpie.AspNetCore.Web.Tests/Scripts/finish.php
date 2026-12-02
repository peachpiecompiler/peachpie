<?php
echo 'finished';
fastcgi_finish_request();
$until = microtime(true) + 15;
while (!file_exists($_SERVER['RELEASE_FILE']) && microtime(true) < $until) {
    clearstatcache();
    usleep(1000);
}
file_put_contents($_SERVER['CONTINUED_FILE'], 'continued');
echo 'not in response';
