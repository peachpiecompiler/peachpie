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

The singleton shares host initialization with `UsePhp`: script assembly loading,
encoding, root path, global configuration, logging and request callbacks. Resolve it
before looking up a script so the configured script assemblies have been loaded.
`AddPhp` can still be used for its existing context-accessor services.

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

The existing `UsePhp` path also makes script server variables available before its
request callbacks, and preserves edits made by those callbacks. Script lookup, default
documents, path-prefix handling and fall-through remain unchanged.

Exit status, PHP exception handlers and unhandled exception propagation use the same
code as `UsePhp`. The existing request time limit is applied after request configuration.
An unhandled exception propagates to the ASP.NET Core host; its exception middleware
is responsible for an HTTP error response.

When PHP calls `fastcgi_finish_request()`, `RunAsync` completes and the HTTP pipeline
may finish the response. PHP continues on its worker, which owns context disposal and
shutdown callbacks when execution finally ends. The request time limit also completes
the HTTP operation without disposing a still-running worker's context. This does not
cancel PHP execution. The host must keep services needed by continuing PHP code alive;
in particular, do not rely on request-scoped services after the HTTP request has ended.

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
