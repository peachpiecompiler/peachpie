using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Pchp.Core;

namespace Peachpie.AspNetCore.Web
{
    /// <summary>
    /// ASP.NET Core application middleware handling requests to compiled PHP scripts.
    /// </summary>
    internal sealed class PhpHandlerMiddleware
    {
        readonly RequestDelegate _next;
        readonly PhpRequestHost _host;
        readonly PathString _prefix;

        public PhpHandlerMiddleware(RequestDelegate next, IWebHostEnvironment hostingEnv, IServiceProvider services, PhpHandlerConfiguration configuration)
        {
            if (hostingEnv == null)
            {
                throw new ArgumentNullException(nameof(hostingEnv));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _next = next ?? throw new ArgumentNullException(nameof(next));
            _prefix = configuration.PathPrefix;

            if (_prefix.Value == "/")
            {
                _prefix = PathString.Empty;
            }

            _host = new PhpRequestHost(hostingEnv, services, configuration);
        }

        public Task InvokeAsync(HttpContext context)
        {
            if (string.IsNullOrEmpty(_prefix.Value) || context.Request.Path.StartsWithSegments(_prefix))
            {
                var script = RequestContextCore.ResolveScript(context.Request, out var path_info);
                if (script.IsValid)
                {
                    return _host.RunScriptAsync(context, script, path_info, prepareServer: false);
                }
            }

            //
            return _next(context);
        }

    }

    /// <summary>
    /// Middleware configuration.
    /// </summary>
    internal class PhpHandlerConfiguration
    {
        /// <summary>
        /// Prefix of request paths to be processed by the middleware.
        /// Can be <c>default</c> (empty) which means the middleware handled all requested PHP scripts.
        /// </summary>
        public PathString PathPrefix { get; set; }

        /// <summary>
        /// Configure context and options callback.
        /// Can be <c>null</c>.
        /// </summary>
        public Action<Context> ConfigureContext { get; set; }

        /// <summary>
        /// Old options object to be applied to the middleware options.
        /// Can be <c>null</c>.
        /// </summary>
        public PhpRequestOptions LegacyOptions { get; set; }

        /// <summary>
        /// Gets or sets physical path used as root of the PHP scripts.
        /// </summary>
        public string RootPath { get; set; }
    }
}
