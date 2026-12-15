# Running an already resolved PHP script

Use `IPhpScriptRunner` when an ASP.NET Core host has already selected and authorized a
compiled PHP script. Unlike `UsePhp`, the runner does not resolve the request path,
look for source files, try a default document, or fall through to another handler.

## Registration and use

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Pchp.Core;
using Peachpie.AspNetCore.Web;
using System.Collections.Generic;

// During service registration:
services.AddPhpScriptRunner(new PhpRequestOptions { RootPath = documentRoot });

// In the host's request handler, after authorization:
var runner = httpContext.RequestServices.GetRequiredService<IPhpScriptRunner>();
var script = Context.TryGetDeclaredScript("dir/index.php");
await runner.RunAsync(httpContext, script, new PhpScriptRunOptions
{
    ScriptName = "/public/index.php",
    PathInfo = "/extra",
    ServerVariables = new[] { new KeyValuePair<string, string>("REMOTE_USER", "alice") },
});
```

`AddPhpScriptRunner` registers one DI host per application service provider. The runner
and default or prefix-only `UsePhp` middleware resolve that same host: script assembly
loading and global Configure/PostConfigure delegates run once, regardless of which
entry point resolves it first. Resolve the runner before looking up a script so the
configured script assemblies have been loaded. `AddPhp` can still be used for its
existing context-accessor services.

Configure shared root, encoding, assemblies and request callbacks at the first
`AddPhpScriptRunner(options)` registration, with `ConfigurePhp` for global settings.
Repeated registrations are idempotent when options are omitted or the same options
instance is supplied; different explicit options throw `ArgumentException`.

With the runner registered, use `app.UsePhp()` or
`app.UsePhp(prefix, configureContext, rootPath)`. The latter's root and callback stay
local to that middleware: its callback runs after shared request callbacks and before
the request timer is set, and its root is resolved against the shared root. They do
not change the runner or other middleware. Passing non-null `PhpRequestOptions` to
`UsePhp` in this mixed configuration is rejected at application startup; move those
shared settings to `AddPhpScriptRunner` instead. Applications using only `UsePhp`
retain their existing per-middleware initialization and legacy options.

`Context.TryGetDeclaredScript` takes a document-root-relative path **without a leading
slash, using `/` separators**, for example `dir/index.php`. Invalid script descriptors
cause `RunAsync` to throw `ArgumentException` before creating a context or starting the
response. A null HTTP context causes `ArgumentNullException`.

The PHP root defaults to the host's web root, or content root when the web root is
absent. Set `RootPath` to the host's document root; `SCRIPT_FILENAME` defaults to that
root plus the compiled script path. `ScriptFilename` overrides that server variable
without changing the PHP root or selecting a different script.

## Request contract

The runner leaves `HttpRequest.Path`, `PathBase` and `QueryString` unchanged. Normal
request superglobals describe the original request. The supplied descriptor alone
determines which script executes.

`ScriptName` overrides `SCRIPT_NAME`, and `PHP_SELF` is `ScriptName + PathInfo`, without
prepending `PathBase`. Without an override, the existing defaults are preserved:
`SCRIPT_NAME` is the compiled script path prefixed with `/`, and `PHP_SELF` appends
`PathInfo`. Null `PathInfo` means no `PATH_INFO` entry.

The initialization order is:

1. Create the PHP context and its ordinary server variables.
2. Set script defaults, `ScriptName`, `ScriptFilename` and `PathInfo`.
3. Apply `ServerVariables`, which may override any server entry.
4. Invoke `Configure` for per-request settings, such as PHP configuration.
5. Invoke the configured `BeforeRequest` and `RequestStart` callbacks in their existing
   registration order. These callbacks can inspect and change the host's values.
6. Execute Composer autoload files and the selected script on the shared worker path.

The existing `UsePhp` callback order is preserved: callbacks run before script server
variables are set by `ProcessScript` on the worker. At callback time `SCRIPT_NAME`,
`SCRIPT_FILENAME` and `PHP_SELF` are null placeholders and `PATH_INFO` has not yet
been added. `ProcessScript` then sets `SCRIPT_NAME`, `SCRIPT_FILENAME`, `PHP_SELF`
and non-null `PATH_INFO`, overwriting callback edits to those entries. The runner's
earlier initialization above is specific to the runner. Script lookup,
default documents, path-prefix handling and fall-through remain unchanged.

Exit status, PHP exception handlers and unhandled exception propagation use the same
code as `UsePhp`. The existing request time limit is applied after request configuration.
An unhandled exception propagates to the ASP.NET Core host; its exception middleware
is responsible for an HTTP error response.

Both entry points retain the existing `UsePhp` cleanup boundary. The awaiting handler
owns the context in a `using` scope. On normal completion the worker signals Finished
before disposal; the handler checks a captured script exception first, then throws `TimeoutException`
for a timeout. Leaving the scope disposes the context on Finished, early completion
or timeout, and on initialization or execution failure. A script that finishes before
the deadline does not become a timeout while shutdown callbacks are running.

When PHP calls `fastcgi_finish_request()`, output is flushed and subsequent output is
discarded. The awaiting handler disposes the context before returning to the HTTP
pipeline, even if the PHP worker is still running. A request timeout likewise starts
cleanup without stopping or cancelling the worker. This preserves the existing
concurrent-disposal limitation; it does not make continued context use safe. Do not
rely on request-scoped services after the HTTP request has ended.

Disposal runs shutdown callbacks, registered disposables, session close and output
finalization, and attempts to delete registered upload temporary files in a finally
block. A blocked shutdown callback can delay later cleanup, a throwing callback can
skip session close, and temporary-file deletion is best effort. This API does not
guarantee worker termination or resource release at an absolute deadline.

The runner can be shared across requests. Use a separate `PhpScriptRunOptions` instance
per request and do not mutate its collections while execution is in progress. Call it
once for a fresh HTTP request, as an alternative to handling that request with `UsePhp`.

## Security

Authorization belongs to the host. Supply only a compiled script the caller is allowed
to execute. The runner never serves PHP source or chooses a replacement script.

`ServerVariables` contains **host-trusted values**. Do not copy request headers into it
indiscriminately: prevent `HTTP_PROXY`/httpoxy and CGI header-name collisions, and only
set authentication variables after validating the caller's identity. Server variable
names and values do not authorize or change the supplied script descriptor.
