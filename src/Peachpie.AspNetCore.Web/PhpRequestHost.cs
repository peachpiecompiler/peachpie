using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyModel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pchp.Core;
using Pchp.Core.Utilities;
using Pchp.Library;

namespace Peachpie.AspNetCore.Web
{
    /// <summary>
    /// Shared PHP host setup and request lifecycle.
    /// </summary>
    internal sealed class PhpRequestHost
    {
        sealed class PhpOptions : IPhpOptions
        {
            readonly IPhpConfigurationService _globalconfiguration;

            public PhpOptions(IPhpConfigurationService globalconfiguration = null)
            {
                _globalconfiguration = globalconfiguration ?? Context.DefaultPhpConfigurationService.Instance;
            }

            public Encoding StringEncoding { get; set; } = Encoding.UTF8;

            internal ICollection<Assembly> ScriptAssemblyCollection { get; } = new List<Assembly>();

            public string RootPath { get; set; }

            public event Action<Context> RequestStart;

            public const string DefaultLoggerCategory = "PHP";

            /// <inheritdoc/>
            public string LoggerCategory { get; set; } = DefaultLoggerCategory;

            public void InvokeRequestStart(Context ctx) => RequestStart?.Invoke(ctx);

            IPhpConfigurationService IPhpConfigurationService.Parent => _globalconfiguration;

            public PhpCoreConfiguration Core => _globalconfiguration.Core;

            public IPhpSessionConfiguration Session => _globalconfiguration.Get<IPhpSessionConfiguration>();

            IEnumerator<IPhpConfiguration> IEnumerable<IPhpConfiguration>.GetEnumerator() => _globalconfiguration.GetEnumerator();

            TOptions IPhpConfigurationService.Get<TOptions>() => _globalconfiguration.Get<TOptions>();

            IEnumerator IEnumerable.GetEnumerator() => _globalconfiguration.GetEnumerator();
        }

        readonly string _rootPath;
        readonly string _configuredRootPath;
        readonly PhpOptions _options;

        internal PhpRequestHost(IWebHostEnvironment hostingEnv, IServiceProvider services, PhpHandlerConfiguration configuration)
        {
            if (hostingEnv == null)
            {
                throw new ArgumentNullException(nameof(hostingEnv));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _rootPath = hostingEnv.GetDefaultRootPath();
            _options = new PhpOptions(Context.DefaultPhpConfigurationService.Instance)
            {
                RootPath = _rootPath,
            };
            // legacy options
            ConfigureOptions(_options, configuration.LegacyOptions);

            // sideload script assemblies
            LoadScriptAssemblies(_options);

            // global options
            ConfigureOptions(_options, services);

            // determine application's root path:
            if (_options.RootPath != default && _options.RootPath != _rootPath)
            {
                // use the root path option, relative to the ASP.NET Core Web Root
                _rootPath = Path.GetFullPath(Path.Combine(_rootPath, _options.RootPath));
            }

            // Middleware root overrides must be combined before normalization, as before.
            _configuredRootPath = _rootPath;
            _rootPath = NormalizeRootPath(_rootPath);

            // setup logger
            ConfigureLogger(_options, services.GetService<ILoggerFactory>());

            // TODO: pass hostingEnv.ContentRootFileProvider to the Context for file system functions
        }

        /// <summary>Immutable settings for one middleware, without changing the shared host.</summary>
        internal sealed class MiddlewareOptions
        {
            public string RootPath { get; }
            public Action<Context> ConfigureContext { get; }

            internal MiddlewareOptions(string rootPath, Action<Context> configureContext)
            {
                RootPath = rootPath;
                ConfigureContext = configureContext;
            }
        }

        internal MiddlewareOptions CreateMiddlewareOptions(PhpHandlerConfiguration configuration)
        {
            var rootPath = _configuredRootPath;
            if (configuration.RootPath != null && configuration.RootPath != rootPath)
            {
                rootPath = Path.GetFullPath(Path.Combine(rootPath, configuration.RootPath));
            }

            return new MiddlewareOptions(NormalizeRootPath(rootPath), configuration.ConfigureContext);
        }

        static void ConfigureOptions(PhpOptions options, PhpRequestOptions oldoptions)
        {
            if (oldoptions == null)
            {
                return;
            }

            if (oldoptions.StringEncoding != null)
            {
                options.StringEncoding = oldoptions.StringEncoding;
            }

            if (oldoptions.RootPath != null)
            {
                options.RootPath = oldoptions.RootPath;
            }

            if (oldoptions.ScriptAssembliesName != null)
            {
                foreach (var ass in oldoptions.ScriptAssembliesName)
                {
                    options.ScriptAssemblyCollection.Add(Assembly.Load(new AssemblyName(ass)));
                }
            }

            if (oldoptions.BeforeRequest != null)
            {
                options.RequestStart += oldoptions.BeforeRequest;
            }
        }

        static void ConfigureOptions(PhpOptions options, IServiceProvider services)
        {
            foreach (var configservice in services.GetServices<IConfigureOptions<IPhpOptions>>())
            {
                configservice.Configure(options);
            }

            foreach (var configservice in services.GetServices<IPostConfigureOptions<IPhpOptions>>())
            {
                configservice.PostConfigure(Microsoft.Extensions.Options.Options.DefaultName, options);
            }

            //
            if (options.Session?.AutoStart == true)
            {
                options.RequestStart += ctx =>
                {
                    var httpctx = ctx.HttpPhpContext;
                    if (httpctx != null)
                    {
                        httpctx.SessionHandler?.StartSession(ctx, httpctx);
                    }
                };
            }
        }

        static void ConfigureLogger(IPhpOptions options, ILoggerFactory factory)
        {
            if (factory != null)
            {
                var logger = factory.CreateLogger(options.LoggerCategory ?? PhpOptions.DefaultLoggerCategory);
                if (logger != null && !s_loggerregistered)
                {
                    s_loggerregistered = true;

                    PhpException.OnError += (error, message) =>
                    {
                        switch (error)
                        {
                            case PhpError.Error:
                                logger.LogError(message);
                                break;

                            case PhpError.Warning:
                                logger.LogWarning(message);
                                break;

                            case PhpError.Notice:
                            default:
                                logger.LogInformation(message);
                                break;
                        }
                    };
                }
            }
        }

        /// <summary>flag we have already registered ILogger into PhpException.OnError</summary>
        static bool s_loggerregistered;

        static bool TryLoadDependencyContext(out DependencyContext context)
        {
            context = null;

            try
            {
                // throws `NotSupportedException` when project published as single-file bundle
                // https://github.com/peachpiecompiler/peachpie/issues/1003

                context = DependencyContext.Default;
            }
            catch (NotSupportedException)
            {
            }

            return context != null;
        }

        static bool TryGetEntryAssembly(out Assembly assembly)
        {
            assembly = null;

            try
            {
                assembly = Assembly.GetEntryAssembly();
            }
            catch
            {
            }

            return assembly != null;
        }

        /// <summary>
        /// Loads and reflects assemblies containing compiled PHP scripts.
        /// </summary>
        static void LoadScriptAssemblies(PhpOptions options)
        {
            if (options.ScriptAssemblyCollection.Count != 0)
            {
                foreach (var assembly in options.ScriptAssemblyCollection)
                {
                    Context.AddScriptReference(assembly);
                }
            }
            else if (TryLoadDependencyContext(out var dcontext))
            {
                // import libraries that has "Peachpie.App" as a dependency
                var runtimelibs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "Peachpie.App",
                    typeof(Context).Assembly.GetName().Name, // "Peachpie.Runtime"
                };

                // reads dependencies from DependencyContext
                foreach (var lib in dcontext.RuntimeLibraries)
                {
                    if (lib.Type != "package" && lib.Type != "project")
                    {
                        continue;
                    }

                    if (lib.Name == "Peachpie.App")
                    {
                        continue;
                    }

                    // process assembly if it has a dependency to runtime
                    var dependencies = lib.Dependencies;
                    for (int i = 0; i < dependencies.Count; i++)
                    {
                        if (runtimelibs.Contains(dependencies[i].Name))
                        {
                            try
                            {
                                // assuming DLL is deployed with the executable,
                                // and contained lib is the same name as package:
                                Context.AddScriptReference(Assembly.Load(new AssemblyName(lib.Name)));
                            }
                            catch
                            {
                                //
                            }
                            break;
                        }
                    }
                }
            }
            else if (TryGetEntryAssembly(out var entryass))
            {
                Context.AddScriptReference(entryass);
            }
        }

        /// <summary>
        /// Normalize slashes and ensures the path ends with slash.
        /// </summary>
        static string NormalizeRootPath(string path)
        {
            return string.IsNullOrEmpty(path)
                ? string.Empty
                : CurrentPlatform.NormalizeSlashes(path.TrimEndSeparator());
        }

        /// <summary>
        /// Handles new context.
        /// </summary>
        void OnContextCreated(RequestContextCore ctx, MiddlewareOptions middleware)
        {
            _options.InvokeRequestStart(ctx);
            middleware?.ConfigureContext?.Invoke(ctx);
            ctx.TrySetTimeLimit(GetRequestTimeout(ctx));
        }

        static Exception RequestTimeoutException()
        {
            // Note: FatalError in PHP
            return new TimeoutException();
        }

        /// <summary>
        /// Gets the global request time limit.
        /// </summary>
        static TimeSpan GetRequestTimeout(Context phpctx)
        {
            var seconds = phpctx.Configuration.Core.ExecutionTimeout;

            return seconds <= 0 || Debugger.IsAttached
                ? Timeout.InfiniteTimeSpan
                : TimeSpan.FromSeconds(seconds);
        }

        internal async Task RunScriptAsync(HttpContext context, Context.ScriptInfo script, string path_info, bool prepareServer, PhpScriptRunOptions options = null, MiddlewareOptions middleware = null)
        {
            Debug.Assert(script.IsValid);

            Exception exception = null;

            using var phpctx = new RequestContextCore(context, middleware?.RootPath ?? _rootPath, _options.StringEncoding);

            if (prepareServer)
            {
                // The runner exposes trusted script values before its request callbacks.
                phpctx.AddServerScriptItems(script, path_info, options?.ScriptName, options?.ScriptFilename);
                if (options?.ServerVariables != null)
                {
                    foreach (var item in options.ServerVariables)
                    {
                        phpctx.Server[item.Key] = item.Value;
                    }
                }
                options?.Configure?.Invoke(phpctx);
            }
            OnContextCreated(phpctx, middleware);

            // run the script, dispose phpctx when finished
            // using threadpool since we have to be able to end the request and keep script running
            var task = Task.Run(() =>
            {
                try
                {
                    phpctx.ProcessScript(script, path_info, serverVariablesPrepared: prepareServer);
                }
                catch (Exception e)
                {
                    // unhandled exception
                    // note: task.Exception won't be populated yet, so we can't use it
                    // ref https://github.com/iolevel/wpdotnet-sdk/issues/122
                    exception = e;
                }
                finally
                {
                    phpctx.RequestCompletionSource.TrySetResult(RequestCompletionReason.Finished);
                }
            });

            // wait for the request to finish,
            // do not block current thread
            var reason = await phpctx.RequestCompletionSource.Task;

            if (exception != null)
            {
                // rethrow script exception
                throw exception;
            }
            else if (reason == RequestCompletionReason.Timeout)
            {
                throw RequestTimeoutException();
            }
        }
    }
}
