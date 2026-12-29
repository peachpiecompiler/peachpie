#!/usr/bin/env python3
"""Generates the overload scripts in this folder (stage 4b of the conversions redesign).

Library functions and classes whose PeachPie implementation has more than one public CLR overload
differing in a parameter type are called with one argument varied over the argument kinds,
in four ways: a direct call, a direct call with an untyped variable, a dynamic call ($f(), new $c)
and call_user_func. The same calls are generated into a strict_types=1 file.
The expected output comes from PHP, which has one signature per function, so any line where
PeachPie differs shows an overload choice (or a conversion after it) that does not match PHP.

Run: python3 generate.py   (from this folder)
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))

# kind -> (setup statements for a direct call, expression)
KINDS = [
    ('null', '', 'null'),
    ('bool', '', 'true'),
    ('int', '', '5'),
    ('float', '', '5.5'),
    ('numeric-string', '', '"5"'),
    ('string', '', '"abc"'),
    ('mutable-string', '$m = "ab"; $m .= "c"; ', '$m'),
    ('array', '', '[1, 2]'),
    ('object', '', 'new \\stdClass'),
    ('reference', '$x = 5; $r = &$x; ', '$r'),
]

# (callee, arguments with ARG, post-processing of the result or None)
FUNCTIONS = [
    ('abs', 'ARG', None),
    ('count_chars', 'ARG', 'nz'),
    ('count_chars', 'ARG, 3', None),
    ('implode', 'ARG', None),
    ('implode', 'ARG, ["a", "b"]', None),
    ('join', 'ARG', None),
    ('max', 'ARG', None),
    ('max', 'ARG, 3', None),
    ('min', 'ARG', None),
    ('min', 'ARG, 3', None),
    ('range', 'ARG, 3', None),
    ('range', '1, ARG', None),
    ('strtr', '"abc", ARG', None),
    ('strtr', '"abc", ARG, "x"', None),
    ('strip_tags', '"<b>a</b><i>b</i>", ARG', None),
    ('substr_replace', 'ARG, "X", 1', None),
    ('substr_replace', '"abcdef", ARG, 1', None),
    ('substr_replace', '"abcdef", "X", ARG', None),
    ('mb_strpos', 'ARG, "5"', None),
    ('mb_strpos', '"a5", ARG', None),
    ('mb_str_split', 'ARG', None),
    ('is_callable', 'ARG', None),
]

CLASSES = [
    ('LimitIterator', 'new \\ArrayIterator([1, 2, 3]), ARG', 'it'),
    ('DatePeriod', 'new \\DateTime("2020-01-01"), new \\DateInterval("P1D"), ARG', 'dp'),
    ('CachingIterator', 'ARG', 'it'),
]

COMMON = r'''
error_reporting(0);

function d($v): string {
    if (is_null($v)) return 'null';
    if (is_bool($v)) return $v ? 'true' : 'false';
    if (is_int($v)) return 'int(' . $v . ')';
    if (is_float($v)) return 'float(' . (floor($v) == $v ? sprintf('%.1f', $v) : rtrim(sprintf('%.10f', $v), '0')) . ')';
    if (is_string($v)) return 'string(' . json_encode($v) . ')';
    if (is_array($v)) { $j = json_encode($v); return 'array' . ($j === false ? '#' . count($v) : $j); }
    if (is_object($v)) return 'object(' . get_class($v) . ')';
    return gettype($v);
}

/** count_chars() mode 0: the characters with a non-zero count */
function nz($r) { return is_array($r) ? array_keys(array_filter($r)) : $r; }

/** an iterator's values */
function it($r) { return $r instanceof \Traversable ? iterator_to_array($r, false) : $r; }

/** a DatePeriod's dates */
function dp($r) {
    if (!$r instanceof \DatePeriod) return $r;
    $a = [];
    foreach ($r as $dt) $a[] = $dt->format('m-d');
    return $a;
}

function run(string $label, callable $fn, ?string $post) {
    try {
        $r = $fn();
        if ($post !== null) $r = (__NAMESPACE__ . '\\' . $post)($r);
        echo $label, ' => ', d($r), "\n";
    } catch (\Throwable $e) {
        echo $label, ' => ', get_class($e), "\n";
    }
}

function values(): array {
    $m = "ab"; $m .= "c";
    $x = 5;
    return [
        'null' => null, 'bool' => true, 'int' => 5, 'float' => 5.5, 'numeric-string' => "5", 'string' => "abc",
        'mutable-string' => $m, 'array' => [1, 2], 'object' => new \stdClass, 'reference' => &$x,
    ];
}
'''


# (call, form, kind) left out of the generated scripts because PeachPie crashes on them
# (compile error or a .NET exception PHP code cannot catch); see crash_*.php and the stage 4b report.
# Empty since stage 4b step 1, which fixed the crashes listed here before.
CRASHES = set()


def emit(out, call, forms, p):
    post = ("'" + p + "'") if p else 'null'
    for form, make in forms:
        for kind, setup, expr in KINDS:
            line = 'run(%r, %s, %s);' % (form + ' ' + kind, make(kind, setup, expr), post)
            if (call, form, kind) in CRASHES:
                out.append('// left out, crashes PeachPie: ' + line)
            else:
                out.append(line)


def script(ns, strict):
    out = []
    out.append('<?php')
    if strict:
        out.append('declare(strict_types=1);')
    out.append('namespace ' + ns + ';')
    out.append(COMMON)
    n = 0
    for name, args, p in FUNCTIONS:
        n += 1
        fn = 'f%d' % n
        out.append('// %s(%s)' % (name, args))
        out.append('function %s($a) { return \\%s(%s); }' % (fn, name, args.replace('ARG', '$a')))
        out.append('echo "\\n%s(%s)\\n";' % (name, args.replace('"', '\\"').replace('$', '\\$')))
        forms = [
            ('direct', lambda k, setup, expr: 'function () { %sreturn \\%s(%s); }' % (setup, name, args.replace('ARG', expr))),
            ('var', lambda k, setup, expr: 'function () { return %s(values()[%r]); }' % (fn, k)),
            ('dyn', lambda k, setup, expr: 'function () { $v = values()[%r]; $f = %r; return $f(%s); }' % (k, name, args.replace('ARG', '$v'))),
            ('cuf', lambda k, setup, expr: 'function () { $v = values()[%r]; return \\call_user_func(%r, %s); }' % (k, name, args.replace('ARG', '$v'))),
        ]
        emit(out, '%s(%s)' % (name, args), forms, p)
        out.append('')

    for name, args, p in CLASSES:
        n += 1
        fn = 'f%d' % n
        out.append('// new %s(%s)' % (name, args))
        out.append('function %s($a) { return new \\%s(%s); }' % (fn, name, args.replace('ARG', '$a')))
        out.append('echo "\\nnew %s(%s)\\n";' % (name, args.replace('"', '\\"').replace('$', '\\$')))
        forms = [
            ('direct', lambda k, setup, expr: 'function () { %sreturn new \\%s(%s); }' % (setup, name, args.replace('ARG', expr))),
            ('var', lambda k, setup, expr: 'function () { return %s(values()[%r]); }' % (fn, k)),
            ('dyn', lambda k, setup, expr: 'function () { $v = values()[%r]; $c = %r; return new $c(%s); }' % (k, '\\' + name, args.replace('ARG', '$v'))),
        ]
        emit(out, 'new %s(%s)' % (name, args), forms, p)
        out.append('')

    return '\n'.join(out) + '\n'


def main():
    for fname, strict in (('lib_overloads', False), ('lib_overloads_strict', True)):
        with open(os.path.join(HERE, fname + '.php'), 'w', newline='\n') as f:
            f.write(script('overloads\\' + fname, strict))


if __name__ == '__main__':
    main()
