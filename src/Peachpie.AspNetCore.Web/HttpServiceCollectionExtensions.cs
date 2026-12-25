using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pchp.Core;
using Pchp.Core.Utilities;
using Peachpie.AspNetCore.Web;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Extension methods for configuring HttpContext services.
    /// </summary>
    public static class HttpServiceCollectionExtensions
    {
        /// <summary>
        /// Configures PHP services and configuration options.<br/>
        /// Adds <see cref="IHttpContextAccessor"/>.<br/>
        /// Allows current <see cref="Context"/> to be obtained from current ExecutionContext through <see cref="ContextExtensions.CurrentContext"/>.<br/>
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <param name="configureOptions">Delegate configuring the options. Can be <c>null</c>.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddPhp(this IServiceCollection services, Action<IPhpOptions> configureOptions = null)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            //
            services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();

            ContextExtensions.CurrentContextProvider = () => HttpContextExtension.GetOrCreateContext();

            ConfigurePhp(services, configureOptions);

            //
            return services;
        }

        /// <summary>
        /// Registers a singleton runner for already resolved, compiled PHP scripts.
        /// Shares one DI host, configuration and script assembly loading with default UsePhp middleware.
        /// </summary>
        /// <remarks>
        /// The root defaults to the host's web root, or content root when absent.
        /// Set RootPath to the host's document root. Resolve the runner before calling
        /// Context.TryGetDeclaredScript so that script assemblies have been loaded.
        /// The host is responsible for authorization and trusted server variables.
        /// Configure shared options here when also using UsePhp. Middleware-local root and
        /// callbacks use the prefix overload; passing legacy options to UsePhp is rejected at startup.
        /// Repeated registrations may omit options or supply the same options instance.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="options">Optional PHP host settings.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentException">A repeated registration supplies different explicit options.</exception>
        public static IServiceCollection AddPhpScriptRunner(this IServiceCollection services, PhpRequestOptions options = null)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            var registration = services.FirstOrDefault(service => service.ServiceType == typeof(PhpScriptRunnerRegistration))
                ?.ImplementationInstance as PhpScriptRunnerRegistration;
            if (registration != null && options != null && !ReferenceEquals(registration.Options, options))
            {
                throw new ArgumentException("Configure shared PHP host options in the first AddPhpScriptRunner registration. Repeated registrations must use the same options instance or omit it.", nameof(options));
            }

            services.TryAddSingleton(new PhpScriptRunnerRegistration(options));
            services.TryAddSingleton<PhpRequestHost>(provider => new PhpRequestHost(
                provider.GetRequiredService<IWebHostEnvironment>(), provider,
                new PhpHandlerConfiguration { LegacyOptions = provider.GetRequiredService<PhpScriptRunnerRegistration>().Options }));
            services.TryAddSingleton<IPhpScriptRunner>(provider => new PhpScriptRunner(provider.GetRequiredService<PhpRequestHost>()));

            return services;
        }

        /// <summary>
        /// Configures PHP configuration options.<br/>
        /// </summary>
        public static IServiceCollection ConfigurePhp(this IServiceCollection services, Action<IPhpOptions> configureOptions)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            if (configureOptions != null)
            {
                // add service:
                // IConfigureOptions<IPhpOptions>
                services.Configure(configureOptions);
            }

            return services;
        }

        /// <summary>
        /// Adds a default implementation for the <see cref="IHttpContextAccessor"/> service
        /// and configures PHP services.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <returns>The service collection.</returns>
        [Obsolete("Use AddPhp() instead.")]
        public static IServiceCollection AddPeachpie(this IServiceCollection services)
        {
            return AddPhp(services);
        }
    }
}
