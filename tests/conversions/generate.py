#!/usr/bin/env python3
"""Generates the conversion matrix scripts in this folder.

Each script prints one row per target type; each row lists every source value
and the converted result (or the thrown exception class, or warning markers).
Run: python3 generate.py   (from this folder)
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))

COMMON = r'''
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
'''

# target label -> PHP type
TARGETS = [
    ('int', 'int'), ('float', 'float'), ('string', 'string'), ('bool', 'bool'),
    ('array', 'array'), ('?int', '?int'), ('int|string', 'int|string'),
    ('int|float', 'int|float'), ('object', 'object'), ('S', 'S'),
]

def fname(t):
    return {'?int': 'nint', 'int|string': 'int_string', 'int|float': 'int_float'}.get(t, t.lower())

def user_funcs():
    out = []
    for label, t in TARGETS:
        out.append(f'function f_{fname(label)}({t} $x) {{ return $x; }}')
    return '\n'.join(out) + '\n'

def ret_funcs():
    out = []
    for label, t in TARGETS:
        out.append(f'function r_{fname(label)}($x): {t} {{ return $x; }}')
    return '\n'.join(out) + '\n'

# library functions with a parameter of the given type; the result reveals the converted value
LIB = [
    ('int (intdiv)', 'intdiv($v, 1)'),
    ('float (fdiv)', 'fdiv($v, 1)'),
    ('string (str_repeat)', 'str_repeat($v, 1)'),
    ('bool (htmlspecialchars $double_encode)', "htmlspecialchars('&amp;', ENT_QUOTES, null, $v)"),
    ('array (array_values)', 'array_values($v)'),
    ('?int (array_slice $length)', 'array_slice([1, 2, 3], 0, $v)'),
    ('array|string (str_replace $subject)', "str_replace('', '', $v)"),
    ('object (get_class)', 'get_class($v)'),
]

def body_cast():
    rows = [
        ('(int)', '(int)$v'), ('(float)', '(float)$v'), ('(string)', '(string)$v'),
        ('(bool)', '(bool)$v'), ('(array)', '(array)$v'), ('(object)', '(object)$v'),
    ]
    return ''.join(f"row('{l}', fn($v) => {e});\n" for l, e in rows)

def body_user():
    return user_funcs() + '\n' + ''.join(f"row('{l}', fn($v) => f_{fname(l)}($v));\n" for l, _ in TARGETS)

def body_lib():
    return ''.join(f"row('{l}', fn($v) => {e});\n" for l, e in LIB)

def body_dynamic():
    s = user_funcs() + '\n'
    s += "row('$f() int (intdiv)', function ($v) { $f = 'intdiv'; return $f($v, 1); });\n"
    s += "row('$f() float (fdiv)', function ($v) { $f = 'fdiv'; return $f($v, 1); });\n"
    s += "row('$f() string (str_repeat)', function ($v) { $f = 'str_repeat'; return $f($v, 1); });\n"
    for l, _ in TARGETS:
        s += f"row('$f() {l}', function ($v) {{ $f = __NAMESPACE__ . '\\f_{fname(l)}'; return $f($v); }});\n"
    return s

def body_call_user_func():
    s = user_funcs() + '\n'
    s += "row('call_user_func int (intdiv)', fn($v) => call_user_func('intdiv', $v, 1));\n"
    s += "row('call_user_func float (fdiv)', fn($v) => call_user_func('fdiv', $v, 1));\n"
    s += "row('call_user_func string (str_repeat)', fn($v) => call_user_func('str_repeat', $v, 1));\n"
    for l, _ in TARGETS:
        s += f"row('call_user_func {l}', fn($v) => call_user_func(__NAMESPACE__ . '\\f_{fname(l)}', $v));\n"
    return s

def body_callback():
    s = user_funcs() + '\n'
    for l, t in [('int', 'int'), ('string', 'string'), ('bool', 'bool')]:
        s += f"row('array_map closure {l}', fn($v) => array_map(fn({t} $x) => $x, [$v])[0]);\n"
    s += "row('array_map int (intdiv)', fn($v) => array_map('intdiv', [$v], [1])[0]);\n"
    for l, _ in TARGETS:
        s += f"row('array_map {l}', fn($v) => array_map(__NAMESPACE__ . '\\f_{fname(l)}', [$v])[0]);\n"
    return s

def body_property():
    props = '\n'.join(f'    public {t} ${fname(l)};' for l, t in TARGETS)
    s = f'class P {{\n{props}\n}}\n\n'
    for l, _ in TARGETS:
        s += f"row('{l}', function ($v) {{ $p = new P; $p->{fname(l)} = $v; return $p->{fname(l)}; }});\n"
    return s

def body_return():
    return ret_funcs() + '\n' + ''.join(f"row('{l}', fn($v) => r_{fname(l)}($v));\n" for l, _ in TARGETS)

PATHS = [
    ('user_func', body_user),
    ('lib_func', body_lib),
    ('dynamic_call', body_dynamic),
    ('call_user_func', body_call_user_func),
    ('callback', body_callback),
    ('property', body_property),
    ('return', body_return),
]

def write(name, strict, body):
    ns = 'conversions\\' + name
    head = '<?php\n' + ('declare(strict_types=1);\n' if strict else '')
    text = head + f'namespace {ns};\n' + COMMON + '\n' + body
    with open(os.path.join(HERE, name + '.php'), 'w', newline='\n') as f:
        f.write(text)

write('cast', False, body_cast())
for path, body in PATHS:
    write('coercive_' + path, False, body())
    write('strict_' + path, True, body())
