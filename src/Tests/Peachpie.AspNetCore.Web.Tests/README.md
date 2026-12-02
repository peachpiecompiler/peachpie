# ASP.NET Core script runner tests

```sh
dotnet test src/Tests/Peachpie.AspNetCore.Web.Tests --verbosity normal
```

Use the same SDK installation as the repository's CI (the .NET 6 runtime and .NET 9
SDK). The tests use an in-memory ASP.NET Core TestServer and compile their PHP fixtures
with the source compiler. No published PeachPie SDK packages, listening ports, native
libraries or external services are needed. The compiler's `/autoload:files` option
marks the autoload fixture exactly as Composer's `autoload.files` does.

The early-finish and timeout fixtures wait on a temporary file gate. The tests first
observe HTTP completion while the PHP context remains alive, then release the worker
and observe its shutdown callbacks and disposal. A fixture deadline prevents an
unreleased gate from leaving a worker running indefinitely.
