## Testing Peachpie Platform

Peachpie is continuously tested on build servers. Before any contribution, run the tests locally in order to avoid unnecessary pull requests.

### Prerequisites

1. The .NET SDK used to build the solution (see [Building PeachPie](Building-Peachpie.md)) and the .NET 6 runtime: test projects target `net6.0`.
2. Nothing else. A local `php` is **not** needed: `Peachpie.ScriptTests` compares PeachPie's output with expected files checked in next to each test script, produced by real PHP (see [tests/readme.md](../tests/readme.md)).

### Running tests on shell

Test projects are in `./src/Tests`. Each subdirectory contains a test project. Run them one at a time with `dotnet test`, for example from the repository root:

```shell
dotnet test ./src/Tests/Peachpie.Runtime.Tests
dotnet test ./src/Tests/Peachpie.DiagnosticTests
dotnet test ./src/Tests/Peachpie.ScriptTests
```

On a machine with little memory, add `-m:1 -nodeReuse:false -p:UseSharedCompilation=false` and run `dotnet build-server shutdown` afterwards.

The output ends with the totals, for example:

```
Passed!  - Failed:     0, Passed:    57, Skipped:     0, Total:    57, Duration: 9 s - Peachpie.DiagnosticTests.dll (net6.0)
```

The test assemblies are built to `src/Tests/<project>/bin/Debug/net6.0/`.

`Peachpie.ScriptTests` has known failures, listed in `tests/known-failures.txt`. A change must not add failures to that list; see [CONTRIBUTING.md](../CONTRIBUTING.md).

### Running tests in Visual Studio

After opening `./Peachpie.sln`, the test projects are placed within `Tests` solution folders. Build contained projects and use `Test Explorer` to run and debug test cases.
