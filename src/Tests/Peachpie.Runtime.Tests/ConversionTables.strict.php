<?php
declare(strict_types=1);
// Strict-mode rows for ConversionTables.php: calls made from this file use declare(strict_types=1).

function s_int(int $x) { return $x; }
function s_float(float $x) { return $x; }
function s_string(string $x) { return $x; }
function s_bool(bool $x) { return $x; }
function s_array(array $x) { return $x; }

function strict_tables(): array {
    return [
        'Strict_Long' => fn($v) => s_int($v),
        'Strict_Double' => fn($v) => s_float($v),
        'Strict_String' => fn($v) => s_string($v),
        'Strict_Boolean' => fn($v) => s_bool($v),
        'Strict_PhpArray' => fn($v) => s_array($v),
    ];
}
