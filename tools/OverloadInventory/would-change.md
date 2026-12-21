Changed calls: 523. fixed 117, regression 28, both match 113, both differ 159, not run 106.

| Routine | fixed | regression | both match | both differ | not run |
|---|---:|---:|---:|---:|---:|
| abs | 0 | 0 | 4 | 0 | 0 |
| count_chars | 0 | 5 | 0 | 10 | 0 |
| implode | 5 | 0 | 0 | 0 | 0 |
| is_callable | 5 | 0 | 20 | 9 | 0 |
| join | 5 | 0 | 0 | 0 | 0 |
| max | 3 | 7 | 2 | 2 | 0 |
| mb_str_split | 0 | 0 | 2 | 0 | 0 |
| mb_stripos | 16 | 0 | 14 | 50 | 0 |
| mb_strpos | 16 | 0 | 14 | 50 | 0 |
| min | 0 | 8 | 3 | 3 | 0 |
| session_set_cookie_params | 0 | 0 | 1 | 9 | 0 |
| session_set_save_handler | 35 | 4 | 2 | 16 | 0 |
| setcookie | 11 | 0 | 10 | 1 | 0 |
| setrawcookie | 11 | 0 | 10 | 1 | 0 |
| stream_context_set_option | 1 | 0 | 2 | 2 | 0 |
| stream_is_local | 1 | 0 | 0 | 5 | 0 |
| strip_tags | 1 | 0 | 2 | 0 | 0 |
| strtr | 2 | 0 | 2 | 1 | 0 |
| substr_replace | 5 | 4 | 25 | 0 | 0 |
| DatePeriod::__construct | 0 | 0 | 0 | 0 | 8 |
| ReflectionMethod::__construct | 0 | 0 | 0 | 0 | 2 |
| ReflectionProperty::setValue | 0 | 0 | 0 | 0 | 13 |
| CachingIterator::__construct | 0 | 0 | 0 | 0 | 32 |
| CallbackFilterIterator::__construct | 0 | 0 | 0 | 0 | 2 |
| LimitIterator::__construct | 0 | 0 | 0 | 0 | 11 |
| RecursiveRegexIterator::__construct | 0 | 0 | 0 | 0 | 14 |
| RegexIterator::__construct | 0 | 0 | 0 | 0 | 21 |
| ZipArchive::addFromString | 0 | 0 | 0 | 0 | 3 |

| # | Routine | Args | Pos | Kind | Path | Today | Proposed | Result today | Result proposed | PHP 8.4 | Class |
|---:|---|---:|---:|---|---|---|---|---|---|---|---|
| 1 | abs | 1 | 1 | int | value | abs(PhpNumber) | abs(long) | int(5) | int(5) | int(5) | both match |
| 2 | abs | 1 | 1 | float | value | abs(PhpNumber) | abs(double) | float(5.5) | float(5.5) | float(5.5) | both match |
| 3 | abs | 1 | 1 | array | typed | abs(long) | abs(PhpNumber) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 4 | abs | 1 | 1 | reference | value | abs(PhpNumber) | abs(long) | int(5) | int(5) | int(5) | both match |
| 5 | count_chars | 1 | 1 | null | value | count_chars(Byte[], int) | count_chars(PhpString) | [0=>int(0), 1=>int(0), 2=>int(0), 3=>int(0), 4=>int(0), 5=>int(0), ... | [] | [0=>int(0), 1=>int(0), 2=>int(0), 3=>int(0), 4=>int(0), 5=>int(0), ... | regression |
| 6 | count_chars | 2 | 1 | bool | value | count_chars(PhpString) | count_chars(Byte[], int) | [49=>int(1)] | null | throws ValueError | both differ |
| 7 | count_chars | 2 | 1 | bool | typed | count_chars(PhpString) | count_chars(Byte[], int) | [49=>int(1)] | null | throws ValueError | both differ |
| 8 | count_chars | 2 | 1 | int | value | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 9 | count_chars | 2 | 1 | int | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 10 | count_chars | 2 | 1 | float | value | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(2), 46=>int(1)] | null | throws ValueError | both differ |
| 11 | count_chars | 2 | 1 | float | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(2), 46=>int(1)] | null | throws ValueError | both differ |
| 12 | count_chars | 2 | 1 | numeric-string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 13 | count_chars | 2 | 1 | string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [99=>int(1), 98=>int(1), 97=>int(1)] | null | throws ValueError | both differ |
| 14 | count_chars | 2 | 1 | mutable-string | typed | count_chars(PhpString) | count_chars(Byte[], int) | [99=>int(1), 98=>int(1), 97=>int(1)] | null | throws ValueError | both differ |
| 15 | count_chars | 2 | 1 | array | value | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | null | throws TypeError | regression |
| 16 | count_chars | 2 | 1 | array | typed | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws InvalidOperationException | throws TypeError | regression |
| 17 | count_chars | 2 | 1 | object | value | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws Error | throws TypeError | regression |
| 18 | count_chars | 2 | 1 | object | typed | count_chars(PhpString) | count_chars(Byte[], int) (none converts) | throws TypeError | throws InvalidOperationException | throws TypeError | regression |
| 19 | count_chars | 2 | 1 | reference | typed | count_chars(PhpString) | count_chars(Byte[], int) | [53=>int(1)] | null | throws ValueError | both differ |
| 20 | implode | 1 | 1 | null | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 21 | implode | 1 | 1 | bool | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 22 | implode | 1 | 1 | object | value | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 23 | implode | 1 | 1 | object | typed | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 24 | implode | 1 | 1 | reference | value | implode(PhpValue, PhpValue) | implode(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 25 | is_callable | 1 | 1 | null | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 26 | is_callable | 1 | 1 | null | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 27 | is_callable | 1 | 1 | bool | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 28 | is_callable | 1 | 1 | bool | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 29 | is_callable | 1 | 1 | int | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 30 | is_callable | 1 | 1 | int | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 31 | is_callable | 1 | 1 | float | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 32 | is_callable | 1 | 1 | float | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 33 | is_callable | 1 | 1 | object | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | throws Error | false | false | fixed |
| 34 | is_callable | 1 | 1 | object | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | throws Error | false | false | fixed |
| 35 | is_callable | 1 | 1 | reference | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 36 | is_callable | 1 | 1 | reference | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) | false | false | false | both match |
| 37 | is_callable | 2 | 1 | null | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 38 | is_callable | 2 | 1 | null | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 39 | is_callable | 2 | 1 | bool | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 40 | is_callable | 2 | 1 | bool | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 41 | is_callable | 2 | 1 | int | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 42 | is_callable | 2 | 1 | int | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 43 | is_callable | 2 | 1 | float | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 44 | is_callable | 2 | 1 | float | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 45 | is_callable | 2 | 1 | object | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | throws Error | false | false | fixed |
| 46 | is_callable | 2 | 1 | object | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | throws Error | false | false | fixed |
| 47 | is_callable | 2 | 1 | reference | value | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) (none converts) | false | false | false | both match |
| 48 | is_callable | 2 | 1 | reference | typed | is_callable(PhpValue, bool, ref string) | is_callable(IPhpCallable, bool=) | false | false | false | both match |
| 49 | is_callable | 3 | 1 | null | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | false | throws Error | both differ |
| 50 | is_callable | 3 | 1 | bool | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 51 | is_callable | 3 | 1 | int | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 52 | is_callable | 3 | 1 | float | typed | throws ArgumentException | is_callable(PhpValue, bool, ref string) | throws ArgumentException | false | throws Error | both differ |
| 53 | is_callable | 3 | 1 | numeric-string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 54 | is_callable | 3 | 1 | string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 55 | is_callable | 3 | 1 | mutable-string | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | true | true | throws Error | both differ |
| 56 | is_callable | 3 | 1 | array | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | false | throws Error | both differ |
| 57 | is_callable | 3 | 1 | object | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | throws Error | throws Error | fixed |
| 58 | is_callable | 3 | 1 | reference | typed | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | false | false | throws Error | both differ |
| 59 | join | 1 | 1 | null | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 60 | join | 1 | 1 | bool | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 61 | join | 1 | 1 | object | value | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 62 | join | 1 | 1 | object | typed | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 63 | join | 1 | 1 | reference | value | join(PhpValue, PhpValue) | join(PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 64 | max | 1 | 1 | null | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | null | throws TypeError | regression |
| 65 | max | 1 | 1 | bool | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | true | throws TypeError | regression |
| 66 | max | 1 | 1 | int | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | int(5) | throws TypeError | regression |
| 67 | max | 1 | 1 | float | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | float(5.5) | throws TypeError | regression |
| 68 | max | 1 | 1 | numeric-string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("5") | throws TypeError | regression |
| 69 | max | 1 | 1 | string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 70 | max | 1 | 1 | mutable-string | value | max(PhpArray) | max(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 71 | max | 2 | 1 | bool | value | max(long, long) | max(params PhpValue[]) | int(5) | true | true | fixed |
| 72 | max | 2 | 1 | float | value | max(long, long) | max(params PhpValue[]) | int(5) | float(5.5) | float(5.5) | fixed |
| 73 | max | 2 | 1 | numeric-string | value | max(long, long) | max(params PhpValue[]) | int(5) | string("5") | string("5") | fixed |
| 74 | max | 2 | 1 | string | value | max(long, long) | max(params PhpValue[]) | throws TypeError | int(5) | string("abc") | both differ |
| 75 | max | 2 | 1 | mutable-string | value | max(long, long) | max(params PhpValue[]) | throws TypeError | int(5) | string("abc") | both differ |
| 76 | max | 2 | 1 | reference | value | max(params PhpValue[]) | max(long, long) | int(5) | int(5) | int(5) | both match |
| 77 | max | 2 | 1 | reference | typed | max(long, long) | max(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 78 | mb_str_split | 1 | 1 | mutable-string | value | mb_str_split(string) | mb_str_split(PhpString, int=, string=) | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | both match |
| 79 | mb_str_split | 1 | 1 | mutable-string | typed | mb_str_split(string) | mb_str_split(PhpString, int=, string=) | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | [0=>string("a"), 1=>string("b"), 2=>string("c")] | both match |
| 80 | mb_stripos | 2 | 1 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 81 | mb_stripos | 2 | 1 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 82 | mb_stripos | 2 | 1 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 83 | mb_stripos | 2 | 1 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 84 | mb_stripos | 2 | 1 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 85 | mb_stripos | 2 | 1 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 86 | mb_stripos | 2 | 1 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 87 | mb_stripos | 2 | 1 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 88 | mb_stripos | 2 | 1 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 89 | mb_stripos | 2 | 1 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 90 | mb_stripos | 2 | 1 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 91 | mb_stripos | 2 | 1 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 92 | mb_stripos | 2 | 1 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 93 | mb_stripos | 2 | 1 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 94 | mb_stripos | 2 | 1 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 95 | mb_stripos | 2 | 1 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 96 | mb_stripos | 2 | 1 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 97 | mb_stripos | 2 | 1 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 98 | mb_stripos | 2 | 1 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 99 | mb_stripos | 2 | 1 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 100 | mb_stripos | 2 | 2 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 101 | mb_stripos | 2 | 2 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | int(0) | both differ |
| 102 | mb_stripos | 2 | 2 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 103 | mb_stripos | 2 | 2 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 104 | mb_stripos | 2 | 2 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 105 | mb_stripos | 2 | 2 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 106 | mb_stripos | 2 | 2 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 107 | mb_stripos | 2 | 2 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 108 | mb_stripos | 2 | 2 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 109 | mb_stripos | 2 | 2 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 110 | mb_stripos | 2 | 2 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 111 | mb_stripos | 2 | 2 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 112 | mb_stripos | 2 | 2 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 113 | mb_stripos | 2 | 2 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 114 | mb_stripos | 2 | 2 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 115 | mb_stripos | 2 | 2 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 116 | mb_stripos | 2 | 2 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 117 | mb_stripos | 2 | 2 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 118 | mb_stripos | 2 | 2 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 119 | mb_stripos | 2 | 2 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | false | both match |
| 120 | mb_stripos | 3 | 1 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 121 | mb_stripos | 3 | 1 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 122 | mb_stripos | 3 | 1 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 123 | mb_stripos | 3 | 1 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 124 | mb_stripos | 3 | 1 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 125 | mb_stripos | 3 | 1 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 126 | mb_stripos | 3 | 1 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 127 | mb_stripos | 3 | 1 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 128 | mb_stripos | 3 | 1 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 129 | mb_stripos | 3 | 1 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 130 | mb_stripos | 3 | 1 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 131 | mb_stripos | 3 | 1 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 132 | mb_stripos | 3 | 1 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 133 | mb_stripos | 3 | 1 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 134 | mb_stripos | 3 | 1 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 135 | mb_stripos | 3 | 1 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 136 | mb_stripos | 3 | 1 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 137 | mb_stripos | 3 | 1 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 138 | mb_stripos | 3 | 1 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 139 | mb_stripos | 3 | 1 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 140 | mb_stripos | 3 | 2 | null | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 141 | mb_stripos | 3 | 2 | null | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 142 | mb_stripos | 3 | 2 | bool | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 143 | mb_stripos | 3 | 2 | bool | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 144 | mb_stripos | 3 | 2 | int | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 145 | mb_stripos | 3 | 2 | int | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 146 | mb_stripos | 3 | 2 | float | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 147 | mb_stripos | 3 | 2 | float | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 148 | mb_stripos | 3 | 2 | numeric-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 149 | mb_stripos | 3 | 2 | numeric-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 150 | mb_stripos | 3 | 2 | string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 151 | mb_stripos | 3 | 2 | string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 152 | mb_stripos | 3 | 2 | mutable-string | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 153 | mb_stripos | 3 | 2 | mutable-string | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 154 | mb_stripos | 3 | 2 | array | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 155 | mb_stripos | 3 | 2 | array | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 156 | mb_stripos | 3 | 2 | object | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 157 | mb_stripos | 3 | 2 | object | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 158 | mb_stripos | 3 | 2 | reference | value | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 159 | mb_stripos | 3 | 2 | reference | typed | mb_stripos(PhpValue, PhpValue, int, string) | mb_stripos(string, string, int=) | false | false | throws ValueError | both differ |
| 160 | mb_strpos | 2 | 1 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 161 | mb_strpos | 2 | 1 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 162 | mb_strpos | 2 | 1 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 163 | mb_strpos | 2 | 1 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 164 | mb_strpos | 2 | 1 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 165 | mb_strpos | 2 | 1 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 166 | mb_strpos | 2 | 1 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 167 | mb_strpos | 2 | 1 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 168 | mb_strpos | 2 | 1 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 169 | mb_strpos | 2 | 1 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 170 | mb_strpos | 2 | 1 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 171 | mb_strpos | 2 | 1 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 172 | mb_strpos | 2 | 1 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 173 | mb_strpos | 2 | 1 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 174 | mb_strpos | 2 | 1 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 175 | mb_strpos | 2 | 1 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 176 | mb_strpos | 2 | 1 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 177 | mb_strpos | 2 | 1 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 178 | mb_strpos | 2 | 1 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 179 | mb_strpos | 2 | 1 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 180 | mb_strpos | 2 | 2 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 181 | mb_strpos | 2 | 2 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | int(0) | both differ |
| 182 | mb_strpos | 2 | 2 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 183 | mb_strpos | 2 | 2 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 184 | mb_strpos | 2 | 2 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 185 | mb_strpos | 2 | 2 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 186 | mb_strpos | 2 | 2 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 187 | mb_strpos | 2 | 2 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 188 | mb_strpos | 2 | 2 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 189 | mb_strpos | 2 | 2 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 190 | mb_strpos | 2 | 2 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 191 | mb_strpos | 2 | 2 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 192 | mb_strpos | 2 | 2 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 193 | mb_strpos | 2 | 2 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 194 | mb_strpos | 2 | 2 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 195 | mb_strpos | 2 | 2 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 196 | mb_strpos | 2 | 2 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 197 | mb_strpos | 2 | 2 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 198 | mb_strpos | 2 | 2 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 199 | mb_strpos | 2 | 2 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | false | both match |
| 200 | mb_strpos | 3 | 1 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 201 | mb_strpos | 3 | 1 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 202 | mb_strpos | 3 | 1 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 203 | mb_strpos | 3 | 1 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 204 | mb_strpos | 3 | 1 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 205 | mb_strpos | 3 | 1 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 206 | mb_strpos | 3 | 1 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 207 | mb_strpos | 3 | 1 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 208 | mb_strpos | 3 | 1 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 209 | mb_strpos | 3 | 1 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 210 | mb_strpos | 3 | 1 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 211 | mb_strpos | 3 | 1 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 212 | mb_strpos | 3 | 1 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 213 | mb_strpos | 3 | 1 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 214 | mb_strpos | 3 | 1 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 215 | mb_strpos | 3 | 1 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 216 | mb_strpos | 3 | 1 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 217 | mb_strpos | 3 | 1 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 218 | mb_strpos | 3 | 1 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 219 | mb_strpos | 3 | 1 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 220 | mb_strpos | 3 | 2 | null | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 221 | mb_strpos | 3 | 2 | null | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 222 | mb_strpos | 3 | 2 | bool | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 223 | mb_strpos | 3 | 2 | bool | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 224 | mb_strpos | 3 | 2 | int | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 225 | mb_strpos | 3 | 2 | int | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 226 | mb_strpos | 3 | 2 | float | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 227 | mb_strpos | 3 | 2 | float | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 228 | mb_strpos | 3 | 2 | numeric-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 229 | mb_strpos | 3 | 2 | numeric-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 230 | mb_strpos | 3 | 2 | string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 231 | mb_strpos | 3 | 2 | string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 232 | mb_strpos | 3 | 2 | mutable-string | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 233 | mb_strpos | 3 | 2 | mutable-string | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 234 | mb_strpos | 3 | 2 | array | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 235 | mb_strpos | 3 | 2 | array | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 236 | mb_strpos | 3 | 2 | object | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 237 | mb_strpos | 3 | 2 | object | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) (none converts) | throws Error | throws TypeError | throws TypeError | fixed |
| 238 | mb_strpos | 3 | 2 | reference | value | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 239 | mb_strpos | 3 | 2 | reference | typed | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(string, string, int=) | false | false | throws ValueError | both differ |
| 240 | min | 1 | 1 | null | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | null | throws TypeError | regression |
| 241 | min | 1 | 1 | bool | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | true | throws TypeError | regression |
| 242 | min | 1 | 1 | int | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | int(5) | throws TypeError | regression |
| 243 | min | 1 | 1 | float | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | float(5.5) | throws TypeError | regression |
| 244 | min | 1 | 1 | numeric-string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("5") | throws TypeError | regression |
| 245 | min | 1 | 1 | string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 246 | min | 1 | 1 | mutable-string | value | min(PhpArray) | min(params PhpValue[]) | throws TypeError | string("abc") | throws TypeError | regression |
| 247 | min | 2 | 1 | bool | value | min(long, long) | min(params PhpValue[]) | int(1) | true | int(5) | both differ |
| 248 | min | 2 | 1 | float | value | min(long, long) | min(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 249 | min | 2 | 1 | numeric-string | value | min(long, long) | min(params PhpValue[]) | int(5) | string("5") | int(5) | regression |
| 250 | min | 2 | 1 | string | value | min(long, long) | min(params PhpValue[]) | throws TypeError | string("abc") | int(5) | both differ |
| 251 | min | 2 | 1 | mutable-string | value | min(long, long) | min(params PhpValue[]) | throws TypeError | string("abc") | int(5) | both differ |
| 252 | min | 2 | 1 | reference | value | min(params PhpValue[]) | min(long, long) | int(5) | int(5) | int(5) | both match |
| 253 | min | 2 | 1 | reference | typed | min(long, long) | min(params PhpValue[]) | int(5) | int(5) | int(5) | both match |
| 254 | session_set_cookie_params | 1 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int) | true | throws NullReferenceException | false | both differ |
| 255 | session_set_cookie_params | 1 | 1 | object | typed | session_set_cookie_params(int) | session_set_cookie_params(PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 256 | session_set_cookie_params | 1 | 1 | reference | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int) | throws TypeError | throws NullReferenceException | false | both differ |
| 257 | session_set_cookie_params | 1 | 1 | reference | typed | session_set_cookie_params(int) | session_set_cookie_params(PhpArray) | throws NullReferenceException | throws TypeError | false | both differ |
| 258 | session_set_cookie_params | 2 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string) | true | throws NullReferenceException | false | both differ |
| 259 | session_set_cookie_params | 2 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string) (none converts) | true | throws TypeError | false | both differ |
| 260 | session_set_cookie_params | 3 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string) | true | throws NullReferenceException | false | both differ |
| 261 | session_set_cookie_params | 3 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string) (none converts) | true | throws TypeError | false | both differ |
| 262 | session_set_cookie_params | 5 | 1 | null | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string, bool=, bool=) | true | throws NullReferenceException | false | both differ |
| 263 | session_set_cookie_params | 5 | 1 | array | value | session_set_cookie_params(PhpArray) | session_set_cookie_params(int, string, string, bool=, bool=) (none ... | true | throws TypeError | false | both differ |
| 264 | session_set_save_handler | 1 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 265 | session_set_save_handler | 1 | 1 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 266 | session_set_save_handler | 1 | 1 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 267 | session_set_save_handler | 1 | 1 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 268 | session_set_save_handler | 1 | 1 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 269 | session_set_save_handler | 1 | 1 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 270 | session_set_save_handler | 1 | 1 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 271 | session_set_save_handler | 1 | 1 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 272 | session_set_save_handler | 1 | 1 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 273 | session_set_save_handler | 1 | 1 | array | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 274 | session_set_save_handler | 1 | 1 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 275 | session_set_save_handler | 2 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 276 | session_set_save_handler | 2 | 1 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 277 | session_set_save_handler | 2 | 1 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 278 | session_set_save_handler | 2 | 1 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 279 | session_set_save_handler | 2 | 1 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 280 | session_set_save_handler | 2 | 1 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 281 | session_set_save_handler | 2 | 1 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 282 | session_set_save_handler | 2 | 1 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 283 | session_set_save_handler | 2 | 1 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 284 | session_set_save_handler | 2 | 1 | array | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 285 | session_set_save_handler | 2 | 1 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) | false | throws TypeError | throws TypeError | fixed |
| 286 | session_set_save_handler | 2 | 2 | null | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 287 | session_set_save_handler | 2 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 288 | session_set_save_handler | 2 | 2 | int | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 289 | session_set_save_handler | 2 | 2 | float | typed | throws ArgumentException | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws ArgumentException | throws TypeError | throws TypeError | fixed |
| 290 | session_set_save_handler | 2 | 2 | numeric-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 291 | session_set_save_handler | 2 | 2 | numeric-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 292 | session_set_save_handler | 2 | 2 | string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 293 | session_set_save_handler | 2 | 2 | string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 294 | session_set_save_handler | 2 | 2 | mutable-string | value | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 295 | session_set_save_handler | 2 | 2 | mutable-string | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 296 | session_set_save_handler | 2 | 2 | array | value | throws TypeError | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws TypeError | throws TypeError | throws TypeError | both match |
| 297 | session_set_save_handler | 2 | 2 | array | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 298 | session_set_save_handler | 2 | 2 | object | value | throws TypeError | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | throws TypeError | throws TypeError | throws TypeError | both match |
| 299 | session_set_save_handler | 2 | 2 | object | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 300 | session_set_save_handler | 2 | 2 | reference | typed | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | session_set_save_handler(SessionHandlerInterface, bool=) (none conv... | false | throws TypeError | throws TypeError | fixed |
| 301 | session_set_save_handler | 6 | 1 | null | value | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 302 | session_set_save_handler | 6 | 1 | null | typed | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 303 | session_set_save_handler | 6 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 304 | session_set_save_handler | 6 | 1 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 305 | session_set_save_handler | 6 | 1 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 306 | session_set_save_handler | 6 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 307 | session_set_save_handler | 6 | 2 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 308 | session_set_save_handler | 6 | 2 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 309 | session_set_save_handler | 6 | 2 | array | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 310 | session_set_save_handler | 6 | 2 | object | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 311 | session_set_save_handler | 9 | 1 | null | value | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 312 | session_set_save_handler | 9 | 1 | null | typed | session_set_save_handler(SessionHandlerInterface, bool=) | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentNullException | false | throws TypeError | both differ |
| 313 | session_set_save_handler | 9 | 1 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 314 | session_set_save_handler | 9 | 1 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 315 | session_set_save_handler | 9 | 1 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 316 | session_set_save_handler | 9 | 2 | bool | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 317 | session_set_save_handler | 9 | 2 | int | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 318 | session_set_save_handler | 9 | 2 | float | typed | throws ArgumentException | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws ArgumentException | false | throws TypeError | both differ |
| 319 | session_set_save_handler | 9 | 2 | array | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 320 | session_set_save_handler | 9 | 2 | object | value | throws TypeError | session_set_save_handler(IPhpCallable, IPhpCallable, IPhpCallable, ... | throws TypeError | false | throws TypeError | regression |
| 321 | setcookie | 3 | 3 | null | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 322 | setcookie | 3 | 3 | null | typed | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 323 | setcookie | 3 | 3 | bool | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 324 | setcookie | 3 | 3 | int | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 325 | setcookie | 3 | 3 | int | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 326 | setcookie | 3 | 3 | float | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 327 | setcookie | 3 | 3 | float | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 328 | setcookie | 3 | 3 | numeric-string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 329 | setcookie | 3 | 3 | numeric-string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 330 | setcookie | 3 | 3 | string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 331 | setcookie | 3 | 3 | string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 332 | setcookie | 3 | 3 | mutable-string | value | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 333 | setcookie | 3 | 3 | mutable-string | typed | setcookie(string, string, PhpArray) | setcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 334 | setcookie | 3 | 3 | object | value | setcookie(string, string=) | setcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 335 | setcookie | 3 | 3 | object | typed | setcookie(string, string=) | setcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 336 | setcookie | 3 | 3 | reference | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 337 | setcookie | 7 | 3 | null | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 338 | setcookie | 7 | 3 | null | typed | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 339 | setcookie | 7 | 3 | array | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | false | throws TypeError | throws ArgumentCountError | both differ |
| 340 | setcookie | 7 | 3 | object | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | false | throws TypeError | throws TypeError | fixed |
| 341 | setcookie | 7 | 3 | object | typed | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) (non... | false | throws TypeError | throws TypeError | fixed |
| 342 | setcookie | 7 | 3 | reference | value | setcookie(string, string=) | setcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 343 | setrawcookie | 3 | 3 | null | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 344 | setrawcookie | 3 | 3 | null | typed | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 345 | setrawcookie | 3 | 3 | bool | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 346 | setrawcookie | 3 | 3 | int | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 347 | setrawcookie | 3 | 3 | int | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 348 | setrawcookie | 3 | 3 | float | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 349 | setrawcookie | 3 | 3 | float | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 350 | setrawcookie | 3 | 3 | numeric-string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 351 | setrawcookie | 3 | 3 | numeric-string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | false | false | fixed |
| 352 | setrawcookie | 3 | 3 | string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 353 | setrawcookie | 3 | 3 | string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 354 | setrawcookie | 3 | 3 | mutable-string | value | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 355 | setrawcookie | 3 | 3 | mutable-string | typed | setrawcookie(string, string, PhpArray) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | throws TypeError | throws TypeError | throws TypeError | both match |
| 356 | setrawcookie | 3 | 3 | object | value | setrawcookie(string, string=) | setrawcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 357 | setrawcookie | 3 | 3 | object | typed | setrawcookie(string, string=) | setrawcookie(string, string, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 358 | setrawcookie | 3 | 3 | reference | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 359 | setrawcookie | 7 | 3 | null | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 360 | setrawcookie | 7 | 3 | null | typed | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 361 | setrawcookie | 7 | 3 | array | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | false | throws TypeError | throws ArgumentCountError | both differ |
| 362 | setrawcookie | 7 | 3 | object | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | false | throws TypeError | throws TypeError | fixed |
| 363 | setrawcookie | 7 | 3 | object | typed | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) (... | false | throws TypeError | throws TypeError | fixed |
| 364 | setrawcookie | 7 | 3 | reference | value | setrawcookie(string, string=) | setrawcookie(string, string, int, string=, string=, bool=, bool=) | false | false | false | both match |
| 365 | stream_context_set_option | 2 | 2 | null | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | false | false | throws TypeError | both differ |
| 366 | stream_context_set_option | 2 | 2 | bool | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | false | throws TypeError | throws TypeError | fixed |
| 367 | stream_context_set_option | 2 | 2 | object | value | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 368 | stream_context_set_option | 2 | 2 | object | typed | stream_context_set_option(PhpResource, string, string, PhpValue) | stream_context_set_option(PhpResource, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 369 | stream_context_set_option | 4 | 2 | null | value | stream_context_set_option(PhpResource, PhpArray) | stream_context_set_option(PhpResource, string, string, PhpValue) (n... | false | false | throws TypeError | both differ |
| 370 | stream_is_local | 1 | 1 | null | value | stream_is_local(PhpStream) | stream_is_local(string) | throws NullReferenceException | throws NullReferenceException | true | both differ |
| 371 | stream_is_local | 1 | 1 | array | value | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | true | both differ |
| 372 | stream_is_local | 1 | 1 | array | typed | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | true | both differ |
| 373 | stream_is_local | 1 | 1 | object | value | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | throws Error | both differ |
| 374 | stream_is_local | 1 | 1 | object | typed | stream_is_local(string) | stream_is_local(PhpStream) (none converts) | throws TypeError | throws TypeError | throws Error | both differ |
| 375 | stream_is_local | 1 | 1 | reference | value | stream_is_local(PhpStream) | stream_is_local(string) | throws TypeError | true | true | fixed |
| 376 | strip_tags | 2 | 2 | null | value | strip_tags(string, PhpArray) | strip_tags(string, string=) | string("x") | string("x") | string("x") | both match |
| 377 | strip_tags | 2 | 2 | array | value | throws TypeError | strip_tags(string, PhpArray) | throws TypeError | string("x") | string("x") | fixed |
| 378 | strip_tags | 2 | 2 | object | value | throws TypeError | strip_tags(string, string=) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 379 | strtr | 2 | 2 | null | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 380 | strtr | 2 | 2 | bool | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | string("") | throws TypeError | throws TypeError | fixed |
| 381 | strtr | 2 | 2 | object | value | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 382 | strtr | 2 | 2 | object | typed | strtr(string, string, string) | strtr(string, PhpArray) (none converts) | throws TypeError | throws TypeError | throws TypeError | both match |
| 383 | strtr | 3 | 2 | null | value | strtr(string, PhpArray) | strtr(string, string, string) | throws TypeError | string("") | string("x") | both differ |
| 384 | substr_replace | 3 | 1 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x") | string("x") | string("x") | both match |
| 385 | substr_replace | 3 | 1 | mutable-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("abcx") | string("abcx") | string("abcx") | both match |
| 386 | substr_replace | 3 | 1 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("abcx") | string("abcx") | string("abcx") | both match |
| 387 | substr_replace | 3 | 1 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("5x") | string("5x") | string("5x") | both match |
| 388 | substr_replace | 3 | 2 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x") | string("x") | string("x") | both match |
| 389 | substr_replace | 3 | 2 | mutable-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("xabc") | string("xabc") | string("xabc") | both match |
| 390 | substr_replace | 3 | 2 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpString, PhpString, int, int=) | string("xabc") | string("xabc") | string("xabc") | both match |
| 391 | substr_replace | 3 | 2 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("x5") | string("x5") | string("x5") | both match |
| 392 | substr_replace | 3 | 3 | null | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("xx") | string("x") | string("x") | fixed |
| 393 | substr_replace | 3 | 3 | null | typed | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("xx") | string("x") | string("x") | fixed |
| 394 | substr_replace | 3 | 3 | array | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) (none converts) | string("xx") | throws TypeError | throws TypeError | fixed |
| 395 | substr_replace | 3 | 3 | object | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) (none converts) | string("xx") | throws TypeError | throws TypeError | fixed |
| 396 | substr_replace | 3 | 3 | object | typed | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) (none converts) | string("xx") | throws TypeError | throws TypeError | fixed |
| 397 | substr_replace | 3 | 3 | reference | value | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | substr_replace(string, string, int, int=) | string("xx") | string("xx") | string("xx") | both match |
| 398 | substr_replace | 4 | 1 | numeric-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("5x") | string("5x") | string("5x") | both match |
| 399 | substr_replace | 4 | 1 | numeric-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("5x") | string("5x") | string("5x") | both match |
| 400 | substr_replace | 4 | 1 | string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 401 | substr_replace | 4 | 1 | string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 402 | substr_replace | 4 | 1 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("abcx") | string("abcx") | string("abcx") | both match |
| 403 | substr_replace | 4 | 2 | numeric-string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("x5") | string("x5") | string("x5") | both match |
| 404 | substr_replace | 4 | 2 | numeric-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("x5") | string("x5") | string("x5") | both match |
| 405 | substr_replace | 4 | 2 | string | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 406 | substr_replace | 4 | 2 | string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 407 | substr_replace | 4 | 2 | mutable-string | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xabc") | string("xabc") | string("xabc") | both match |
| 408 | substr_replace | 4 | 3 | int | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 409 | substr_replace | 4 | 3 | int | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 410 | substr_replace | 4 | 3 | reference | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 411 | substr_replace | 4 | 4 | int | value | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 412 | substr_replace | 4 | 4 | int | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 413 | substr_replace | 4 | 4 | string | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 414 | substr_replace | 4 | 4 | mutable-string | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 415 | substr_replace | 4 | 4 | array | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 416 | substr_replace | 4 | 4 | object | value | throws TypeError | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | throws TypeError | string("xx") | throws TypeError | regression |
| 417 | substr_replace | 4 | 4 | reference | typed | substr_replace(string, string, int, int=) | substr_replace(PhpValue, PhpValue, PhpValue, PhpValue) | string("xx") | string("xx") | string("xx") | both match |
| 418 | DatePeriod::__construct | 3 | 3 | null | value | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 419 | DatePeriod::__construct | 3 | 3 | null | typed | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) | (not run) | (not run) |  | not run |
| 420 | DatePeriod::__construct | 3 | 3 | array | value | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int... | (not run) | (not run) |  | not run |
| 421 | DatePeriod::__construct | 3 | 3 | array | typed | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | (not run) | (not run) |  | not run |
| 422 | DatePeriod::__construct | 4 | 3 | null | value | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) (none conve... | (not run) | (not run) |  | not run |
| 423 | DatePeriod::__construct | 4 | 3 | null | typed | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | __construct(DateTimeInterface, DateInterval, int, int=) | (not run) | (not run) |  | not run |
| 424 | DatePeriod::__construct | 4 | 3 | array | value | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int... | (not run) | (not run) |  | not run |
| 425 | DatePeriod::__construct | 4 | 3 | array | typed | __construct(DateTimeInterface, DateInterval, int, int=) | __construct(DateTimeInterface, DateInterval, DateTimeInterface, int=) | (not run) | (not run) |  | not run |
| 426 | ReflectionMethod::__construct | 1 | 1 | null | value | __construct(PhpValue, string) | __construct(string) | (not run) | (not run) |  | not run |
| 427 | ReflectionMethod::__construct | 1 | 1 | reference | value | __construct(PhpValue, string) | __construct(string) | (not run) | (not run) |  | not run |
| 428 | ReflectionProperty::setValue | 2 | 1 | bool | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 429 | ReflectionProperty::setValue | 2 | 1 | bool | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 430 | ReflectionProperty::setValue | 2 | 1 | int | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 431 | ReflectionProperty::setValue | 2 | 1 | int | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 432 | ReflectionProperty::setValue | 2 | 1 | float | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 433 | ReflectionProperty::setValue | 2 | 1 | float | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 434 | ReflectionProperty::setValue | 2 | 1 | numeric-string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 435 | ReflectionProperty::setValue | 2 | 1 | string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 436 | ReflectionProperty::setValue | 2 | 1 | mutable-string | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 437 | ReflectionProperty::setValue | 2 | 1 | array | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 438 | ReflectionProperty::setValue | 2 | 1 | array | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 439 | ReflectionProperty::setValue | 2 | 1 | reference | value | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 440 | ReflectionProperty::setValue | 2 | 1 | reference | typed | setValue(PhpValue) | setValue(object, PhpValue) | (not run) | (not run) |  | not run |
| 441 | CachingIterator::__construct | 1 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 442 | CachingIterator::__construct | 1 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 443 | CachingIterator::__construct | 1 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 444 | CachingIterator::__construct | 1 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 445 | CachingIterator::__construct | 1 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 446 | CachingIterator::__construct | 1 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 447 | CachingIterator::__construct | 1 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 448 | CachingIterator::__construct | 2 | 1 | null | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 449 | CachingIterator::__construct | 2 | 1 | bool | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 450 | CachingIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 451 | CachingIterator::__construct | 2 | 1 | int | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 452 | CachingIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 453 | CachingIterator::__construct | 2 | 1 | float | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 454 | CachingIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 455 | CachingIterator::__construct | 2 | 1 | numeric-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 456 | CachingIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 457 | CachingIterator::__construct | 2 | 1 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 458 | CachingIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 459 | CachingIterator::__construct | 2 | 1 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 460 | CachingIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 461 | CachingIterator::__construct | 2 | 1 | array | value | throws TypeError | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 462 | CachingIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 463 | CachingIterator::__construct | 2 | 1 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 464 | CachingIterator::__construct | 2 | 1 | reference | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 465 | CachingIterator::__construct | 2 | 2 | int | value | __construct(Iterator, int=) | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 466 | CachingIterator::__construct | 2 | 2 | int | typed | __construct(Iterator, int=) | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 467 | CachingIterator::__construct | 2 | 2 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 468 | CachingIterator::__construct | 2 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 469 | CachingIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 470 | CachingIterator::__construct | 2 | 2 | array | typed | __construct(Iterator, int=) | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 471 | CachingIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 472 | CachingIterator::__construct | 2 | 2 | reference | typed | __construct(Iterator, int=) | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 473 | CallbackFilterIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, IPhpCallable) (none converts) | (not run) | (not run) |  | not run |
| 474 | CallbackFilterIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 475 | LimitIterator::__construct | 2 | 2 | int | typed | __construct(Traversable, string=) | __construct(Traversable, long=, long=) | (not run) | (not run) |  | not run |
| 476 | LimitIterator::__construct | 2 | 2 | string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 477 | LimitIterator::__construct | 2 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 478 | LimitIterator::__construct | 2 | 2 | array | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 479 | LimitIterator::__construct | 2 | 2 | object | value | throws TypeError | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 480 | LimitIterator::__construct | 3 | 2 | null | typed | __construct(Traversable, string=) | __construct(Traversable, long=, long=) | (not run) | (not run) |  | not run |
| 481 | LimitIterator::__construct | 3 | 2 | string | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 482 | LimitIterator::__construct | 3 | 2 | mutable-string | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 483 | LimitIterator::__construct | 3 | 2 | array | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 484 | LimitIterator::__construct | 3 | 2 | object | value | throws TypeError | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 485 | LimitIterator::__construct | 3 | 2 | object | typed | __construct(Traversable, string=) | __construct(Traversable, long=, long=) (none converts) | (not run) | (not run) |  | not run |
| 486 | RecursiveRegexIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 487 | RecursiveRegexIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 488 | RecursiveRegexIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 489 | RecursiveRegexIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 490 | RecursiveRegexIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 491 | RecursiveRegexIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) (none conv... | (not run) | (not run) |  | not run |
| 492 | RecursiveRegexIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(RecursiveIterator, string, int=, int=, int=) | (not run) | (not run) |  | not run |
| 493 | RecursiveRegexIterator::__construct | 5 | 1 | bool | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 494 | RecursiveRegexIterator::__construct | 5 | 1 | int | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 495 | RecursiveRegexIterator::__construct | 5 | 1 | float | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 496 | RecursiveRegexIterator::__construct | 5 | 1 | numeric-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 497 | RecursiveRegexIterator::__construct | 5 | 1 | string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 498 | RecursiveRegexIterator::__construct | 5 | 1 | mutable-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 499 | RecursiveRegexIterator::__construct | 5 | 1 | array | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) | (not run) | (not run) |  | not run |
| 500 | RegexIterator::__construct | 1 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 501 | RegexIterator::__construct | 1 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 502 | RegexIterator::__construct | 1 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 503 | RegexIterator::__construct | 1 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 504 | RegexIterator::__construct | 1 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 505 | RegexIterator::__construct | 1 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 506 | RegexIterator::__construct | 1 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 507 | RegexIterator::__construct | 2 | 1 | bool | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 508 | RegexIterator::__construct | 2 | 1 | int | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 509 | RegexIterator::__construct | 2 | 1 | float | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 510 | RegexIterator::__construct | 2 | 1 | numeric-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 511 | RegexIterator::__construct | 2 | 1 | string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 512 | RegexIterator::__construct | 2 | 1 | mutable-string | typed | throws ArgumentException | __construct(Traversable, string=) (none converts) | (not run) | (not run) |  | not run |
| 513 | RegexIterator::__construct | 2 | 1 | array | typed | throws ArgumentException | __construct(Traversable, string=) | (not run) | (not run) |  | not run |
| 514 | RegexIterator::__construct | 5 | 1 | bool | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 515 | RegexIterator::__construct | 5 | 1 | int | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 516 | RegexIterator::__construct | 5 | 1 | float | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 517 | RegexIterator::__construct | 5 | 1 | numeric-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 518 | RegexIterator::__construct | 5 | 1 | string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 519 | RegexIterator::__construct | 5 | 1 | mutable-string | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) (none converts) | (not run) | (not run) |  | not run |
| 520 | RegexIterator::__construct | 5 | 1 | array | typed | throws ArgumentException | __construct(Iterator, string, int, int, int) | (not run) | (not run) |  | not run |
| 521 | ZipArchive::addFromString | 2 | 2 | null | value | addFromString(string, Byte[]) | addFromString(string, string) | (not run) | (not run) |  | not run |
| 522 | ZipArchive::addFromString | 2 | 2 | mutable-string | typed | addFromString(string, string) | addFromString(string, Byte[]) | (not run) | (not run) |  | not run |
| 523 | ZipArchive::addFromString | 2 | 2 | reference | value | addFromString(string, Byte[]) | addFromString(string, string) | (not run) | (not run) |  | not run |
