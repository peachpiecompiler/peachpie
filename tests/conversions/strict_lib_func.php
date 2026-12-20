<?php
declare(strict_types=1);
namespace conversions\strict_lib_func;

class S { function __toString(): string { return "7"; } }

function values(): array {
    return [
        'null' => null, 'true' => true, 'false' => false,
        'int 0' => 0, 'int 42' => 42, 'int -1' => -1,
        'float 1.0' => 1.0, 'float 1.5' => 1.5, 'float NAN' => NAN, 'float INF' => INF, 'float 1e20' => 1e20,
        'str "42"' => "42", 'str "1.5"' => "1.5", 'str " 42"' => " 42", 'str "42 "' => "42 ", 'str "1e3"' => "1e3",
        'str "42abc"' => "42abc", 'str "abc"' => "abc", 'str ""' => "",
        'array []' => [], 'array [1]' => [1],
        'stdClass' => new \stdClass, 'S __toString' => new S, 'Closure' => function () {},
        'resource' => fopen('php://memory', 'r'),
    ];
}

function d($v): string {
    if (is_null($v)) return 'null';
    if (is_bool($v)) return $v ? 'true' : 'false';
    if (is_int($v)) return 'int(' . $v . ')';
    if (is_float($v)) {
        // own formatting: float to string conversion is tested by the (string) row, keep it out of the other rows
        if (is_nan($v)) return 'float(NAN)';
        if (is_infinite($v)) return $v > 0 ? 'float(INF)' : 'float(-INF)';
        return 'float(' . (floor($v) == $v ? sprintf('%.1f', $v) : rtrim(sprintf('%.10f', $v), '0')) . ')';
    }
    if (is_string($v)) return 'string(' . json_encode($v) . ')';
    if (is_array($v)) { $j = json_encode($v); return 'array' . ($j === false ? '#' . count($v) : $j); }
    if ($v instanceof \Closure) return 'Closure';
    if ($v instanceof \stdClass) return 'stdClass' . json_encode($v);
    if (is_object($v)) return 'object(' . get_class($v) . ')';
    if (is_resource($v)) return 'resource';
    return gettype($v);
}

$GLOBALS['__w'] = [];
set_error_handler(function ($no, $str) {
    $m = [E_WARNING => 'W', E_NOTICE => 'N', E_DEPRECATED => 'D', E_USER_WARNING => 'UW', E_USER_NOTICE => 'UN', E_USER_DEPRECATED => 'UD'];
    $GLOBALS['__w'][] = $m[$no] ?? ('E' . $no);
    return true;
});

function row(string $target, callable $fn) {
    echo "[$target]\n";
    foreach (values() as $k => $v) {
        $GLOBALS['__w'] = [];
        try {
            $r = $fn($v);
            $s = d($r);
            if (is_resource($v)) {
                // resource ids differ between PHP and PeachPie; mask them
                $id = (int)$v;
                if ($r === $id) $s = 'int(<resource id>)';
                elseif ($r === (float)$id) $s = 'float(<resource id>)';
                elseif (is_string($r)) $s = str_replace('#' . $id, '#<id>', $s);
            }
        } catch (\Throwable $e) {
            $s = '!' . get_class($e);
        }
        echo "  $k => $s", $GLOBALS['__w'] ? ' +' . implode(',', array_unique($GLOBALS['__w'])) : '', "\n";
    }
}

row('int (intdiv)', fn($v) => intdiv($v, 1));
row('float (fdiv)', fn($v) => fdiv($v, 1));
row('string (str_repeat)', fn($v) => str_repeat($v, 1));
row('bool (htmlspecialchars $double_encode)', fn($v) => htmlspecialchars('&amp;', ENT_QUOTES, null, $v));
row('array (array_values)', fn($v) => array_values($v));
row('?int (array_slice $length)', fn($v) => array_slice([1, 2, 3], 0, $v));
row('array|string (str_replace $subject)', fn($v) => str_replace('', '', $v));
row('object (get_class)', fn($v) => get_class($v));
