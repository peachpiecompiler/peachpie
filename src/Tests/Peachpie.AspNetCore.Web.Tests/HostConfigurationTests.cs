using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pchp.Core;
using Xunit;
using Xunit.Abstractions;

namespace Peachpie.AspNetCore.Web.Tests
{
    public sealed class HostConfigurationTests
    {
        readonly ITestOutputHelper _output;

        public HostConfigurationTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void TargetRuntimeIsUsed()
        {
            _output.WriteLine(System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
#if NET6_0
            Assert.Equal(6, Environment.Version.Major);
#else
            Assert.Equal(9, Environment.Version.Major);
#endif
        }

        static readonly string Root = Path.Combine(Path.GetTempPath(), "shared-php-root");
        static readonly Type HostType = typeof(IPhpScriptRunner).Assembly.GetType("Peachpie.AspNetCore.Web.PhpRequestHost", true)!;

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task BothEntryPointsShareOneHostRegardlessOfResolutionOrder(bool runnerFirst)
        {
            var configured = 0;
            var postConfigured = 0;
            var before = 0;
            var start = 0;
            var local = 0;
            var options = new PhpRequestOptions
            {
                RootPath = Root,
                StringEncoding = Encoding.Latin1,
                ScriptAssembliesName = new[] { TestScripts.AssemblyName },
                BeforeRequest = _ => before++,
            };
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o =>
                    {
                        configured++;
                        Assert.Equal(Root, o.RootPath);
                        Assert.Same(Encoding.Latin1, o.StringEncoding);
                        o.RequestStart += _ => start++;
                    });
                    services.PostConfigure<IPhpOptions>(o => postConfigured++);
                    services.AddPhpScriptRunner(options);
                    services.AddPhpScriptRunner(options);
                    services.AddPhpScriptRunner();
                })
                .Configure(app =>
                {
                    if (runnerFirst) app.ApplicationServices.GetRequiredService<IPhpScriptRunner>();
                    app.Use(Connection);
                    app.UsePhp("/a.php", _ => local++);
                    app.Run(http => app.ApplicationServices.GetRequiredService<IPhpScriptRunner>()
                        .RunAsync(http, Context.TryGetDeclaredScript("dir/b.php")));
                }));
            var runner = server.Services.GetRequiredService<IPhpScriptRunner>();
            var host = server.Services.GetRequiredService(HostType);
            Assert.Same(host, HostOf(runner));
            // Inspect a default middleware as well as exercising the real pipeline above.
            Assert.Same(host, HostOf(CreateMiddleware(server.Services)));
            Assert.Equal(1, configured);
            Assert.Equal(1, postConfigured);
            using var client = server.CreateClient();
            Assert.Equal("a", await client.GetStringAsync("/a.php"));
            Assert.Equal("b", await client.GetStringAsync("/selected"));
            Assert.Equal(2, before);
            Assert.Equal(2, start);
            Assert.Equal(1, local);
            Assert.Equal(1, configured);
            Assert.Equal(1, postConfigured);
        }

        [Fact]
        public void RepeatedRegistrationRejectsDifferentExplicitOptions()
        {
            var services = new ServiceCollection();
            var options = new PhpRequestOptions { RootPath = Root };
            services.AddPhpScriptRunner(options);
            services.AddPhpScriptRunner(options);
            services.AddPhpScriptRunner();
            var error = Assert.Throws<ArgumentException>(() => services.AddPhpScriptRunner(new PhpRequestOptions { RootPath = Root }));
            Assert.Equal("options", error.ParamName);
            Assert.Single(services, s => s.ServiceType == HostType);
            Assert.Single(services, s => s.ServiceType == typeof(IPhpScriptRunner));
            var defaults = new ServiceCollection();
            defaults.AddPhpScriptRunner();
            Assert.Throws<ArgumentException>(() => defaults.AddPhpScriptRunner(options));
        }

        [Fact]
        public void MixedLegacyOptionsAreRejectedAtStartupBeforeHostInitialization()
        {
            var configured = 0;
            var error = Assert.Throws<InvalidOperationException>(() => new TestServer(new WebHostBuilder()
                .UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o => configured++);
                    services.AddPhpScriptRunner();
                })
                .Configure(app => app.UsePhp(new PhpRequestOptions()))));
            Assert.Contains("AddPhpScriptRunner", error.Message);
            Assert.Contains("UsePhp", error.Message);
            Assert.Equal(0, configured);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MultipleMiddlewareKeepLocalRootsAndCallbacks(bool shared)
        {
            var configured = 0;
            var globalCalls = 0;
            var callbacks = new List<string>();
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o =>
                    {
                        configured++;
                        o.RootPath = Root;
                        o.RequestStart += _ => globalCalls++;
                    });
                    if (shared) services.AddPhpScriptRunner(new PhpRequestOptions
                    {
                        ScriptAssembliesName = new[] { TestScripts.AssemblyName },
                    });
                })
                .Configure(app =>
                {
                    // Load fixtures without giving UsePhp any shared options.
                    Context.AddScriptReference(Assembly.Load(TestScripts.AssemblyName));
                    app.Use(Connection);
                    app.Map("/one", branch => branch.UsePhp(default, ctx =>
                    {
                        callbacks.Add("one");
                        Assert.Equal(1, globalCalls);
                        Assert.Equal(Path.Combine(Root, "one"), ctx.RootPath);
                    }, "one"));
                    app.Map("/two", branch => branch.UsePhp(default, ctx =>
                    {
                        callbacks.Add("two");
                        Assert.Equal(2, globalCalls);
                        Assert.Equal(Path.Combine(Root, "two"), ctx.RootPath);
                    }, "two"));
                    if (shared) app.Run(http => app.ApplicationServices.GetRequiredService<IPhpScriptRunner>()
                        .RunAsync(http, Context.TryGetDeclaredScript("server.php")));
                }));
            Assert.Equal(shared ? 1 : 2, configured);
            using var client = server.CreateClient();
            Assert.Contains("DOCUMENT_ROOT=" + Path.Combine(Root, "one") + "\n", await client.GetStringAsync("/one/server.php"));
            Assert.Contains("DOCUMENT_ROOT=" + Path.Combine(Root, "two") + "\n", await client.GetStringAsync("/two/server.php"));
            Assert.Equal(new[] { "one", "two" }, callbacks);
            if (shared)
            {
                Assert.Contains("DOCUMENT_ROOT=" + Root + "\n", await client.GetStringAsync("/runner"));
                Assert.Equal(3, globalCalls);
                Assert.Equal(new[] { "one", "two" }, callbacks);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MiddlewareRootIsCombinedBeforeNormalizingTheHostRoot(bool shared)
        {
            var root = Path.GetPathRoot(AppContext.BaseDirectory)!;
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o => o.RootPath = root);
                    if (shared) services.AddPhpScriptRunner(new PhpRequestOptions
                    {
                        ScriptAssembliesName = new[] { TestScripts.AssemblyName },
                    });
                })
                .Configure(app =>
                {
                    Context.AddScriptReference(Assembly.Load(TestScripts.AssemblyName));
                    app.Use(Connection);
                    app.UsePhp(default, rootPath: "subdir");
                }));
            var body = await server.CreateClient().GetStringAsync("/server.php");
            Assert.Contains("DOCUMENT_ROOT=" + Path.Combine(root, "subdir") + "\n", body);
        }

        [Fact]
        public async Task UsePhpOnlyKeepsLegacyInitializationOrderPerMiddleware()
        {
            var configured = new List<string>();
            var order = new List<string>();
            var legacyRoots = new[] { Path.Combine(Root, "first"), Path.Combine(Root, "second") };
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o =>
                    {
                        Assert.Same(Encoding.Latin1, o.StringEncoding);
                        configured.Add(o.RootPath);
                        o.RequestStart += _ => order.Add("global");
                    });
                    services.PostConfigure<IPhpOptions>(o => o.RequestStart += _ => order.Add("post"));
                })
                .Configure(app =>
                {
                    app.Use(Connection);
                    for (int i = 0; i < legacyRoots.Length; i++)
                    {
                        var root = legacyRoots[i];
                        app.Map("/" + i, branch => branch.UsePhp(new PhpRequestOptions
                        {
                            RootPath = root,
                            StringEncoding = Encoding.Latin1,
                            ScriptAssembliesName = new[] { TestScripts.AssemblyName },
                            BeforeRequest = ctx =>
                            {
                                Assert.Equal(root, ctx.RootPath);
                                order.Add("legacy");
                            },
                        }));
                    }
                }));
            Assert.Equal(legacyRoots, configured.OrderBy(x => x));
            for (int i = 0; i < legacyRoots.Length; i++)
            {
                Assert.Equal("a", await server.CreateClient().GetStringAsync("/" + i + "/a.php"));
            }
            Assert.Equal(new[] { "legacy", "global", "post", "legacy", "global", "post" }, order);
        }

        [Fact]
        public void SeparateProvidersHaveSeparateHosts()
        {
            TestServer Create() => new(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services => services.AddPhpScriptRunner())
                .Configure(app => app.UsePhp()));
            using var first = Create();
            using var second = Create();
            Assert.NotSame(first.Services.GetRequiredService(HostType), second.Services.GetRequiredService(HostType));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ExistingMiddlewareServerCallbackOrderIsPreserved(bool shared)
        {
            var callbacks = new List<string>();
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    services.ConfigurePhp(o => o.RequestStart += ctx =>
                    {
                        foreach (var name in new[] { "SCRIPT_NAME", "SCRIPT_FILENAME", "PHP_SELF" })
                            Assert.True(ctx.Server[name].IsNull);
                        Assert.False(ctx.Server.ContainsKey("PATH_INFO"));
                        ctx.Server["SCRIPT_NAME"] = "/global.php";
                        callbacks.Add("global");
                    });
                    if (shared) services.AddPhpScriptRunner(new PhpRequestOptions
                    {
                        ScriptAssembliesName = new[] { TestScripts.AssemblyName },
                    });
                })
                .Configure(app =>
                {
                    Context.AddScriptReference(Assembly.Load(TestScripts.AssemblyName));
                    app.Use(Connection);
                    app.UsePhp(default, ctx =>
                    {
                        Assert.Equal("/global.php", ctx.Server["SCRIPT_NAME"].ToString(ctx));
                        ctx.Server["SCRIPT_NAME"] = "/local.php";
                        ctx.Server["SCRIPT_FILENAME"] = "/local/file.php";
                        ctx.Server["PHP_SELF"] = "/local/self";
                        ctx.Server["PATH_INFO"] = "/local-info";
                        callbacks.Add("local");
                    });
                }));
            var body = await server.CreateClient().GetStringAsync("/server.php/extra");
            Assert.Equal(new[] { "global", "local" }, callbacks);
            Assert.Contains("SCRIPT_NAME=/server.php\n", body);
            Assert.Contains("PHP_SELF=/server.php/extra\n", body);
            Assert.Contains("PATH_INFO=/extra\n", body);
            Assert.DoesNotContain("/local", body);
        }

        static Task Connection(HttpContext http, Func<Task> next)
        {
            http.Features.Set<IHttpConnectionFeature>(new HttpConnectionFeature());
            return next();
        }

        static object HostOf(object instance) => instance.GetType()
            .GetField("_host", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;

        static object CreateMiddleware(IServiceProvider services)
        {
            var assembly = typeof(IPhpScriptRunner).Assembly;
            return Activator.CreateInstance(assembly.GetType("Peachpie.AspNetCore.Web.PhpHandlerMiddleware", true)!,
                (RequestDelegate)(_ => Task.CompletedTask), services.GetRequiredService<IWebHostEnvironment>(), services,
                Activator.CreateInstance(assembly.GetType("Peachpie.AspNetCore.Web.PhpHandlerConfiguration", true)!))!;
        }
    }
}
