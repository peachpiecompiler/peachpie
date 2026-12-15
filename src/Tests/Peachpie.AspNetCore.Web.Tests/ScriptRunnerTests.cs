using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pchp.Core;
using Peachpie.AspNetCore.Web;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Peachpie.AspNetCore.Web.Tests
{
    public sealed class ScriptRunnerTests
    {
        static readonly string Root = Path.Combine(Path.GetTempPath(), "peachpie-script-runner-tests");
        static readonly string Scripts = TestScripts.AssemblyName;

        internal static TestServer Server(bool runner, string script = "dir/b.php", PhpScriptRunOptions? runOptions = null,
            Action<Context>? before = null, Action<Context>? start = null, Action<HttpContext>? after = null,
            bool useHostRoot = false, Action<HttpContext>? prepare = null)
        {
            var options = new PhpRequestOptions
            {
                RootPath = useHostRoot ? null : Root,
                ScriptAssembliesName = new[] { Scripts },
                BeforeRequest = ctx =>
                {
                    before?.Invoke(ctx);
                },
            };
            return new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services =>
                {
                    if (start != null) services.ConfigurePhp(o => o.RequestStart += start);
                    // No AddPhp or UsePhp is needed to initialize the runner host.
                    if (runner) services.AddPhpScriptRunner(options);
                })
                .Configure(app =>
                {
                    app.Use(async (http, next) =>
                    {
                        http.Features.Set<IHttpConnectionFeature>(new HttpConnectionFeature
                        {
                            RemoteIpAddress = IPAddress.Loopback,
                            LocalIpAddress = IPAddress.Loopback,
                            RemotePort = 12345,
                            LocalPort = 80,
                        });
                        prepare?.Invoke(http);
                        http.Request.PathBase = "/mount";
                        var path = http.Request.Path;
                        var pathBase = http.Request.PathBase;
                        var query = http.Request.QueryString;
                        await next();
                        Assert.Equal(path, http.Request.Path);
                        Assert.Equal(pathBase, http.Request.PathBase);
                        Assert.Equal(query, http.Request.QueryString);
                        after?.Invoke(http);
                    });
                    if (runner)
                    {
                        var service = app.ApplicationServices.GetRequiredService<IPhpScriptRunner>();
                        Assert.Same(service, app.ApplicationServices.GetRequiredService<IPhpScriptRunner>());
                        Assert.True(Context.TryGetDeclaredScript(script).IsValid);
                        app.Run(http => service.RunAsync(http, Context.TryGetDeclaredScript(script), runOptions));
                    }
                    else
                    {
                        app.UsePhp(options);
                        app.Run(http => http.Response.WriteAsync("fall-through"));
                    }
                }));
        }

        [Theory]
        [InlineData("/a.php")]
        [InlineData("/missing/with/no/script?x=1")]
        [InlineData("/")]
        public async Task RunsExactlyTheResolvedScript(string request)
        {
            using var server = Server(true);
            Assert.Equal("b", await server.CreateClient().GetStringAsync(request));
        }

        [Fact]
        public void InvalidScriptIsRejectedBeforeResponseStarts()
        {
            using var server = Server(true);
            var service = server.Services.GetRequiredService<IPhpScriptRunner>();
            var http = new DefaultHttpContext { RequestServices = server.Services };
            var error = Assert.Throws<ArgumentException>(() => { _ = service.RunAsync(http, default); });
            Assert.Equal("script", error.ParamName);
            Assert.False(http.Response.HasStarted);
            Assert.Empty(http.Items);
        }

        [Fact]
        public void NullHttpContextIsRejected()
        {
            using var server = Server(true);
            var service = server.Services.GetRequiredService<IPhpScriptRunner>();
            Assert.Throws<ArgumentNullException>(() => { _ = service.RunAsync(null!, Context.TryGetDeclaredScript("a.php")); });
        }

        [Fact]
        public void NullServiceCollectionIsRejected()
        {
            IServiceCollection services = null!;
            Assert.Throws<ArgumentNullException>(() => services.AddPhpScriptRunner());
        }

        [Fact]
        public async Task ConfigureFailureDisposesTheContext()
        {
            Context? captured = null;
            using var server = Server(true, runOptions: new PhpScriptRunOptions
            {
                Configure = ctx => { captured = ctx; throw new InvalidOperationException("configure failed"); },
            });
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => server.CreateClient().GetAsync("/a.php"));
            Assert.IsType<InvalidOperationException>(RootException(error));
            Assert.Equal("configure failed", RootException(error).Message);
            Assert.True(captured!.IsDisposed);
        }

        [Fact]
        public async Task OverridesAndHandlersRunInOrder()
        {
            var order = new List<string>();
            var options = new PhpScriptRunOptions
            {
                PathInfo = "/tail",
                ScriptName = "/public/front.php",
                ScriptFilename = "/authorized/front.php",
                ServerVariables = new[] {
                    new KeyValuePair<string, string>("REDIRECT_STATUS", "200"),
                    new KeyValuePair<string, string>("REDIRECT_URL", "/old"),
                    new KeyValuePair<string, string>("REMOTE_USER", "alice"),
                    new KeyValuePair<string, string>("AUTH_TYPE", "Basic"),
                    new KeyValuePair<string, string>("ORDER", "server"),
                },
                Configure = ctx =>
                {
                    Assert.Equal("server", ctx.Server["ORDER"].ToString(ctx));
                    Assert.Equal("/public/front.php/tail", ctx.Server["PHP_SELF"].ToString(ctx));
                    order.Add("configure"); ctx.Server["ORDER"] = "configure";
                },
            };
            using var server = Server(true, "server.php", options,
                before: ctx =>
                {
                    Assert.Equal("configure", ctx.Server["ORDER"].ToString(ctx));
                    Assert.Equal("alice", ctx.Server["REMOTE_USER"].ToString(ctx));
                    order.Add("before"); ctx.Server["ORDER"] = "before";
                },
                start: ctx =>
                {
                    Assert.Equal("before", ctx.Server["ORDER"].ToString(ctx));
                    order.Add("start"); ctx.Server["ORDER"] = "start";
                });
            var body = await server.CreateClient().GetStringAsync("/wrong.php?q=original");
            Assert.Equal(new[] { "configure", "before", "start" }, order);
            Assert.Contains("SCRIPT_NAME=/public/front.php\n", body);
            Assert.Contains("SCRIPT_FILENAME=/authorized/front.php\n", body);
            Assert.Contains("PHP_SELF=/public/front.php/tail\n", body);
            Assert.Contains("PATH_INFO=/tail\n", body);
            Assert.Contains("DOCUMENT_ROOT=" + Root + "\n", body);
            Assert.Contains("REDIRECT_STATUS=200\nREDIRECT_URL=/old\nREMOTE_USER=alice\nAUTH_TYPE=Basic\nORDER=start\n", body);
            Assert.Contains("sapi=isapi\n", body);
        }

        [Fact]
        public async Task ServerVariablesOverrideDefaultsAndHandlersCanChangeThem()
        {
            var options = new PhpScriptRunOptions
            {
                ScriptName = "/selected.php",
                PathInfo = "/tail",
                ServerVariables = new[] {
                    new KeyValuePair<string, string>("SCRIPT_NAME", "/server.php"),
                    new KeyValuePair<string, string>("PHP_SELF", "/server.php/from-host"),
                },
            };
            using var server = Server(true, "server.php", options, start: ctx =>
            {
                Assert.Equal("/server.php", ctx.Server["SCRIPT_NAME"].ToString(ctx));
                Assert.Equal("/server.php/from-host", ctx.Server["PHP_SELF"].ToString(ctx));
                ctx.Server["PHP_SELF"] = "/changed-by-handler";
            });
            var body = await server.CreateClient().GetStringAsync("/unrelated.php");
            Assert.Contains("SCRIPT_NAME=/server.php\n", body);
            Assert.Contains("PHP_SELF=/changed-by-handler\n", body);
            Assert.Contains("PATH_INFO=/tail\n", body);
        }

        [Fact]
        public async Task ConcurrentRequestsHaveSeparateContexts()
        {
            using var server = new TestServer(new WebHostBuilder().UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices(services => services.AddPhpScriptRunner(new PhpRequestOptions
                {
                    ScriptAssembliesName = new[] { Scripts },
                }))
                .Configure(app =>
                {
                    var service = app.ApplicationServices.GetRequiredService<IPhpScriptRunner>();
                    app.Run(http =>
                    {
                        http.Features.Set<IHttpConnectionFeature>(new HttpConnectionFeature());
                        return service.RunAsync(http, Context.TryGetDeclaredScript("server.php"), new PhpScriptRunOptions
                        {
                            ScriptName = http.Request.Path.Value,
                        });
                    });
                }));
            using var client = server.CreateClient();
            await Task.WhenAll(Enumerable.Range(0, 16).Select(async i =>
            {
                var name = "/request-" + i + ".php";
                var body = await client.GetStringAsync(name);
                Assert.Contains("SCRIPT_NAME=" + name + "\n", body);
                Assert.Contains("PHP_SELF=" + name + "\n", body);
            }));
        }

        [Fact]
        public async Task DefaultsKeepExistingScriptNamesAndDocumentRoot()
        {
            using var runner = Server(true, "server.php");
            using var middleware = Server(false);
            var actual = await runner.CreateClient().GetStringAsync("/server.php");
            Assert.Equal(await middleware.CreateClient().GetStringAsync("/server.php"), actual);
            Assert.Contains("SCRIPT_NAME=/server.php\n", actual);
            Assert.Contains("PHP_SELF=/server.php\n", actual);
            Assert.Contains("SCRIPT_FILENAME=" + Root + "/server.php\n", actual);
            Assert.Contains("PATH_INFO=<absent>\n", actual);
        }

        [Fact]
        public async Task RunnerUsesTheHostRootWithoutLegacyOptionsOverride()
        {
            using var server = Server(true, "server.php", useHostRoot: true);
            var body = await server.CreateClient().GetStringAsync("/arbitrary");
            var root = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            Assert.Contains("DOCUMENT_ROOT=" + root + "\n", body);
            Assert.Contains("SCRIPT_FILENAME=" + root + "/server.php\n", body);
        }

        [Theory]
        [InlineData("exit-code.php", "", HttpStatusCode.OK)]
        [InlineData("exit-message.php", "msg", HttpStatusCode.OK)]
        [InlineData("handled.php", "handled:test exception", HttpStatusCode.OK)]
        [InlineData("composer.php", "autoloaded", HttpStatusCode.OK)]
        public async Task LifecycleMatchesUsePhp(string script, string body, HttpStatusCode status)
        {
            using var runner = Server(true, script);
            using var middleware = Server(false);
            var a = await middleware.CreateClient().GetAsync("/" + script);
            var b = await runner.CreateClient().GetAsync("/" + script);
            Assert.Equal(status, a.StatusCode);
            Assert.Equal(a.StatusCode, b.StatusCode);
            Assert.Equal(body, await a.Content.ReadAsStringAsync());
            Assert.Equal(body, await b.Content.ReadAsStringAsync());
        }

        static Exception RootException(Exception error)
        {
            while (error.InnerException != null) error = error.InnerException;
            return error;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UnhandledExceptionsPropagateAndDispose(bool runner)
        {
            Context? captured = null;
            using var server = Server(runner, "exception.php", before: ctx => captured = ctx);
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => server.CreateClient().GetAsync("/exception.php"));
            Assert.IsType<Pchp.Library.Spl.Exception>(RootException(error));
            Assert.Equal("test exception", RootException(error).Message);
            Assert.True(captured!.IsDisposed);
        }

        [Theory]
        [InlineData("/a.php", "a")]
        [InlineData("/", "index fallback")]
        [InlineData("/missing", "fall-through")]
        public async Task ExistingUsePhpResolutionIsPreserved(string path, string expected)
        {
            using var server = Server(false);
            Assert.Equal(expected, await server.CreateClient().GetStringAsync(path));
        }
    }
}
