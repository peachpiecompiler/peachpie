Compared 102 calls with a literal argument; the compiler and the runtime binder disagree on 36.

| Call | Kind | Compile time | Runtime, typed call site | Runtime, PhpValue arguments |
|---|---|---|---|---|
| `count_chars(true, 1)` | bool | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(PhpString) |
| `count_chars(5, 1)` | int | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(PhpString) |
| `count_chars(5.5, 1)` | float | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(PhpString) |
| `count_chars("5", 1)` | numeric-string | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(Byte[], int) |
| `count_chars("abc", 1)` | string | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(Byte[], int) |
| `count_chars($m, 1)` | mutable-string | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(Byte[], int) |
| `count_chars([1, 2], 1)` | array | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(PhpString) |
| `count_chars($o, 1)` | object | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(PhpString) |
| `count_chars($r, 1)` | reference | count_chars(Byte[], int) | count_chars(PhpString) | count_chars(Byte[], int) |
| `implode(null)` | null | implode(PhpArray) | implode(PhpValue, PhpValue) | implode(PhpArray) |
| `implode(true)` | bool | implode(PhpArray) | implode(PhpValue, PhpValue) | implode(PhpArray) |
| `implode($o)` | object | implode(PhpArray) | implode(PhpValue, PhpValue) | implode(PhpValue, PhpValue) |
| `range(5, 3)` | int | range(long, long) | range(PhpValue, PhpValue) | range(PhpValue, PhpValue) |
| `range(1, 5)` | int | range(long, long) | range(PhpValue, PhpValue) | range(PhpValue, PhpValue) |
| `range(null, 3, 1)` | null | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) |
| `range($o, 3, 1)` | object | range(PhpValue, PhpValue, PhpValue) | throws NotImplementedException | range(PhpValue, PhpValue, PhpValue) |
| `strtr("abc", null)` | null | strtr(string, PhpArray) | strtr(string, string, string) | strtr(string, PhpArray) |
| `strtr("abc", true)` | bool | strtr(string, PhpArray) | strtr(string, string, string) | strtr(string, PhpArray) |
| `strtr("abc", $o)` | object | strtr(string, PhpArray) | strtr(string, string, string) | strtr(string, string, string) |
| `mb_strpos(null, "a")` | null | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos(true, "a")` | bool | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos(5, "a")` | int | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos(5.5, "a")` | float | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos("5", "a")` | numeric-string | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos("abc", "a")` | string | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos($m, "a")` | mutable-string | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos([1, 2], "a")` | array | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos($o, "a")` | object | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_strpos($r, "a")` | reference | mb_strpos(string, string, int=) | mb_strpos(PhpValue, PhpValue, int, string) | mb_strpos(PhpValue, PhpValue, int, string) |
| `mb_str_split($m)` | mutable-string | mb_str_split(PhpString, int=, string=) | mb_str_split(string) | mb_str_split(string) |
| `is_callable(null)` | null | is_callable(IPhpCallable, bool=) | throws NotImplementedException | throws ArgumentException |
| `is_callable(true)` | bool | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | throws ArgumentException |
| `is_callable(5)` | int | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | throws ArgumentException |
| `is_callable(5.5)` | float | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | throws ArgumentException |
| `is_callable($o)` | object | is_callable(IPhpCallable, bool=) | throws NotImplementedException | throws ArgumentException |
| `is_callable($r)` | reference | is_callable(IPhpCallable, bool=) | is_callable(PhpValue, bool, ref string) | throws ArgumentException |

Not compared (no matching runtime row, or the varied position is ambiguous):

- `strtr("abc", "abc")/*{overload:strtr(string, PhpArray)}*/; // string`
- `strtr("abc", "abc", "x")/*{overload:strtr(string, string, string)}*/; // string`
- `substr_replace("abc", "abc", 1)/*{overload:substr_replace(string, string, int, int=)}*/; // string`
