<?php
namespace StringSwitchState;

trait Dispatch {
    function dispatch(string $value) {
        switch ($value) {
            case 'alpha': return 'A';
            case 'beta': return 'B';
            case 'gamma': return 'C';
            default: return 'D';
        }
    }
}
class First { use Dispatch; }
class Second { use Dispatch { dispatch as aliasDispatch; } }

function generator() {
    switch ((string)(yield 'ready')) {
        case 'alpha': yield 'A'; break;
        case 'beta': yield 'B'; break;
        case 'gamma': yield 'C';
        default: yield 'D';
    }
    yield 'end';
}
function yieldingCase(string $value) {
    switch ($value) {
        case 'alpha': yield 'A'; break;
        case (yield 'case'): yield 'match'; break;
        case 'gamma': yield 'C'; break;
        default: yield 'miss';
    }
}
function finalSwitch(string $value, &$log) {
    try {
        switch ($value) {
            case 'alpha': $log .= 'a'; return 'A';
            case 'beta': $log .= 'b'; throw new \Exception('B');
            case 'gamma': $log .= 'c'; break;
            default: $log .= 'd';
        }
        return 'after';
    } finally { $log .= 'F'; }
}
function gotoSwitch(string $value) {
    switch ($value) {
        case 'alpha': goto outside;
        case 'beta': return 'B';
        case 'gamma': return 'C';
        default: return 'D';
    }
    outside: return 'outside';
}
foreach (['alpha', 'beta', 'gamma', 'missing'] as $value) {
    $g = generator();
    echo $g->current(), ':', $g->send($value), ':';
    $g->next(); echo $g->current(), ':';
    $g->next(); echo $g->current(), "\n";
    $g = yieldingCase($value); echo $g->current(), ':', $g->send('beta'), "\n";
    $log = '';
    try { $result = finalSwitch($value, $log); } catch (\Exception $e) { $result = $e->getMessage(); }
    echo $result, ':', $log, ':', gotoSwitch($value), "\n";
    $a = new First; $b = new Second;
    echo $a->dispatch($value), ':', $b->aliasDispatch($value), "\n";
}
