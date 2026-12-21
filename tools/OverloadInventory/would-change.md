Changed calls: 588. fixed 152, regression 27, both match 95, both differ 200, not run 114.

| Routine | fixed | regression | both match | both differ | not run |
|---|---:|---:|---:|---:|---:|
| abs | 2 | 0 | 4 | 0 | 0 |
| count_chars | 0 | 5 | 0 | 10 | 0 |
| implode | 4 | 0 | 0 | 1 | 0 |
| is_callable | 25 | 0 | 8 | 19 | 0 |
| join | 4 | 0 | 0 | 1 | 0 |
| max | 5 | 6 | 2 | 5 | 0 |
| mb_str_split | 0 | 0 | 2 | 0 | 0 |
| mb_stripos | 16 | 0 | 14 | 50 | 0 |
| mb_strpos | 16 | 0 | 14 | 50 | 0 |
| min | 2 | 7 | 3 | 6 | 0 |
| range | 0 | 0 | 0 | 8 | 0 |
| session_set_cookie_params | 4 | 0 | 0 | 13 | 0 |
| session_set_save_handler | 37 | 4 | 2 | 24 | 0 |
| setcookie | 13 | 0 | 8 | 1 | 0 |
| setrawcookie | 13 | 0 | 8 | 1 | 0 |
| stream_context_set_option | 1 | 0 | 2 | 2 | 0 |
| stream_is_local | 1 | 0 | 0 | 5 | 0 |
| strip_tags | 1 | 0 | 2 | 0 | 0 |
| strtr | 1 | 0 | 2 | 2 | 0 |
| substr_replace | 7 | 5 | 24 | 2 | 0 |
| DatePeriod::__construct | 0 | 0 | 0 | 0 | 10 |
| ReflectionMethod::__construct | 0 | 0 | 0 | 0 | 2 |
| ReflectionProperty::setValue | 0 | 0 | 0 | 0 | 13 |
| CachingIterator::__construct | 0 | 0 | 0 | 0 | 34 |
| CallbackFilterIterator::__construct | 0 | 0 | 0 | 0 | 4 |
| LimitIterator::__construct | 0 | 0 | 0 | 0 | 13 |
| RecursiveRegexIterator::__construct | 0 | 0 | 0 | 0 | 14 |
| RegexIterator::__construct | 0 | 0 | 0 | 0 | 21 |
| ZipArchive::addFromString | 0 | 0 | 0 | 0 | 3 |

| # | Routine | Args | Pos | Kind | Path | Today | Proposed | Result today | Result proposed | PHP 8.4 | Class |
|---:|---|---:|---:|---|---|---|---|---|---|---|---|
| 1 | abs | 1 | 1 | null | typed | throws NotImplementedException | abs(PhpNumber) | throws NotImplementedException | int(0) | int(0) | fixed |
| 2 | abs | 1 | 1 | int | value | abs(PhpNumber) | abs(long) | int(5) | int(5) | int(5) | both match |
| 3 | abs | 1 | 1 | float | value | abs(PhpNumber) | abs(double) | float(5.5) | float(5.5) | float(5.5) | both match |
| 4 | abs | 1 | 1 | array | typed | abs(long) | abs(PhpNumber) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 5 | abs | 1 | 1 | object | typed | throws NotImplementedException | abs(PhpNumber) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 6 | abs | 1 | 1 | reference | value | abs(PhpNumber) | abs(long) | int(5) | int(5) | int(5) | both match |
| 7 | count_chars | 1 | 1 | null | value | count_chars(Byte[], int) | count_chars(PhpString) | [0=>int(0), 1=>int(0), 2=>int(0), 3=>int(0), 4=>int(0), 5=>int(0), ... | [] | [0=>int(0), 1=>int(0), 2=>int(0), 3=>int(0), 4=>int(0), 5=>int(0), ... | regression |
| 8 | count_chars | 2 | 1 | bool | value | count_chars(PhpString) | count_chars(Byte[], int) | [49=>int(1)] | null | throws ValueError | both differ |
| 9 | count_chars | 2 | 1 | bool | typed | count_chars(PhpString) | count_chars(Byte[], int) | [49=>int(1)] | null | throws ValueError | both differ |
| 10 | count_chars | 2 | 1 | int | value | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 11 | count_chars | 2 | 1 | int | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 12 | count_chars | 2 | 1 | float | value | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(2), 46=>int(1)] | null | throws ValueError | both differ |
| 13 | count_chars | 2 | 1 | float | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(2), 46=>int(1)] | null | throws ValueError | both differ |
| 14 | count_chars | 2 | 1 | numeric-string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 15 | count_chars | 2 | 1 | string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [99=>int(1), 98=>int(1), 97=>int(1)] | null | throws ValueError | both differ |
| 16 | count_chars | 2 | 1 | mutable-string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [99=>int(1), 98=>int(1), 97=>int(1)] | null | throws ValueError | both differ |
| 17 | count_chars | 2 | 1 | array | value | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | null | throws TypeError | regression |
| 18 | count_chars | 2 | 1 | array | typed | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws InvalidOperationException | throws TypeError | regression |
| 19 | count_chars | 2 | 1 | object | value | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws Error | throws TypeError | regression |
| 20 | count_chars | 2 | 1 | object | typed | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws InvalidOperationException | throws TypeError | regression |
| 21 | count_chars | 2 | 1 | reference | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 22 | implode | 1 | 1 | null | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws ArgumentException | throws TypeError | both differ |
| 23 | implode | 1 | 1 | bool | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 24 | implode | 1 | 1 | object | value | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 25 | implode | 1 | 1 | object | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 26 | implode | 1 | 1 | reference | value | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 27 | is_callable | 1 | 1 | null | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 28 | is_callable | 1 | 1 | null | typed | throws NotImplementedException | is_callable(IPhpCallable, bool=) (none converts) | throws NotImplementedException | false | false | fixed |
| 29 | is_callable | 1 | 1 | bool | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 30 | is_callable | 1 | 1 | bool | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 31 | is_callable | 1 | 1 | int | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 32 | is_callable | 1 | 1 | int | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 33 | is_callable | 1 | 1 | float | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 34 | is_callable | 1 | 1 | float | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 35 | is_callable | 1 | 1 | numeric-string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | false | false | fixed |
| 36 | is_callable | 1 | 1 | string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | false | false | fixed |
| 37 | is_callable | 1 | 1 | mutable-string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | false | false | fixed |
| 38 | is_callable | 1 | 1 | array | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | false | false | fixed |
| 39 | is_callable | 1 | 1 | object | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 40 | is_callable | 1 | 1 | object | typed | throws NotImplementedException | is_callable(IPhpCallable, bool=) (none converts) | throws NotImplementedException | false | false | fixed |
| 41 | is_callable | 1 | 1 | reference | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 42 | is_callable | 1 | 1 | reference | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) | false | false | false | both match |
| 43 | is_callable | 2 | 1 | null | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 44 | is_callable | 2 | 1 | null | typed | throws NotImplementedException | is_callable(IPhpCallable, bool=) (none converts) | throws NotImplementedException | false | false | fixed |
| 45 | is_callable | 2 | 1 | bool | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 46 | is_callable | 2 | 1 | bool | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 47 | is_callable | 2 | 1 | int | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 48 | is_callable | 2 | 1 | int | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 49 | is_callable | 2 | 1 | float | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 50 | is_callable | 2 | 1 | float | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 51 | is_callable | 2 | 1 | numeric-string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | true | true | fixed |
| 52 | is_callable | 2 | 1 | string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | true | true | fixed |
| 53 | is_callable | 2 | 1 | mutable-string | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | true | true | fixed |
| 54 | is_callable | 2 | 1 | array | value | throws ArgumentException | is_callable(IPhpCallable, bool=) | throws ArgumentException | false | false | fixed |
| 55 | is_callable | 2 | 1 | object | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 56 | is_callable | 2 | 1 | object | typed | throws NotImplementedException | is_callable(IPhpCallable, bool=) (none converts) | throws NotImplementedException | false | false | fixed |
| 57 | is_callable | 2 | 1 | reference | value | throws ArgumentException | is_callable(IPhpCallable, bool=) (none converts) | throws ArgumentException | false | false | fixed |
| 58 | is_callable | 2 | 1 | reference | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) | false | false | false | both match |
| 59 | is_callable | 3 | 1 | null | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 60 | is_callable | 3 | 1 | null | typed | throws NotImplementedException | is_callable(PhpValue, bool, ref string) | throws NotImplementedException | false | throws Error | both differ |
| 61 | is_callable | 3 | 1 | bool | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 62 | is_callable | 3 | 1 | bool | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 63 | is_callable | 3 | 1 | int | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 64 | is_callable | 3 | 1 | int | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 65 | is_callable | 3 | 1 | float | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 66 | is_callable | 3 | 1 | float | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 67 | is_callable | 3 | 1 | numeric-string | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 68 | is_callable | 3 | 1 | numeric-string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 69 | is_callable | 3 | 1 | string | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 70 | is_callable | 3 | 1 | string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 71 | is_callable | 3 | 1 | mutable-string | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 72 | is_callable | 3 | 1 | mutable-string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 73 | is_callable | 3 | 1 | array | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 74 | is_callable | 3 | 1 | array | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | false | throws Error | both differ |
| 75 | is_callable | 3 | 1 | object | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 76 | is_callable | 3 | 1 | object | typed | throws NotImplementedException | is_callable(PhpValue, bool, ref string) | throws NotImplementedException | throws Error | throws Error | fixed |
| 77 | is_callable | 3 | 1 | reference | value | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | throws ArgumentException | throws Error | both differ |
| 78 | is_callable | 3 | 1 | reference | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | false | throws Error | both differ |
| 79 | join | 1 | 1 | null | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws ArgumentException | throws TypeError | both differ |
| 80 | join | 1 | 1 | bool | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 81 | join | 1 | 1 | object | value | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 82 | join | 1 | 1 | object | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 83 | join | 1 | 1 | reference | value | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 84 | max | 1 | 1 | null | value | max(PhpArray) | max(params PhpValue[]) | throws NullReferenceException | null | throws TypeError | both differ |
| 85 | max | 1 | 1 | null | typed | throws NotImplementedException | max(params PhpValue[]) | throws NotImplementedException | null | throws TypeError | both differ |
| 86 | max | 1 | 1 | bool | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | true | throws TypeError | regression |
| 87 | max | 1 | 1 | int | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | int(5) | throws TypeError | regression |
| 88 | max | 1 | 1 | float | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | float(5.5) | throws TypeError | regression |
| 89 | max | 1 | 1 | numeric-string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("5") | throws TypeError | regression |
| 90 | max | 1 | 1 | string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 91 | max | 1 | 1 | mutable-string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 92 | max | 1 | 1 | object | typed | throws NotImplementedException | max(params PhpValue[]) | throws NotImplementedException | object(stdClass) | throws TypeError | both differ |
| 93 | max | 2 | 1 | null | typed | throws NotImplementedException | max(params PhpValue[]) | throws NotImplementedException | int(5) | int(5) | fixed |
| 94 | max | 2 | 1 | bool | value | max(long, long) | max(params PhpValue[]) | int(5) | true | true | fixed |
| 95 | max | 2 | 1 | float | value | max(long, long) | max(params PhpValue[]) | int(5) | float(5.5) | float(5.5) | fixed |
| 96 | max | 2 | 1 | numeric-string | value | max(long, long) | max(params PhpValue[]) | int(5) | string("5") | string("5") | fixed |
| 97 | max | 2 | 1 | string | value | max(long, long) | max(params PhpValue[]) | throws TypeError | int(5) | string("abc") | both differ |
| 98 | max | 2 | 1 | mutable-string | value | max(long, long) | max(params PhpValue[]) | throws TypeError | int(5) | string("abc") | both differ |
| 99 | max | 2 | 1 | object | typed | throws NotImplementedException | max(params PhpValue[]) | throws NotImplementedException | int(5) | int(5) | fixed |
| 100 | max | 2 | 1 | reference | value | max(params PhpValue[]) | max(long, long) | int(5) | int(5) | int(5) | both match |
| 101 | max | 2 | 1 | reference | typed | max(long, long) | max(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 102 | mb_str_split | 1 | 1 | mutable-string | value | mb_str_split(string) | mb_str_split(PhpString, int=, string=) | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | both match |
| 103 | mb_str_split | 1 | 1 | mutable-string | typed | mb_str_split(string) | mb_str_split(PhpString, int=, string=) | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | both match |
| 104 | mb_stripos | 2 | 1 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 105 | mb_stripos | 2 | 1 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 106 | mb_stripos | 2 | 1 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 107 | mb_stripos | 2 | 1 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 108 | mb_stripos | 2 | 1 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 109 | mb_stripos | 2 | 1 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 110 | mb_stripos | 2 | 1 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 111 | mb_stripos | 2 | 1 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 112 | mb_stripos | 2 | 1 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 113 | mb_stripos | 2 | 1 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 114 | mb_stripos | 2 | 1 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 115 | mb_stripos | 2 | 1 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 116 | mb_stripos | 2 | 1 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 117 | mb_stripos | 2 | 1 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 118 | mb_stripos | 2 | 1 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 119 | mb_stripos | 2 | 1 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 120 | mb_stripos | 2 | 1 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 121 | mb_stripos | 2 | 1 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 122 | mb_stripos | 2 | 1 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 123 | mb_stripos | 2 | 1 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 124 | mb_stripos | 2 | 2 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 125 | mb_stripos | 2 | 2 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 126 | mb_stripos | 2 | 2 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 127 | mb_stripos | 2 | 2 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 128 | mb_stripos | 2 | 2 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 129 | mb_stripos | 2 | 2 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 130 | mb_stripos | 2 | 2 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 131 | mb_stripos | 2 | 2 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 132 | mb_stripos | 2 | 2 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 133 | mb_stripos | 2 | 2 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 134 | mb_stripos | 2 | 2 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 135 | mb_stripos | 2 | 2 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 136 | mb_stripos | 2 | 2 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 137 | mb_stripos | 2 | 2 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 138 | mb_stripos | 2 | 2 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 139 | mb_stripos | 2 | 2 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 140 | mb_stripos | 2 | 2 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 141 | mb_stripos | 2 | 2 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 142 | mb_stripos | 2 | 2 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 143 | mb_stripos | 2 | 2 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 144 | mb_stripos | 3 | 1 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 145 | mb_stripos | 3 | 1 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 146 | mb_stripos | 3 | 1 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 147 | mb_stripos | 3 | 1 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 148 | mb_stripos | 3 | 1 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 149 | mb_stripos | 3 | 1 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 150 | mb_stripos | 3 | 1 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 151 | mb_stripos | 3 | 1 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 152 | mb_stripos | 3 | 1 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 153 | mb_stripos | 3 | 1 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 154 | mb_stripos | 3 | 1 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 155 | mb_stripos | 3 | 1 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 156 | mb_stripos | 3 | 1 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 157 | mb_stripos | 3 | 1 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 158 | mb_stripos | 3 | 1 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 159 | mb_stripos | 3 | 1 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 160 | mb_stripos | 3 | 1 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 161 | mb_stripos | 3 | 1 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 162 | mb_stripos | 3 | 1 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 163 | mb_stripos | 3 | 1 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 164 | mb_stripos | 3 | 2 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 165 | mb_stripos | 3 | 2 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 166 | mb_stripos | 3 | 2 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 167 | mb_stripos | 3 | 2 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 168 | mb_stripos | 3 | 2 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 169 | mb_stripos | 3 | 2 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 170 | mb_stripos | 3 | 2 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 171 | mb_stripos | 3 | 2 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 172 | mb_stripos | 3 | 2 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 173 | mb_stripos | 3 | 2 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 174 | mb_stripos | 3 | 2 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 175 | mb_stripos | 3 | 2 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 176 | mb_stripos | 3 | 2 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 177 | mb_stripos | 3 | 2 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 178 | mb_stripos | 3 | 2 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 179 | mb_stripos | 3 | 2 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 180 | mb_stripos | 3 | 2 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 181 | mb_stripos | 3 | 2 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 182 | mb_stripos | 3 | 2 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 183 | mb_stripos | 3 | 2 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 184 | mb_strpos | 2 | 1 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 185 | mb_strpos | 2 | 1 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 186 | mb_strpos | 2 | 1 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 187 | mb_strpos | 2 | 1 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 188 | mb_strpos | 2 | 1 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 189 | mb_strpos | 2 | 1 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 190 | mb_strpos | 2 | 1 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 191 | mb_strpos | 2 | 1 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 192 | mb_strpos | 2 | 1 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 193 | mb_strpos | 2 | 1 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 194 | mb_strpos | 2 | 1 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 195 | mb_strpos | 2 | 1 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 196 | mb_strpos | 2 | 1 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 197 | mb_strpos | 2 | 1 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 198 | mb_strpos | 2 | 1 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 199 | mb_strpos | 2 | 1 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 200 | mb_strpos | 2 | 1 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 201 | mb_strpos | 2 | 1 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 202 | mb_strpos | 2 | 1 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 203 | mb_strpos | 2 | 1 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 204 | mb_strpos | 2 | 2 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 205 | mb_strpos | 2 | 2 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 206 | mb_strpos | 2 | 2 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 207 | mb_strpos | 2 | 2 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 208 | mb_strpos | 2 | 2 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 209 | mb_strpos | 2 | 2 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 210 | mb_strpos | 2 | 2 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 211 | mb_strpos | 2 | 2 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 212 | mb_strpos | 2 | 2 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 213 | mb_strpos | 2 | 2 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 214 | mb_strpos | 2 | 2 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 215 | mb_strpos | 2 | 2 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 216 | mb_strpos | 2 | 2 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 217 | mb_strpos | 2 | 2 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 218 | mb_strpos | 2 | 2 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 219 | mb_strpos | 2 | 2 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 220 | mb_strpos | 2 | 2 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 221 | mb_strpos | 2 | 2 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 222 | mb_strpos | 2 | 2 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 223 | mb_strpos | 2 | 2 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 224 | mb_strpos | 3 | 1 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 225 | mb_strpos | 3 | 1 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 226 | mb_strpos | 3 | 1 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 227 | mb_strpos | 3 | 1 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 228 | mb_strpos | 3 | 1 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 229 | mb_strpos | 3 | 1 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 230 | mb_strpos | 3 | 1 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 231 | mb_strpos | 3 | 1 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 232 | mb_strpos | 3 | 1 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 233 | mb_strpos | 3 | 1 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 234 | mb_strpos | 3 | 1 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 235 | mb_strpos | 3 | 1 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 236 | mb_strpos | 3 | 1 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 237 | mb_strpos | 3 | 1 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 238 | mb_strpos | 3 | 1 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 239 | mb_strpos | 3 | 1 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 240 | mb_strpos | 3 | 1 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 241 | mb_strpos | 3 | 1 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 242 | mb_strpos | 3 | 1 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 243 | mb_strpos | 3 | 1 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 244 | mb_strpos | 3 | 2 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 245 | mb_strpos | 3 | 2 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 246 | mb_strpos | 3 | 2 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 247 | mb_strpos | 3 | 2 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 248 | mb_strpos | 3 | 2 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 249 | mb_strpos | 3 | 2 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 250 | mb_strpos | 3 | 2 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 251 | mb_strpos | 3 | 2 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 252 | mb_strpos | 3 | 2 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 253 | mb_strpos | 3 | 2 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 254 | mb_strpos | 3 | 2 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 255 | mb_strpos | 3 | 2 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 256 | mb_strpos | 3 | 2 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 257 | mb_strpos | 3 | 2 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 258 | mb_strpos | 3 | 2 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 259 | mb_strpos | 3 | 2 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 260 | mb_strpos | 3 | 2 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 261 | mb_strpos | 3 | 2 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 262 | mb_strpos | 3 | 2 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 263 | mb_strpos | 3 | 2 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 264 | min | 1 | 1 | null | value | min(PhpArray) | min(params PhpValue[]) | throws NullReferenceException | null | throws TypeError | both differ |
| 265 | min | 1 | 1 | null | typed | throws NotImplementedException | min(params PhpValue[]) | throws NotImplementedException | null | throws TypeError | both differ |
| 266 | min | 1 | 1 | bool | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | true | throws TypeError | regression |
| 267 | min | 1 | 1 | int | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | int(5) | throws TypeError | regression |
| 268 | min | 1 | 1 | float | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | float(5.5) | throws TypeError | regression |
| 269 | min | 1 | 1 | numeric-string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("5") | throws TypeError | regression |
| 270 | min | 1 | 1 | string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 271 | min | 1 | 1 | mutable-string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 272 | min | 1 | 1 | object | typed | throws NotImplementedException | min(params PhpValue[]) | throws NotImplementedException | object(stdClass) | throws TypeError | both differ |
| 273 | min | 2 | 1 | null | typed | throws NotImplementedException | min(params PhpValue[]) | throws NotImplementedException | null | null | fixed |
| 274 | min | 2 | 1 | bool | value | min(long, long) | min(params PhpValue[]) | int(1) | true | int(5) | both differ |
| 275 | min | 2 | 1 | float | value | min(long, long) | min(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 276 | min | 2 | 1 | numeric-string | value | min(long, long) | min(params PhpValue[]) | int(5) | string("5") | int(5) | regression |
| 277 | min | 2 | 1 | string | value | min(long, long) | min(params PhpValue[]) | throws TypeError | string("abc") | int(5) | both differ |
| 278 | min | 2 | 1 | mutable-string | value | min(long, long) | min(params PhpValue[]) | throws TypeError | string("abc") | int(5) | both differ |
| 279 | min | 2 | 1 | object | typed | throws NotImplementedException | min(params PhpValue[]) | throws NotImplementedException | object(stdClass) | object(stdClass) | fixed |
| 280 | min | 2 | 1 | reference | value | min(params PhpValue[]) | min(long, long) | int(5) | int(5) | int(5) | both match |
| 281 | min | 2 | 1 | reference | typed | min(long, long) | min(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 282 | range | 2 | 1 | null | typed | throws NotImplementedException | range(PhpValue, PhpValue) | throws NotImplementedException | throws AssertFailedException | [0=>int(0)] | both differ |
| 283 | range | 2 | 1 | object | typed | throws NotImplementedException | range(PhpValue, PhpValue) | throws NotImplementedException | throws Error | throws TypeError | both differ |
| 284 | range | 2 | 2 | null | typed | throws NotImplementedException | range(PhpValue, PhpValue) | throws NotImplementedException | throws AssertFailedException | [0=>int(0)] | both differ |
| 285 | range | 2 | 2 | object | typed | throws NotImplementedException | range(PhpValue, PhpValue) | throws NotImplementedException | throws Error | throws TypeError | both differ |
| 286 | range | 3 | 1 | null | typed | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | throws AssertFailedException | throws ValueError | both differ |
| 287 | range | 3 | 1 | object | typed | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | throws Error | throws TypeError | both differ |
| 288 | range | 3 | 2 | null | typed | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | throws AssertFailedException | throws ValueError | both differ |
| 289 | range | 3 | 2 | object | typed | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | throws Error | throws TypeError | both differ |
| 290 | session_set_cookie_params | 1 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int) | true | throws NullReferenceException | false | both differ |
| 291 | session_set_cookie_params | 1 | 1 | null | typed | throws NotImplementedException | session_set_cookie_params(int) | throws NotImplementedException | throws NullReferenceException | false | both differ |
| 292 | session_set_cookie_params | 1 | 1 | object | typed | throws NotImplementedException | session_set_cookie_params(PhpArray) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 293 | session_set_cookie_params | 1 | 1 | reference | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int) | throws TypeError | throws NullReferenceException | false | both differ |
| 294 | session_set_cookie_params | 1 | 1 | reference | typed | session_set_cookie_params(int) | session_set_cookie_params(PhpArray) | throws NullReferenceException | throws TypeError | false | both differ |
| 295 | session_set_cookie_params | 2 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string) | true | throws NullReferenceException | false | both differ |
| 296 | session_set_cookie_params | 2 | 1 | null | typed | throws NotImplementedException | session_set_cookie_params(int, string) | throws NotImplementedException | throws NullReferenceException | false | both differ |
| 297 | session_set_cookie_params | 2 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string) (none converts) | true | throws TypeError | false | both differ |
| 298 | session_set_cookie_params | 2 | 1 | object | typed | throws NotImplementedException | session_set_cookie_params(int, string) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 299 | session_set_cookie_params | 3 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string) | true | throws NullReferenceException | false | both differ |
| 300 | session_set_cookie_params | 3 | 1 | null | typed | throws NotImplementedException | session_set_cookie_params(int, string, string) | throws NotImplementedException | throws NullReferenceException | false | both differ |
| 301 | session_set_cookie_params | 3 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string) (none converts) | true | throws TypeError | false | both differ |
| 302 | session_set_cookie_params | 3 | 1 | object | typed | throws NotImplementedException | session_set_cookie_params(int, string, string) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 303 | session_set_cookie_params | 5 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string, bool=, bool=) | true | throws NullReferenceException | false | both differ |
| 304 | session_set_cookie_params | 5 | 1 | null | typed | throws NotImplementedException | session_set_cookie_params(int, string, string, bool=, bool=) | throws NotImplementedException | throws NullReferenceException | false | both differ |
| 305 | session_set_cookie_params | 5 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string, bool=, bool=) (none ... | true | throws TypeError | false | both differ |
| 306 | session_set_cookie_params | 5 | 1 | object | typed | throws NotImplementedException | session_set_cookie_params(int, string, string, bool=, bool=) (none ... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 307 | session_set_save_handler | 1 | 1 | null | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws ArgumentNullException | throws TypeError | both differ |
| 308 | session_set_save_handler | 1 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 309 | session_set_save_handler | 1 | 1 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 310 | session_set_save_handler | 1 | 1 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 311 | session_set_save_handler | 1 | 1 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 312 | session_set_save_handler | 1 | 1 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 313 | session_set_save_handler | 1 | 1 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 314 | session_set_save_handler | 1 | 1 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 315 | session_set_save_handler | 1 | 1 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 316 | session_set_save_handler | 1 | 1 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 317 | session_set_save_handler | 1 | 1 | array | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 318 | session_set_save_handler | 1 | 1 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 319 | session_set_save_handler | 1 | 1 | object | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 320 | session_set_save_handler | 2 | 1 | null | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws ArgumentNullException | throws TypeError | both differ |
| 321 | session_set_save_handler | 2 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 322 | session_set_save_handler | 2 | 1 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 323 | session_set_save_handler | 2 | 1 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 324 | session_set_save_handler | 2 | 1 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 325 | session_set_save_handler | 2 | 1 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 326 | session_set_save_handler | 2 | 1 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 327 | session_set_save_handler | 2 | 1 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 328 | session_set_save_handler | 2 | 1 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 329 | session_set_save_handler | 2 | 1 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 330 | session_set_save_handler | 2 | 1 | array | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 331 | session_set_save_handler | 2 | 1 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 332 | session_set_save_handler | 2 | 1 | object | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 333 | session_set_save_handler | 2 | 2 | null | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 334 | session_set_save_handler | 2 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 335 | session_set_save_handler | 2 | 2 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 336 | session_set_save_handler | 2 | 2 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 337 | session_set_save_handler | 2 | 2 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 338 | session_set_save_handler | 2 | 2 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 339 | session_set_save_handler | 2 | 2 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 340 | session_set_save_handler | 2 | 2 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 341 | session_set_save_handler | 2 | 2 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 342 | session_set_save_handler | 2 | 2 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 343 | session_set_save_handler | 2 | 2 | array | value | throws TypeError | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws TypeError | throws TypeError | throws TypeError | both match |
| 344 | session_set_save_handler | 2 | 2 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 345 | session_set_save_handler | 2 | 2 | object | value | throws TypeError | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws TypeError | throws TypeError | throws TypeError | both match |
| 346 | session_set_save_handler | 2 | 2 | object | typed | throws NotImplementedException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 347 | session_set_save_handler | 2 | 2 | reference | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 348 | session_set_save_handler | 6 | 1 | null | value | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 349 | session_set_save_handler | 6 | 1 | null | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 350 | session_set_save_handler | 6 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 351 | session_set_save_handler | 6 | 1 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 352 | session_set_save_handler | 6 | 1 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 353 | session_set_save_handler | 6 | 1 | object | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 354 | session_set_save_handler | 6 | 2 | null | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 355 | session_set_save_handler | 6 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 356 | session_set_save_handler | 6 | 2 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 357 | session_set_save_handler | 6 | 2 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 358 | session_set_save_handler | 6 | 2 | array | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 359 | session_set_save_handler | 6 | 2 | object | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 360 | session_set_save_handler | 6 | 2 | object | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 361 | session_set_save_handler | 9 | 1 | null | value | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 362 | session_set_save_handler | 9 | 1 | null | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 363 | session_set_save_handler | 9 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 364 | session_set_save_handler | 9 | 1 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 365 | session_set_save_handler | 9 | 1 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 366 | session_set_save_handler | 9 | 1 | object | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 367 | session_set_save_handler | 9 | 2 | null | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 368 | session_set_save_handler | 9 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 369 | session_set_save_handler | 9 | 2 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 370 | session_set_save_handler | 9 | 2 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 371 | session_set_save_handler | 9 | 2 | array | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 372 | session_set_save_handler | 9 | 2 | object | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 373 | session_set_save_handler | 9 | 2 | object | typed | throws NotImplementedException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws NotImplementedException | false | throws TypeError | both differ |
| 374 | setcookie | 3 | 3 | null | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 375 | setcookie | 3 | 3 | null | typed | throws NotImplementedException | setcookie(string, string, int, string=, string=, bool=, bool=) | throws NotImplementedException | false | false | fixed |
| 376 | setcookie | 3 | 3 | bool | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 377 | setcookie | 3 | 3 | int | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 378 | setcookie | 3 | 3 | int | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 379 | setcookie | 3 | 3 | float | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 380 | setcookie | 3 | 3 | float | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 381 | setcookie | 3 | 3 | numeric-string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 382 | setcookie | 3 | 3 | numeric-string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 383 | setcookie | 3 | 3 | string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 384 | setcookie | 3 | 3 | string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 385 | setcookie | 3 | 3 | mutable-string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 386 | setcookie | 3 | 3 | mutable-string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 387 | setcookie | 3 | 3 | object | value | setcookie(string, string=) | setcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 388 | setcookie | 3 | 3 | object | typed | throws NotImplementedException | setcookie(string, string, PhpArray) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 389 | setcookie | 3 | 3 | reference | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 390 | setcookie | 7 | 3 | null | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 391 | setcookie | 7 | 3 | null | typed | throws NotImplementedException | setcookie(string, string, int, string=, string=, bool=, bool=) | throws NotImplementedException | false | false | fixed |
| 392 | setcookie | 7 | 3 | array | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | false | throws TypeError | throws ArgumentCountError | both differ |
| 393 | setcookie | 7 | 3 | object | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | false | throws TypeError | throws TypeError | fixed |
| 394 | setcookie | 7 | 3 | object | typed | throws NotImplementedException | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 395 | setcookie | 7 | 3 | reference | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 396 | setrawcookie | 3 | 3 | null | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 397 | setrawcookie | 3 | 3 | null | typed | throws NotImplementedException | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws NotImplementedException | false | false | fixed |
| 398 | setrawcookie | 3 | 3 | bool | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 399 | setrawcookie | 3 | 3 | int | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 400 | setrawcookie | 3 | 3 | int | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 401 | setrawcookie | 3 | 3 | float | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 402 | setrawcookie | 3 | 3 | float | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 403 | setrawcookie | 3 | 3 | numeric-string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 404 | setrawcookie | 3 | 3 | numeric-string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 405 | setrawcookie | 3 | 3 | string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 406 | setrawcookie | 3 | 3 | string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 407 | setrawcookie | 3 | 3 | mutable-string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 408 | setrawcookie | 3 | 3 | mutable-string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 409 | setrawcookie | 3 | 3 | object | value | setrawcookie(string, string=) | setrawcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 410 | setrawcookie | 3 | 3 | object | typed | throws NotImplementedException | setrawcookie(string, string, PhpArray) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 411 | setrawcookie | 3 | 3 | reference | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 412 | setrawcookie | 7 | 3 | null | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 413 | setrawcookie | 7 | 3 | null | typed | throws NotImplementedException | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws NotImplementedException | false | false | fixed |
| 414 | setrawcookie | 7 | 3 | array | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | false | throws TypeError | throws ArgumentCountError | both differ |
| 415 | setrawcookie | 7 | 3 | object | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | false | throws TypeError | throws TypeError | fixed |
| 416 | setrawcookie | 7 | 3 | object | typed | throws NotImplementedException | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 417 | setrawcookie | 7 | 3 | reference | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 418 | stream_context_set_option | 2 | 2 | null | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | false | false | throws TypeError | both differ |
| 419 | stream_context_set_option | 2 | 2 | bool | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 420 | stream_context_set_option | 2 | 2 | object | value | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 421 | stream_context_set_option | 2 | 2 | object | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 422 | stream_context_set_option | 4 | 2 | null | value | stream_context_set_option(PhpResource, PhpArray) | stream_context_set_option(PhpResource, string, string, PhpValue) (n... | false | false | throws TypeError | both differ |
| 423 | stream_is_local | 1 | 1 | null | value | stream_is_local(PhpStream) | stream_is_local(string) | throws NullReferenceException | throws NullReferenceException | true | both differ |
| 424 | stream_is_local | 1 | 1 | array | value | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | true | both differ |
| 425 | stream_is_local | 1 | 1 | array | typed | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | true | both differ |
| 426 | stream_is_local | 1 | 1 | object | value | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | throws Error | both differ |
| 427 | stream_is_local | 1 | 1 | object | typed | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | throws Error | both differ |
| 428 | stream_is_local | 1 | 1 | reference | value | stream_is_local(PhpStream) | stream_is_local(string) | throws TypeError | true | true | fixed |
| 429 | strip_tags | 2 | 2 | null | value | strip_tags(string, PhpArray) | strip_tags(string, string=) | string("x") | string("x") | string("x") | both match |
| 430 | strip_tags | 2 | 2 | array | value | throws TypeError | strip_tags(string, PhpArray) | throws TypeError | string("x") | string("x") | fixed |
| 431 | strip_tags | 2 | 2 | object | value | throws TypeError | strip_tags(string, string=) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 432 | strtr | 2 | 2 | null | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | string("") | throws ArgumentException | throws TypeError | both differ |
| 433 | strtr | 2 | 2 | bool | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 434 | strtr | 2 | 2 | object | value | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 435 | strtr | 2 | 2 | object | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 436 | strtr | 3 | 2 | null | value | strtr(string, PhpArray) | strtr(string, string, string) | throws ArgumentException | string("") | string("x") | both differ |
| 437 | substr_replace | 3 | 1 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x") | throws NullReferenceException | string("x") | regression |
| 438 | substr_replace | 3 | 1 | mutable-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("abcx") | string("abcx") | string("abcx") | both match |
| 439 | substr_replace | 3 | 1 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("abcx") | string("abcx") | string("abcx") | both match |
| 440 | substr_replace | 3 | 1 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("5x") | string("5x") | string("5x") | both match |
| 441 | substr_replace | 3 | 2 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x") | string("x") | string("x") | both match |
| 442 | substr_replace | 3 | 2 | mutable-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("xabc") | string("xabc") | string("xabc") | both match |
| 443 | substr_replace | 3 | 2 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("xabc") | string("xabc") | string("xabc") | both match |
| 444 | substr_replace | 3 | 2 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x5") | string("x5") | string("x5") | both match |
| 445 | substr_replace | 3 | 3 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("xx") | string("x") | string("x") | fixed |
| 446 | substr_replace | 3 | 3 | null | typed | throws NotImplementedException | substr_replace(string, string, int, int=) | throws NotImplementedException | string("x") | string("x") | fixed |
| 447 | substr_replace | 3 | 3 | array | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) (none converts) | string("xx") | throws TypeError | throws TypeError | fixed |
| 448 | substr_replace | 3 | 3 | object | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) (none converts) | string("xx") | throws TypeError | throws TypeError | fixed |
| 449 | substr_replace | 3 | 3 | object | typed | throws NotImplementedException | substr_replace(string, string, int, int=) (none converts) | throws NotImplementedException | throws TypeError | throws TypeError | fixed |
| 450 | substr_replace | 3 | 3 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("xx") | string("xx") | string("xx") | both match |
| 451 | substr_replace | 4 | 1 | numeric-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("5x") | string("5x") | string("5x") | both match |
| 452 | substr_replace | 4 | 1 | numeric-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("5x") | string("5x") | string("5x") | both match |
| 453 | substr_replace | 4 | 1 | string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 454 | substr_replace | 4 | 1 | string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 455 | substr_replace | 4 | 1 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 456 | substr_replace | 4 | 2 | numeric-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("x5") | string("x5") | string("x5") | both match |
| 457 | substr_replace | 4 | 2 | numeric-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("x5") | string("x5") | string("x5") | both match |
| 458 | substr_replace | 4 | 2 | string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 459 | substr_replace | 4 | 2 | string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 460 | substr_replace | 4 | 2 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 461 | substr_replace | 4 | 3 | null | typed | throws NotImplementedException | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws NotImplementedException | string("x") | string("x") | fixed |
| 462 | substr_replace | 4 | 3 | int | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 463 | substr_replace | 4 | 3 | int | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 464 | substr_replace | 4 | 3 | object | typed | throws NotImplementedException | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws NotImplementedException | string("xx") | throws TypeError | both differ |
| 465 | substr_replace | 4 | 3 | reference | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 466 | substr_replace | 4 | 4 | null | typed | throws NotImplementedException | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws NotImplementedException | string("xx") | string("xx") | fixed |
| 467 | substr_replace | 4 | 4 | int | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 468 | substr_replace | 4 | 4 | int | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 469 | substr_replace | 4 | 4 | string | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 470 | substr_replace | 4 | 4 | mutable-string | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 471 | substr_replace | 4 | 4 | array | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 472 | substr_replace | 4 | 4 | object | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 473 | substr_replace | 4 | 4 | object | typed | throws NotImplementedException | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws NotImplementedException | string("xx") | throws TypeError | both differ |
| 474 | substr_replace | 4 | 4 | reference | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 475 | DatePeriod::__construct | 3 | 3 | null | value | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 476 | DatePeriod::__construct | 3 | 3 | null | typed | throws NotImplementedException | __construct(DateTimeInterface, DateInterval, int, int=) | (not run) | (not run) |  | not run |
| 477 | DatePeriod::__construct | 3 | 3 | array | value | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int... | (not run) | (not run) |  | not run |
| 478 | DatePeriod::__construct | 3 | 3 | array | typed | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | (not run) | (not run) |  | not run |
| 479 | DatePeriod::__construct | 3 | 3 | object | typed | throws NotImplementedException | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 480 | DatePeriod::__construct | 4 | 3 | null | value | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 481 | DatePeriod::__construct | 4 | 3 | null | typed | throws NotImplementedException | __construct(DateTimeInterface, DateInterval, int, int=) | (not run) | (not run) |  | not run |
| 482 | DatePeriod::__construct | 4 | 3 | array | value | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int... | (not run) | (not run) |  | not run |
| 483 | DatePeriod::__construct | 4 | 3 | array | typed | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | (not run) | (not run) |  | not run |
| 484 | DatePeriod::__construct | 4 | 3 | object | typed | throws NotImplementedException | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 485 | ReflectionMethod::__construct | 1 | 1 | null | value | __construct(PhpValue, string) | __construct(string) | (not run) | (not run) |  | not run |
| 486 | ReflectionMethod::__construct | 1 | 1 | reference | value | __construct(PhpValue, string) | __construct(string) | (not run) | (not run) |  | not run |
| 487 | ReflectionProperty::setValue | 2 | 1 | bool | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 488 | ReflectionProperty::setValue | 2 | 1 | bool | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 489 | ReflectionProperty::setValue | 2 | 1 | int | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 490 | ReflectionProperty::setValue | 2 | 1 | int | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 491 | ReflectionProperty::setValue | 2 | 1 | float | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 492 | ReflectionProperty::setValue | 2 | 1 | float | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 493 | ReflectionProperty::setValue | 2 | 1 | numeric-string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 494 | ReflectionProperty::setValue | 2 | 1 | string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 495 | ReflectionProperty::setValue | 2 | 1 | mutable-string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 496 | ReflectionProperty::setValue | 2 | 1 | array | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 497 | ReflectionProperty::setValue | 2 | 1 | array | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 498 | ReflectionProperty::setValue | 2 | 1 | reference | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 499 | ReflectionProperty::setValue | 2 | 1 | reference | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 500 | CachingIterator::__construct | 1 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 501 | CachingIterator::__construct | 1 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 502 | CachingIterator::__construct | 1 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 503 | CachingIterator::__construct | 1 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 504 | CachingIterator::__construct | 1 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 505 | CachingIterator::__construct | 1 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 506 | CachingIterator::__construct | 1 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 507 | CachingIterator::__construct | 2 | 1 | null | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 508 | CachingIterator::__construct | 2 | 1 | bool | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 509 | CachingIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 510 | CachingIterator::__construct | 2 | 1 | int | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 511 | CachingIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 512 | CachingIterator::__construct | 2 | 1 | float | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 513 | CachingIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 514 | CachingIterator::__construct | 2 | 1 | numeric-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 515 | CachingIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 516 | CachingIterator::__construct | 2 | 1 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 517 | CachingIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 518 | CachingIterator::__construct | 2 | 1 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 519 | CachingIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 520 | CachingIterator::__construct | 2 | 1 | array | value | throws TypeError | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 521 | CachingIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 522 | CachingIterator::__construct | 2 | 1 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 523 | CachingIterator::__construct | 2 | 1 | reference | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 524 | CachingIterator::__construct | 2 | 2 | null | typed | throws NotImplementedException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 525 | CachingIterator::__construct | 2 | 2 | int | value | __construct(Iterator, int=) | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 526 | CachingIterator::__construct | 2 | 2 | int | typed | __construct(Iterator, int=) | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 527 | CachingIterator::__construct | 2 | 2 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 528 | CachingIterator::__construct | 2 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 529 | CachingIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 530 | CachingIterator::__construct | 2 | 2 | array | typed | __construct(Iterator, int=) | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 531 | CachingIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 532 | CachingIterator::__construct | 2 | 2 | object | typed | throws NotImplementedException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 533 | CachingIterator::__construct | 2 | 2 | reference | typed | __construct(Iterator, int=) | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 534 | CallbackFilterIterator::__construct | 2 | 2 | null | typed | throws NotImplementedException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 535 | CallbackFilterIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, IPhpCallable) (none converts) | (not run) | (not run) |  | not run |
| 536 | CallbackFilterIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 537 | CallbackFilterIterator::__construct | 2 | 2 | object | typed | throws NotImplementedException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 538 | LimitIterator::__construct | 2 | 2 | null | typed | throws NotImplementedException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 539 | LimitIterator::__construct | 2 | 2 | int | typed | __construct(Traversable, string=) | __construct(Traversable, long=, long=) | (not run) | (not run) |  | not run |
| 540 | LimitIterator::__construct | 2 | 2 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 541 | LimitIterator::__construct | 2 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 542 | LimitIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 543 | LimitIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 544 | LimitIterator::__construct | 2 | 2 | object | typed | throws NotImplementedException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 545 | LimitIterator::__construct | 3 | 2 | null | typed | throws NotImplementedException | __construct(Traversable, long=, long=) | (not run) | (not run) |  | not run |
| 546 | LimitIterator::__construct | 3 | 2 | string | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 547 | LimitIterator::__construct | 3 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 548 | LimitIterator::__construct | 3 | 2 | array | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 549 | LimitIterator::__construct | 3 | 2 | object | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 550 | LimitIterator::__construct | 3 | 2 | object | typed | throws NotImplementedException | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 551 | RecursiveRegexIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 552 | RecursiveRegexIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 553 | RecursiveRegexIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 554 | RecursiveRegexIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 555 | RecursiveRegexIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 556 | RecursiveRegexIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 557 | RecursiveRegexIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) | (not run) | (not run) |  | not run |
| 558 | RecursiveRegexIterator::__construct | 5 | 1 | bool | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 559 | RecursiveRegexIterator::__construct | 5 | 1 | int | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 560 | RecursiveRegexIterator::__construct | 5 | 1 | float | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 561 | RecursiveRegexIterator::__construct | 5 | 1 | numeric-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 562 | RecursiveRegexIterator::__construct | 5 | 1 | string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 563 | RecursiveRegexIterator::__construct | 5 | 1 | mutable-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 564 | RecursiveRegexIterator::__construct | 5 | 1 | array | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) | (not run) | (not run) |  | not run |
| 565 | RegexIterator::__construct | 1 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 566 | RegexIterator::__construct | 1 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 567 | RegexIterator::__construct | 1 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 568 | RegexIterator::__construct | 1 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 569 | RegexIterator::__construct | 1 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 570 | RegexIterator::__construct | 1 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 571 | RegexIterator::__construct | 1 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 572 | RegexIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 573 | RegexIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 574 | RegexIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 575 | RegexIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 576 | RegexIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 577 | RegexIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 578 | RegexIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 579 | RegexIterator::__construct | 5 | 1 | bool | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 580 | RegexIterator::__construct | 5 | 1 | int | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 581 | RegexIterator::__construct | 5 | 1 | float | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 582 | RegexIterator::__construct | 5 | 1 | numeric-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 583 | RegexIterator::__construct | 5 | 1 | string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 584 | RegexIterator::__construct | 5 | 1 | mutable-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 585 | RegexIterator::__construct | 5 | 1 | array | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) | (not run) | (not run) |  | not run |
| 586 | ZipArchive::addFromString | 2 | 2 | null | value | addFromString(string, Byte[]) | addFromString(string, string) | (not run) | (not run) |  | not run |
| 587 | ZipArchive::addFromString | 2 | 2 | mutable-string | typed | addFromString(string, string) | addFromString(string, Byte[]) | (not run) | (not run) |  | not run |
| 588 | ZipArchive::addFromString | 2 | 2 | reference | value | addFromString(string, Byte[]) | addFromString(string, string) | (not run) | (not run) |  | not run |
