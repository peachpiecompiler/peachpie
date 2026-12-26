# Working in this repository

PeachPie compiles PHP to .NET assemblies (Roslyn based compiler, runtime and PHP libraries). This file is for anyone changing the code, people and coding agents alike.

## Build and test

- SDKs: CI installs the .NET 6 and .NET 9 SDKs (`.github/workflows/dotnet.yml`). The newest SDK builds; all projects target `net6.0`, so tests need the .NET 6 runtime. There is no `global.json`.
- No local `php` is needed: tests compare with expected files checked in next to each script.
- Keep memory use low (containers, small machines): build one project at a time and turn off build servers and node reuse.

```shell
dotnet build src/Peachpie.Runtime -m:1 -nodeReuse:false -p:UseSharedCompilation=false
dotnet test src/Tests/Peachpie.Runtime.Tests -m:1 -nodeReuse:false -p:UseSharedCompilation=false
dotnet build-server shutdown
```

- The one test command: `build/test.sh` (Windows: `build/test.ps1`). It runs `Peachpie.Runtime.Tests`, `Peachpie.DiagnosticTests` and `Peachpie.ScriptTests` and compares the ScriptTests failures with `tests/known-failures.txt`. It succeeds only when the first two pass and the failing set equals the list: a new failure and a listed test that now passes both fail the run.
- One script: compile and run a single `tests/**/*.php` the way ScriptTests does and print its output (the bytes compared with the expected file). Build once, then run with `--no-build --no-launch-profile`, so build messages and the launch profile line do not get mixed into the script's output:

```shell
dotnet build src/Tests/Peachpie.Test -m:1 -nodeReuse:false -p:UseSharedCompilation=false
dotnet run --no-build --no-launch-profile --project src/Tests/Peachpie.Test -- tests/strings/concat_001.php --lang 7.4
```

  `--lang X.Y` compiles for that language version, as for a `name.lang-X.Y.expect` file (the example prints `concat_001.lang-7.4.expect` byte for byte); without it the default (PHP 8.4) is used, as for `name.expect`. Exit codes: 0 the script ran; 1 an exception left the script (compile error, uncaught PHP exception or .NET exception), printed on stderr with its type and message after the output so far; 2 file not found or bad arguments. Rebuild after changing the compiler, runtime or libraries.
- CI: GitHub Actions (`.github/workflows/dotnet.yml`, Linux) runs `Peachpie.Runtime.Tests` and `Peachpie.DiagnosticTests` only. Azure Pipelines (`azure-pipelines.yml`, Windows) runs `build/test.ps1`, so ScriptTests are checked there against `tests/known-failures.txt`.

## Rules for every change

- Work on a branch and open a pull request. Never commit to `master`. Never merge yourself.
- Never weaken, skip or delete a test to make it pass. A test that fails honestly stays, and is listed in `tests/known-failures.txt` with an issue.
- Expected files come from real PHP of the matching version (`tests/make-expect.py`; versions in [tests/readme.md](tests/readme.md)), never written by hand. Test runs never need a local `php`.
- PeachPie should behave as PHP does. Check php-src before accepting a different behaviour.
- New public members (runtime, libraries, compiler API) are listed at the top of the pull request and need the architect's approval.
- A change on a hot path reports its cost on the successful path: IL before/after and a benchmark (`src/Tests/Benchmarks`).
- Problems found on the way and not fixed are reported in the pull request, so they get an issue.

## Adding a test

See [tests/readme.md](tests/readme.md): `tests/<area>/<name>.php` plus `<name>.expect` (and `<name>.lang-X.Y.expect` for an older language level), generated with `tests/make-expect.py`.

## Pull request description

Use the sections of `.github/pull_request_template.md`:
What changed / Behaviour changes for existing applications / New public API / Tests (numbers against the base, new failures, now passing) / Not done / Found and not fixed.

## Map

- `src/Peachpie.CodeAnalysis/` - the compiler. Stages, in order (see `Compilation/SourceCompiler.cs`):
  1. parse: `Syntax/` (parser package `Devsense.Php.Parser`);
  2. bind: `Semantics/` (`SemanticsBinder.cs`; control flow graph in `Semantics/Graph/`);
  3. type analysis: `FlowAnalysis/`;
  4. resolve operators and result types: `FlowAnalysis/Passes/ResultTypeBinder.cs`;
  5. rewrite: `FlowAnalysis/Passes/TransformationRewriter*.cs`;
  6. diagnostics: `FlowAnalysis/Passes/DiagnosticWalker*.cs`;
  7. emit IL: `CodeGen/` (`CodeGen/Graph/` emits bound nodes).
  Symbols in `Symbols/` (PHP source symbols in `Symbols/Php/` and `Symbols/Source/`), command line in `CommandLine/`.
- `src/Peachpie.Runtime/` - runtime (`Pchp.Core`): `PhpValue`, `PhpArray`, `PhpString`, `Context`, `Operators.cs`, `Conversions.cs`; dynamic call binding in `Dynamic/`.
- `src/Peachpie.Library*/`, `src/PDO/` - PHP functions and extensions. `src/Peachpie.Library.Scripting/` compiles scripts at run time (used by ScriptTests).
- `src/Peachpie.NET.Sdk/` - MSBuild SDK; `src/Peachpie.App/` - package referencing the runtime and libraries.
- `src/Tests/`:
  - `Peachpie.Runtime.Tests` - C# unit tests of the runtime;
  - `Peachpie.DiagnosticTests` - PHP files in `tests/` with expected diagnostics and types annotated inline (`/*!PHP0000!*/`, `/*|type|*/`);
  - `Peachpie.ScriptTests` - runs every `tests/**/*.php` and compares its output with the expected files;
  - `Peachpie.App.Tests`, `Peachpie.NET.SdkTests`, `Benchmarks` (BenchmarkDotNet).
- `tests/` - the PHP scripts and expected output for ScriptTests.
- `docs/` - building and testing guides.
