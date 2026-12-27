<?php
namespace StringSwitch;

function choose(string $value) {
    switch ($value) {
        case 'alpha': return 1;
        case 'beta': return 2;
        case 'gamma': return 3;
        case 'delta': return 4;
        case 'epsilon': return 5;
        case '': return 6;
        case "a\0b": return 7;
        case '日本語': return 8;
        default: return -1;
    }
}
foreach (['alpha', 'beta', 'gamma', 'delta', 'epsilon', '', "a\0b", '日本語', 'missing', 'ALPHA'] as $value) {
    echo choose($value), ':';
}
echo "\n";

function numeric(string $value) {
    switch ($value) {
        case '9007199254740993': return 0;
        case '9007199254740992': return 1;
        case '9.007199254740992e15': return 2;
        case '01': return 3;
        case '1.0': return 4;
        case '0': return 5;
        case '2e2': return 6;
        case 'text': return 7;
        default: return -1;
    }
}
foreach (['9007199254740993', '9007199254740992', '9.007199254740992e15', '01', '1', '1e0', '+1', '0', '-0', '00.0', '200', 'text', 'missing'] as $value) {
    echo numeric($value), ':';
}
echo "\n";

function fallthrough(string $value) {
    $result = '';
    switch ($value) {
        case 'alpha': $result .= 'A';
        case 'beta': $result .= 'B'; break;
        default: $result .= 'D';
        case 'gamma': $result .= 'C';
        case 'alpha': $result .= 'X'; break;
    }
    return $result;
}
function noDefault(string $value) {
    $result = 'none';
    switch ($value) {
        case 'alpha': $result = 'A'; break;
        case 'beta': $result = 'B'; break;
        case 'gamma': $result = 'C'; break;
    }
    return $result;
}
foreach (['alpha', 'beta', 'gamma', 'missing'] as $value) {
    echo fallthrough($value), ':', noDefault($value), "\n";
}

function evaluateOnce($value, &$count) {
    switch (($count++ ? (string)$value : (string)$value)) {
        case 'alpha': return 'A';
        case 'beta': return 'B';
        case 'gamma': return 'C';
        default: return 'D';
    }
}
function dynamicCase(string $value, &$count) {
    switch ($value) {
        case 'alpha': return 'A';
        case (++$count ? 'beta' : 'gamma'): return 'B';
        case 'delta': return 'D';
        default: return 'none';
    }
}
$count = 0;
foreach (['alpha', 'beta', 'gamma', 'missing'] as $value) echo evaluateOnce($value, $count), ':', $count, "\n";
$count = 0;
foreach (['alpha', 'beta', 'delta', 'missing'] as $value) echo dynamicCase($value, $count), ':', $count, "\n";

function nullable(?string $value) {
    switch ($value) {
        case 'alpha': return 'A';
        case 'beta': return 'B';
        case 'gamma': return 'C';
        case '': return 'empty';
        default: return 'none';
    }
}
foreach ([null, '', 'alpha', 'missing'] as $value) echo nullable($value), ':';
echo "\n";

function mixed($value) {
    switch ($value) {
        case 'alpha': return 'A';
        case 'beta': return 'B';
        case 'gamma': return 'C';
        case '': return 'empty';
        default: return 'none';
    }
}
foreach ([true, false, null, '', 'alpha', []] as $value) echo mixed($value), ':';
echo "\n";

const LABEL = 'beta';
class Labels { const GAMMA = 'gamma'; }
function constants(string $value) {
    switch ($value) {
        case 'al' . 'pha': return 'A';
        case LABEL: return 'B';
        case Labels::GAMMA: return 'C';
        default: return 'none';
    }
}
foreach (['alpha', 'beta', 'gamma', 'missing'] as $value) echo constants($value), ':';
echo "\n";
