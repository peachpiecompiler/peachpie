<?php
namespace process\value_error_sleep;
// A negative time: PHP 8 throws ValueError, PHP 7 raises E_WARNING and returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function d(string $f) { return $f; }

t("direct sleep -1", function () { return sleep(-1); });
t("dynamic sleep -1", function () { $f = d('sleep'); return $f(-1); });
t("direct sleep 0", function () { return sleep(0); });
t("dynamic sleep 0", function () { $f = d('sleep'); return $f(0); });
t("direct usleep -1", function () { return usleep(-1); });
t("dynamic usleep -1", function () { $f = d('usleep'); return $f(-1); });
t("direct usleep 0", function () { return usleep(0); });
t("dynamic usleep 0", function () { $f = d('usleep'); return $f(0); });
t("direct time_nanosleep seconds", function () { return time_nanosleep(-1, 0); });
t("dynamic time_nanosleep seconds", function () { $f = d('time_nanosleep'); return $f(-1, 0); });
t("direct time_nanosleep nanoseconds", function () { return time_nanosleep(0, -1); });
t("dynamic time_nanosleep nanoseconds", function () { $f = d('time_nanosleep'); return $f(0, -1); });
t("direct time_nanosleep both", function () { return time_nanosleep(-1, -1); });
t("dynamic time_nanosleep both", function () { $f = d('time_nanosleep'); return $f(-1, -1); });
t("direct time_nanosleep 0", function () { return time_nanosleep(0, 0); });
t("dynamic time_nanosleep 0", function () { $f = d('time_nanosleep'); return $f(0, 0); });

echo "Done.\n";
