<?php
namespace conversions\float_to_string;

// float -> string: (string), string parameter, concatenation and echo use `precision` (14 digits);
// var_dump, var_export, json_encode and serialize use `serialize_precision` (-1, shortest round-trip).

function floats(): array {
    return [
        '0.1+0.2' => 0.1 + 0.2, '1/3' => 1 / 3, '1e15' => 1e15, '1e-7' => 1e-7, '-0.0' => -0.0,
        '17 digits' => 1234567890.1234567, '1.5' => 1.5, '1e20' => 1e20,
    ];
}

function s(string $x) { return $x; }

function row(string $label, callable $fn) {
    $out = [];
    foreach (floats() as $name => $f) {
        try {
            ob_start();
            $r = $fn($f);
            $echoed = ob_get_clean();
            $out[] = $name . ': ' . ($r ?? trim($echoed));
        } catch (\Throwable $e) {
            ob_end_clean();
            $out[] = $name . ': !' . get_class($e);
        }
    }
    echo $label, ' | ', implode(' | ', $out), "\n";
}

row('(string)', fn($f) => (string)$f);
row('string parameter', fn($f) => s($f));
row('concatenation', fn($f) => 'x' . $f);
row('interpolation', fn($f) => "x$f");
row('echo', function ($f) { echo $f; });
row('strval', fn($f) => strval($f));
row('var_dump', function ($f) { var_dump($f); });
row('var_export', fn($f) => var_export($f, true));
row('json_encode', fn($f) => json_encode($f));
row('serialize', fn($f) => serialize($f));
