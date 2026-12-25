#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Pchp.Core;

namespace Peachpie.AspNetCore.Web
{
    /// <summary>Runs an already resolved, compiled PHP script with the UsePhp request lifecycle.</summary>
    /// <remarks>
    /// No path resolution, filesystem lookup, default-document fallback or fall-through is performed.
    /// Only compiled scripts run. The host is responsible for authorization.
    /// Resolve the script using <see cref="Context.TryGetDeclaredScript"/> with its documented relative path: no leading slash, using '/' separators (for example, "dir/index.php").
    /// </remarks>
    public interface IPhpScriptRunner
    {
        /// <summary>Runs the specified compiled script without interpreting or changing the request URL.</summary>
        /// <remarks>
        /// Runner settings are applied before RequestStart/BeforeRequest handlers.
        /// As with UsePhp, the awaiting handler disposes the context before this task completes,
        /// including on fastcgi_finish_request() or timeout while the PHP worker may still be running.
        /// This preserves the existing concurrent-disposal limitation; it does not stop the worker.
        /// Shutdown callbacks can delay cleanup or throw, and upload deletion is best effort.
        /// </remarks>
        /// <param name="httpContext">The current HTTP request.</param>
        /// <param name="script">A valid descriptor from <see cref="Context.TryGetDeclaredScript"/>; see that method's documented path convention.</param>
        /// <param name="options">Optional host-trusted per-request settings.</param>
        /// <exception cref="ArgumentNullException"><paramref name="httpContext"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="script"/> is invalid. The response has not been started.</exception>
        /// <exception cref="TimeoutException">The request time limit elapsed.</exception>
        Task RunAsync(HttpContext httpContext, Context.ScriptInfo script, PhpScriptRunOptions? options = null);
    }

    /// <summary>Host-trusted settings for one resolved PHP script request.</summary>
    public sealed class PhpScriptRunOptions
    {
        /// <summary>PATH_INFO split by the host; null means none. Appended to SCRIPT_NAME to form PHP_SELF.</summary>
        public string? PathInfo { get; set; }

        /// <summary>
        /// Overrides SCRIPT_NAME. PHP_SELF is this value + PathInfo; PathBase is not prepended (Apache + PHP).
        /// Without an override, the default is the compiled script's URL path.
        /// </summary>
        public string? ScriptName { get; set; }

        /// <summary>Overrides SCRIPT_FILENAME. The default is RootPath + the compiled script path.</summary>
        public string? ScriptFilename { get; set; }

        /// <summary>
        /// Host-trusted SERVER entries, applied after script defaults and before Configure and RequestStart/BeforeRequest.
        /// They may override defaults. Do not blindly copy untrusted request headers into this collection.
        /// </summary>
        public IReadOnlyList<KeyValuePair<string, string>>? ServerVariables { get; set; }

        /// <summary>Configures the context after SERVER entries, before RequestStart/BeforeRequest handlers.</summary>
        public Action<Context>? Configure { get; set; }
    }

    internal sealed class PhpScriptRunnerRegistration
    {
        internal PhpRequestOptions? Options { get; }

        internal PhpScriptRunnerRegistration(PhpRequestOptions? options) => Options = options;
    }

    internal sealed class PhpScriptRunner : IPhpScriptRunner
    {
        readonly PhpRequestHost _host;

        internal PhpScriptRunner(PhpRequestHost host) => _host = host;

        public Task RunAsync(HttpContext httpContext, Context.ScriptInfo script, PhpScriptRunOptions? options = null)
        {
            if (httpContext == null) throw new ArgumentNullException(nameof(httpContext));
            if (!script.IsValid) throw new ArgumentException("The script must be a valid compiled PHP script.", nameof(script));
            return _host.RunScriptAsync(httpContext, script, options?.PathInfo, prepareServer: true, options: options);
        }
    }
}
