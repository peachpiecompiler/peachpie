<?php
namespace tests\process;

/**
 * @group process
 * @group proc_open
 */
// the command needs a POSIX shell
if (PHP_OS_FAMILY === 'Windows') {
    exit("***SKIP***");
}

// Test that commands with quoted arguments containing spaces are passed correctly
// to the shell. This exercises the ArgumentList path on Linux/macOS.
$pipes2 = null;
$process2 = proc_open("printf '%s|' 'a b' c", [1 => ['pipe', 'w']], $pipes2);
if (is_resource($process2)) {
    $output = stream_get_contents($pipes2[1]);
    fclose($pipes2[1]);
    $code2 = proc_close($process2);
    echo "printf output: $output\n";  // expected: a b|c|
    if ($output !== "a b|c|") echo "FAIL\n";
    echo "printf exit code: $code2\n";  // expected: 0
    if ($code2 !== 0) echo "FAIL\n";
} else {
    echo "failed to open process for printf test\n";
}

echo "done\n";
