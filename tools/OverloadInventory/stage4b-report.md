# Stage 4b: overload ranking report

Base: `feature/conversions` at b47895f53. This PR does not change which overload is chosen. It adds an inventory, characterization tests, a reference model of a proposed ranking and this report. Jakub decides before any code changes the choice.

All results below are from Linux runs of this branch, with real PHP 8.4.23 for the PHP side.

## 1. Inventory

Tool: `tools/OverloadInventory` (`dotnet run -- overloads.md`). It loads the Peachpie assemblies, lists global functions the way the compiler and runtime find them (public static methods of top-level static classes in `[PhpExtension]` assemblies, grouped by name, case-insensitive) and methods of PHP classes from the runtime's own method table (`PhpTypeInfo.RuntimeMethods`). Implicit parameters (`Context`, `[ImportValue]`, late static type) are left out. Output: `overloads.md`.

Assemblies: Peachpie.Runtime, Peachpie.Library, .Graphics, .MsSql, .MySql, .Network, .Scripting, .XmlDom, .PDO and the five PDO drivers.

| | Total | More than one CLR overload | Differ in a parameter type | Differ only in count |
|---|---:|---:|---:|---:|
| Global functions | 1221 | 131 | 23 | 108 |
| PHP class methods (157 classes, 2291 methods) | | 28 distinct sets (32 `Class::method` names with inherited copies) | 18 | 10 |

Only the 41 sets that differ in a parameter type depend on conversion ranking. The 118 count-only sets are chosen by argument count alone.

**Not counted: compiler-synthesized overloads.** `SourceRoutineSymbol.SynthesizeOverloadsWithOptionalParameters` creates ghost overloads only for routines whose parameters were replaced by an implicit params array (`func_get_args`); its `hasdefault` branch is disabled (`hasdefault = false`). A ghost copies a prefix of the original parameters with the same types, so the overloads differ only in count. No conversion ranking applies to them.

## 2. Characterization tests (today's choice)

| Test | What it records | Expected output from |
|---|---|---|
| Runtime.Tests `OverloadRankingTest.OverloadChoiceToday` | The runtime binder's choice (`OverloadBinder`) for 29 type-differing sets of Peachpie.Runtime and Peachpie.Library: every accepted argument count, every differing position, 10 argument kinds; 780 calls, each on two paths: `PhpValue` arguments (`$f()`, `call_user_func`, callbacks) and a call site with CLR-typed arguments (direct calls the compiler leaves to the runtime). The binder's cost does not read the strict flag, so strict call sites choose the same. | **Characterization** (PeachPie today; PHP has no overloads). Table in `OverloadRanking.Expected.cs`. |
| DiagnosticTests `overload_choice_01.php` | The overload the compiler picks for 220 direct calls, or `runtime` when it leaves the choice to the binder (106 of 220). New `/*{overload:...}*/` annotation in `DiagnosticTest.cs`. | **Characterization** (PeachPie today). |
| ScriptTests `tests/overloads/lib_overloads.php`, `lib_overloads_strict.php` | 903 calls each to the type-differing functions and classes (`generate.py`): argument kind × direct call, untyped variable, `$f()`/`new $c`, `call_user_func`; non-strict and strict file. | **PHP 8.4.23.** Known failures today: 154 and 195 of 903 lines differ. |
| ScriptTests `tests/overloads/crash_*.php` (7 files) | Calls left out of `lib_overloads*.php` because PeachPie crashes on them (see section 6). | **PHP 8.4.23.** All 7 fail today. |

I didn't generate 7.4 expect files. The choice itself doesn't depend on the language version, but PHP 7.4 prints warnings and returns `NULL` where 8.4 throws, so the outputs would differ. If wanted, that's a follow-up.

**Not covered by the Runtime and Script tests:** the 12 type-differing sets outside Peachpie.Runtime and Peachpie.Library, or inherited from .NET: `mysqli_connect`, `mysql_connect`, `ValidConnection` (MySql/MsSql), `Attribute::GetCustomAttribute`, `GetCustomAttributes`, `IsDefined` (inherited from `System.Attribute`), `DOMXPath::registerPhpFunctions`, `PDO::HandleError`, `SplDoublyLinkedList::GetNodeAtIndex`, `XSLTProcessor::importStylesheet`, `registerPHPFunctions`, `setParameter`. They are in `overloads.md`.

## 3. Today's mechanisms and how they map onto `ConversionRank`

**Compiler, call overloads (`Symbols/OverloadsList.cs`).** It filters by argument count and returns an overload only on an exact type-mask match ("TODO: cost of args convert operation"); otherwise it emits a runtime call site. `ConvCost` isn't involved.

**Compiler, `Semantics/Conversions.cs` `ConvCost`.** Used only by `ResolveOperator`, to pick an operator or conversion method by name (`ResultTypeBinder` operators, `IsEmpty`, `offsetExists`, and the remaining fallback lookups for implicit/explicit/strict conversions). It isn't used for call overloads. Proposal: replace the cost with the resolver's rank where these lookups remain (identity → `Identity`, reference/implicit numeric → `Lossless`, user-defined implicit → `Lossless`, explicit → `Cast`), and drop the bool +128 and the ×2 for explicit. That's part of removing `ConvCost`, but it doesn't change call overload choice.

**Runtime (`Dynamic/OverloadBinder.cs`, `ConvertExpression.BindCost*`).** Each candidate gets a `ConversionCost`: the bitwise OR of per-argument costs plus arity flags. The per-argument part is a constant for CLR-typed arguments and evaluated per value for `PhpValue`. The lowest value wins.

| `ConversionCost` | `ConversionRank` / arity |
|---|---|
| `Pass` | `Identity` |
| `PassCostly`, `ImplicitCast` | `Lossless` |
| `LoosingPrecision`, `Warning` | `Coercive` (PHP converts, maybe with a deprecation) or `Cast` |
| `NoConversion`, `Error` | `None` |
| `DefaultValue`, `TooManyArgs`, `MissingArgs` | not a rank: the arity component, compared first in the proposal |

The per-value part becomes one table keyed by `PhpTypeCode` × target, filled from the shared resolver (`ConversionResolver.Resolve(clrTypeOfTypeCode, target, CoerceInternal).Rank`), as design section 2.6 says.

Two consequences of today's OR-ed flags that the proposal changes:
- `MissingArgs` (64) is smaller than `NoConversion` (128). So an overload with a missing mandatory argument beats one with the right count whose conversion fails. Example: `count_chars(true, 5)` chooses the one-parameter `count_chars(PhpString)` and drops the mode.
- Flags don't add up, so one bad conversion counts as much as several.

**`Symbols/OverrideHelper.cs` `ConversionCost`.** A copy of the enum, used to match PHP methods to the CLR methods they override or implement, and by `SynthesizedCtorSymbol` to match constructors. It compares parameter types, not argument values, and decides which CLR method a PHP method overrides. Changing it changes emitted metadata, so I propose to leave it out of 4b. It could later use the resolver's rank for the "is this parameter type convertible" test only.

## 4. Proposed ranking

The reference model is `OverloadRankingProposalTest` in Runtime.Tests. It isn't used by PeachPie. Per candidate:

1. **Arity first:** the count fits (mandatory..all, or a params array) < too many arguments < missing mandatory arguments. PHP reports a wrong count as `ArgumentCountError` and a wrong type as `TypeError`, so a fitting count wins even when a conversion would fail. (My first model put "all arguments convert" before arity, like today's flags. It produced 75 regressions against 69 fixes, mostly `implode("abc")` and `strtr("abc", 5)` switching to an overload with a missing argument.)
2. Candidates whose arguments all convert (no `None`).
3. The worst argument rank, then how many arguments have it.
4. Not expanding a params array, fewer defaults used, fewer parameters, declaration order.

Each argument's rank comes from the shared resolver in `CoerceInternal` mode. For a `PhpValue` argument it uses the CLR type of its type code; for an alias, the value's. It's lowered to `None` where PHP rejects every value of that type: array or object to a scalar, a scalar to an array or class, null to an array, class or callable. The resolver has no plan today for `IPhpCallable`, `byte[]` and a class instance to `PhpValue`; the model assumes ranks for them (`Rank` in the test). The choice doesn't depend on `strict_types`; the conversion after it does.

## 5. What would change

Full table: `would-change.md`, generated by `proposal_table.py` from the Runtime test's output and PHP 8.4.23.

> The numbers in this section are from the report as merged (4a15d37a0). `would-change.md` and `compile-vs-runtime.md` were regenerated after step 1 (crash fixes): 523 changed calls (fixed 117, regression 28, both match 113, both differ 159, not run 106); 34 compile-time/runtime disagreements.

- **Changed calls:** 588 of 1560 (780 calls × 2 paths): 275 on the `PhpValue` path (66 of them throw at bind time today) and 313 on the typed path (145 throw at bind time today).
- **Effect:** each changed call of a static function was run twice with today's binder and conversions, once with all overloads and once with only the proposed one, and both results were compared with PHP's result for the same arguments.

| Class | Calls |
|---|---:|
| Fixed (proposed matches PHP, today doesn't) | 152 |
| Regression (today matches PHP, proposed doesn't) | 27 |
| Both match PHP | 95 |
| Both differ from PHP | 200 |
| Not run (instance methods and constructors: iterators, `DatePeriod`, Reflection, `ZipArchive`) | 114 |

Caveats:
- "Result proposed" uses today's conversions after the choice, so it shows the effect of the choice alone.
- Arguments at positions that aren't varied are simple fillers (5, 5.5, true, `"x"`, `[]`, `"strlen"`, null), so some calls are odd, such as `count_chars(..., 5)` with an invalid mode.
- `setcookie`, `setrawcookie` and the `session_*` functions run in an empty context; PHP runs them in the CLI.

**What the fixes are:**
- **Bind-time .NET exceptions** (`NotImplementedException: costof(...)` for a literal null or object, `ArgumentException` from `is_callable` called dynamically) become results or `TypeError`.
- **Values PHP rejects:** `call_user_func('implode', new stdClass)` (also `join`, and a reference to an int) returns `""` today; under the proposal it throws `TypeError`, as in PHP. The same goes for `implode(true)` and `strtr("abc", true)` on a call site the compiler leaves to the runtime.
- **Valid arguments that get a wrong result or a wrong `TypeError` today:**

| Call | Today | Proposed and PHP 8.4 |
|---|---|---|
| `call_user_func('max', 5.5, 5)` | `int(5)` | `float(5.5)` |
| `call_user_func('max', true, 5)` | `int(5)` | `true` |
| `call_user_func('max', "5", 5)` | `int(5)` | `"5"` |
| `setcookie("x", "x", 5)` and `setrawcookie`, expiry int, float or numeric string | `TypeError` (the `$options` array overload) | `false` |
| `strip_tags("x", [1, 2])` via `$f()` | `TypeError` | `"x"` |
| `stream_is_local($r)`, `$r` a reference to `5` | `TypeError` | `true` |
| `call_user_func('substr_replace', "x", "x", null)` | `"xx"` | `"x"` |
| `is_callable(...)` via `$f()` or `call_user_func` | `ArgumentException` | `false`/`true` |

**The 27 regressions, by cause.** None is in the ranking itself; each needs a fix before or with the switch:

| Cause | Calls | Fix |
|---|---:|---|
| `max(x)`/`min(x)` with one non-array argument: the params overload accepts it, PHP throws `TypeError`. | 12 | Library: `max`/`min(params PhpValue[])` with one argument throws the `TypeError` itself. |
| `min("5", 5)`: PeachPie's `min(params)` returns the first of equal values, PHP returns `int(5)`. | 1 | Library: `min`'s tie order. |
| `count_chars(null)` chooses `count_chars(PhpString)`, which returns `[]` for an empty string where PHP returns 256 zero counts. | 1 | Library: `count_chars(PhpString)` for an empty string. |
| `count_chars(array or object, 5)` chooses `count_chars(byte[], int)`; today's conversion to `byte[]` returns null or throws `InvalidOperationException` instead of `TypeError`. | 4 | Conversions: a `byte[]` plan in the resolver that throws `TypeError`. |
| `session_set_save_handler("strlen", [1, 2] or an object, ...)` with 6 or 9 arguments chooses the `IPhpCallable` overload; today's conversion doesn't validate the callable. | 4 | #1238 (callable validation, group 6). |
| `substr_replace(null, "x", 5)` chooses `(string, string, int, int=)`; today's null-to-string conversion gives a null string and the library throws `NullReferenceException`. | 1 | Conversions: null to `string` gives `""` in `CoerceInternal` (#1238). |
| `substr_replace("x", "x", 5, $length)` with a string, array or object length chooses the `PhpValue` overload, which accepts it; PHP throws `TypeError`. | 4 | Library: the `PhpValue` overload validates `$length` (`array\|int\|null`). |

**"Both differ"** (200) are calls where PeachPie differs from PHP whichever overload it picks. Most come from the library bodies (for example `mb_strpos` with a null or bool needle) or from conversions that groups 6 to 8 of the failing-test list cover. They don't depend on 4b.

**Per routine:**

| Routine | Fixed | Regression | Both match | Both differ | Not run |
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
| class methods (9 sets) | – | – | – | – | 114 |

## 6. Disagreements and crashes found today

**Compile time vs runtime** (`compile-vs-runtime.md`, from `compile_vs_runtime.py`). Of the 102 annotated direct calls the compiler binds itself, 36 choose a different overload than the runtime binder would for the same CLR-typed call site:
- `count_chars(5, 1)`: the compiler picks `(byte[], int)`, the runtime picks `(PhpString)`.
- `mb_strpos(x, "a")`: the compiler picks `(string, string, int=)`, the runtime picks `(PhpValue, PhpValue, int, string)`.
- `range(5, 3)`: the compiler picks `(long, long)`, the runtime picks `(PhpValue, PhpValue)`.
- `implode`, `strtr` and `is_callable` with null, bool or object.

The same PHP call can behave differently depending on whether the compiler binds it directly or leaves it to the runtime. Under the proposal both use one ranking, and this file should list no disagreements.

**Crashes** (PHP code can't catch them), covered by `tests/overloads/crash_*.php`:
1. `abs`, `max`, `min`, `range`, `substr_replace` with a literal `null` or an object in a direct call: `NotImplementedException: costof(System.Object -> ...)` from the binder.
2. `implode(null)`, `join(null)`, `strtr("abc", null)`: `ArgumentException`.
3. `is_callable(...)` through `$f()` or `call_user_func`: `ArgumentException: Argument must be array`.
4. `is_callable(true)` or `is_callable(5.5)` in a direct call: compile error ("Boolean cannot be converted to a class of type IPhpCallable").
5. `mb_str_split(null)`, `substr_replace(null, ...)`, `new CachingIterator(null)`, `max(null)`/`min(null)` dynamically: `NullReferenceException`.
6. `new DatePeriod($start, $interval, null)`: picks the `DateTimeInterface $end` overload and throws `ArgumentNullException`.

## 7. Risk and staging

**Risk for production users.** Most changed calls pass arguments PHP rejects: they get a `TypeError` instead of a .NET exception or a silently wrong value. Calls with valid arguments change only in the cases in the table in section 5: `max`/`min` with mixed scalar types through `$f()` or `call_user_func` (today truncated to int), `setcookie`/`setrawcookie` with an expiry (today `TypeError`), `strip_tags` with an array, `stream_is_local` with a reference, `substr_replace` with a null start dynamically, and `is_callable` called dynamically. Each moves to PHP's result. Code that relies on today's wrong result would see a change.

Class constructors and methods (114 calls) weren't run, so their effect is unknown until stage 4b runs them.

**Staging proposal** (each step a separate PR against `feature/conversions`, with `OverloadChoiceToday`'s table diff reviewed):
1. **Crashes only:** give every argument/parameter pair a rank in `BindCost*` (no `NotImplementedException`), and fix the null-to-`PhpArray`, `is_callable` and `DatePeriod` cases. This changes only calls that crash today.
2. **Library fixes behind the 27 regressions:** `max`/`min` single argument and tie order, `count_chars(PhpString)`, `substr_replace` length validation. These change no overload choice.
3. **Runtime ranking switch:** resolver ranks with arity first, per-value table by `PhpTypeCode`. Gate: the would-change table has no regressions, and the `lib_overloads*` failures go down.
4. **Compiler:** `OverloadsList` uses the same ranking for statically typed arguments, and leaves the call to the runtime when the choice depends on the value. Gate: `compile-vs-runtime.md` shows no disagreements.

Steps 3 and 4 depend on #1238 (callable validation, null to string) for the 5 regressions it covers. It could go in with them, or before them.

## Files

- `tools/OverloadInventory/`: `Program.cs` (inventory), `overloads.md`, `proposal_table.py`, `would-change.md`, `compile_vs_runtime.py`, `compile-vs-runtime.md`, this report.
- `src/Tests/Peachpie.Runtime.Tests/OverloadRanking.Tests.cs`, `OverloadRanking.Expected.cs`, `OverloadRankingProposal.cs`.
- `src/Tests/Peachpie.DiagnosticTests/DiagnosticTest.cs`, `OperationSelector.cs` (overload annotation), `tests/overload_choice_01.php`.
- `tests/overloads/`: `generate.py`, `lib_overloads*.php`/`.expect`, `crash_*.php`/`.expect`.
