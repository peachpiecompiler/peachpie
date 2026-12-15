<?php
declare(strict_types=1);
// Strict-mode rows for ConversionTables.php: calls made from this file use declare(strict_types=1).

function s_int(int $x) { return $x; }
function s_float(float $x) { return $x; }
function s_string(string $x) { return $x; }
function s_bool(bool $x) { return $x; }
function s_array(array $x) { return $x; }
function s_nint(?int $x) { return $x; }
function s_int_string(int|string $x) { return $x; }
function s_int_float(int|float $x) { return $x; }
function s_float_string(float|string $x) { return $x; }
function s_class(S $x) { return $x; }

function strict_tables(): array {
    return [
        'Strict_Long' => fn($v) => s_int($v),
        'Strict_Double' => fn($v) => s_float($v),
        'Strict_String' => fn($v) => s_string($v),
        'Strict_Boolean' => fn($v) => s_bool($v),
        'Strict_PhpArray' => fn($v) => s_array($v),
        'Strict_NullableLong' => fn($v) => s_nint($v),
        'Strict_IntString' => fn($v) => s_int_string($v),
        'Strict_IntFloat' => fn($v) => s_int_float($v),
        'Strict_FloatString' => fn($v) => s_float_string($v),
        'Strict_Class' => fn($v) => s_class($v),
    ];
}
