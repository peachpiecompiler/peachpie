<?php
namespace GlobalConstantAttributes;

use Deprecated;

#[Deprecated]
const BASIC = 1;

#[Deprecated(message: 'Use REPLACEMENT instead', since: '8.5')]
const OLD_VALUE = 2, REPLACEMENT = 3;

#[UnknownAttribute('metadata')]
#[AnotherAttribute(value: 42)]
const CUSTOM = 4;

echo BASIC, OLD_VALUE, REPLACEMENT, CUSTOM;
