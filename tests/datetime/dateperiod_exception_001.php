<?php
namespace datetime\dateperiod_exception_001;

// PHP 8.3+: DatePeriod throws DateMalformedPeriodStringException (extends DateException extends Exception)
// E_DEPRECATED is off: "Passing null to parameter #3" is #1215
error_reporting(E_ALL & ~E_DEPRECATED);

function make() {
    return new \DatePeriod(new \DateTime("2020-01-01"), new \DateInterval("P1D"), null);
}

function test() {
    try { make(); echo "no exception\n"; }
    catch (\DateMalformedPeriodStringException $e) { echo "caught ", get_class($e), "\n"; }

    try { make(); echo "no exception\n"; }
    catch (\DateException $e) { echo "caught as DateException: ", get_class($e), "\n"; }

    try { make(); echo "no exception\n"; }
    catch (\Exception $e) {
        echo "caught as Exception: ", get_class($e), "\n";
        echo "instanceof Exception: ", var_export($e instanceof \Exception, true), "\n";
        echo "instanceof DateException: ", var_export($e instanceof \DateException, true), "\n";
        echo "instanceof Error: ", var_export($e instanceof \Error, true), "\n";
        echo "message: ", $e->getMessage(), "\n";
        echo "code: ", $e->getCode(), "\n";
    }

    echo "parent of DateMalformedPeriodStringException: ", get_parent_class(\DateMalformedPeriodStringException::class), "\n";
    echo "parent of DateException: ", get_parent_class(\DateException::class), "\n";

    $e = new \DateMalformedPeriodStringException("custom", 5);
    echo get_class($e), " ", $e->getMessage(), " ", $e->getCode(), "\n";
}

test();
