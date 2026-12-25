# ASP.NET Core script runner tests

```sh
dotnet test src/Tests/Peachpie.AspNetCore.Web.Tests --verbosity normal
```

Build with the .NET 9 SDK and run both targets on their actual .NET 6 and .NET 9
runtimes (including Microsoft.AspNetCore.App); do not substitute major-version
roll-forward. The tests use an in-memory ASP.NET Core TestServer and compile their PHP
fixtures with the source compiler. No published PeachPie SDK packages, listening
ports, native libraries or external services are needed. The compiler's
`/autoload:files` option marks the autoload fixture as Composer's `autoload.files` does.

The timeout and early-finish fixtures enter a managed test gate. Before releasing it,
the tests assert that the awaiting handler has disposed the context, invoked shutdown
once, closed a file-backed session and deleted a real uploaded temporary file. The
worker has not yet left its gate. A separate test checks the default ASP.NET Core
session commit. These assertions characterize the existing cleanup boundary; they do
not establish that concurrent context use during disposal is safe. Every gate has a
deadline and is released in a finally block.

Other lifecycle cases cover normal completion, exit, handled and unhandled exceptions,
request callback failures, shutdown exceptions, and slow shutdown crossing the request
deadline without changing Finished into Timeout. Shared-host tests check initialization
once in either resolution order, explicit registration conflicts, startup rejection of
mixed legacy options, middleware-local roots and callbacks, provider isolation and the
existing middleware server/callback order. Runner server overrides retain their own
initialization order.
