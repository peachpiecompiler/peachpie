<?php
// an exception thrown by a sort callback reaches the caller as it is
foreach (["usort", "uasort", "uksort"] as $f) {
    $a = ["b" => 2, "a" => 1, "c" => 3];
    try {
        $f($a, function ($x, $y) { throw new \RuntimeException("from callback"); });
        echo "$f: no exception\n";
    } catch (\Throwable $e) {
        echo "$f: ", get_class($e), ": ", $e->getMessage(), "\n";
    }
}
echo "Done.\n";
