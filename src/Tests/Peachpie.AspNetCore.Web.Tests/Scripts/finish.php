<?php
echo 'finished';
fastcgi_finish_request();
\Peachpie\AspNetCore\Web\Tests\WorkerGate::Wait($_SERVER['GATE_ID']);
echo 'not in response';
