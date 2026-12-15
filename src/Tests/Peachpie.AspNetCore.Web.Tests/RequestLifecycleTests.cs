using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Session;
using Pchp.Core;
using Xunit;

namespace Peachpie.AspNetCore.Web.Tests
{
    public sealed class RequestLifecycleTests
    {
        static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public async Task EarlyCompletionReleasesSessionAndUploadsBeforeWorkerReturns(bool runner, bool finish)
        {
            using var gate = new WorkerGate();
            using var session = new FileSessionHandler();
            var shutdown = 0;
            Context? captured = null;
            string? upload = null;
            var returned = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var script = finish ? "finish.php" : "timeout.php";
            using var server = ScriptRunnerTests.Server(runner, script, before: ctx =>
            {
                captured = ctx;
                ctx.Server["GATE_ID"] = gate.Id;
                upload = ctx.Files["upload"].AsArray()!["tmp_name"].ToString(ctx);
                Assert.True(File.Exists(upload));
                ctx.HttpPhpContext!.SessionHandler = session;
                Assert.True(session.StartSession(ctx, ctx.HttpPhpContext));
                Assert.Throws<IOException>(() => File.Open(session.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
                ctx.RegisterShutdownCallback(_ => Interlocked.Increment(ref shutdown));
            }, after: _ => returned.TrySetResult(true));
            using var client = server.CreateClient();
            using var content = Upload();
            Task<HttpResponseMessage>? request = null;
            try
            {
                request = client.PostAsync("/" + script, content);
                await gate.Entered.Task.WaitAsync(Deadline);
                if (finish)
                {
                    using var response = await request.WaitAsync(Deadline);
                    await returned.Task.WaitAsync(Deadline);
                    Assert.Equal("finished", await response.Content.ReadAsStringAsync());
                }
                else
                {
                    // Arm only after the worker has entered its gate.
                    captured!.ApplyExecutionTimeout(TimeSpan.FromMilliseconds(50));
                    var error = await Record.ExceptionAsync(() => request.WaitAsync(Deadline));
                    Assert.NotNull(error);
                    Assert.IsType<TimeoutException>(RootException(error!));
                    Assert.True(request.IsCompleted, "The request timer must finish the request, not the test deadline.");
                }

                Assert.True(captured!.IsDisposed);
                Assert.Equal(1, shutdown);
                Assert.Equal(1, session.Closes);
                Assert.Equal(1, session.Persists);
                Assert.False(File.Exists(upload));
                using var reopened = File.Open(session.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                Assert.False(gate.Exited.Task.IsCompleted);
            }
            finally
            {
                gate.Release();
                if (request != null)
                {
                    try { await request.WaitAsync(Deadline); } catch { }
                    await gate.Exited.Task.WaitAsync(Deadline);
                }
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ConfiguredExecutionTimeoutIsApplied(bool runner)
        {
            using var gate = new WorkerGate();
            Context? captured = null;
            using var server = ScriptRunnerTests.Server(runner, "timeout.php", before: ctx =>
            {
                captured = ctx;
                ctx.Configuration.Core.ExecutionTimeout = 1;
                ctx.Server["GATE_ID"] = gate.Id;
            });
            var request = server.CreateClient().GetAsync("/timeout.php");
            try
            {
                await gate.Entered.Task.WaitAsync(Deadline);
                var error = await Record.ExceptionAsync(() => request.WaitAsync(Deadline));
                Assert.NotNull(error);
                Assert.IsType<TimeoutException>(RootException(error!));
                Assert.True(request.IsCompleted);
                Assert.True(captured!.IsDisposed);
                Assert.False(gate.Exited.Task.IsCompleted);
            }
            finally
            {
                gate.Release();
                try { await request.WaitAsync(Deadline); } catch { }
                await gate.Exited.Task.WaitAsync(Deadline);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SlowShutdownDoesNotTurnFinishedIntoTimeout(bool runner)
        {
            using var gate = new WorkerGate();
            Context? captured = null;
            var shutdown = 0;
            using var server = ScriptRunnerTests.Server(runner, "a.php", before: ctx =>
            {
                captured = ctx;
                ctx.Configuration.Core.ExecutionTimeout = 1;
                ctx.RegisterShutdownCallback(_ =>
                {
                    Interlocked.Increment(ref shutdown);
                    WorkerGate.Wait(gate.Id);
                });
            });
            var request = server.CreateClient().GetAsync("/a.php");
            try
            {
                await gate.Entered.Task.WaitAsync(Deadline);
                // Cross the configured deadline while shutdown is still blocked.
                await Task.Delay(TimeSpan.FromMilliseconds(1200));
                Assert.False(request.IsCompleted);
            }
            finally
            {
                gate.Release();
                await gate.Exited.Task.WaitAsync(Deadline);
                try { await request.WaitAsync(Deadline); } catch { }
            }
            using var response = await request.WaitAsync(Deadline);
            await gate.Exited.Task.WaitAsync(Deadline);
            Assert.Equal("a", await response.Content.ReadAsStringAsync());
            Assert.Equal(1, shutdown);
            Assert.True(captured!.IsDisposed);
        }

        [Theory]
        [InlineData(false, "a.php", "a")]
        [InlineData(true, "a.php", "a")]
        [InlineData(false, "exit-code.php", "")]
        [InlineData(true, "exit-code.php", "")]
        [InlineData(false, "exit-message.php", "msg")]
        [InlineData(true, "exit-message.php", "msg")]
        [InlineData(false, "handled.php", "handled:test exception")]
        [InlineData(true, "handled.php", "handled:test exception")]
        [InlineData(false, "exception.php", null)]
        [InlineData(true, "exception.php", null)]
        public async Task NormalExitAndExceptionDisposeExactlyOnce(bool runner, string script, string? expected)
        {
            using var session = new FileSessionHandler();
            Context? captured = null;
            var shutdown = 0;
            using var server = ScriptRunnerTests.Server(runner, script, before: ctx =>
            {
                captured = ctx;
                ctx.HttpPhpContext!.SessionHandler = session;
                Assert.True(session.StartSession(ctx, ctx.HttpPhpContext));
                ctx.RegisterShutdownCallback(_ => Interlocked.Increment(ref shutdown));
            });
            if (expected == null)
            {
                var error = await Record.ExceptionAsync(() => server.CreateClient().GetAsync("/" + script));
                Assert.NotNull(error);
                Assert.IsType<Pchp.Library.Spl.Exception>(RootException(error!));
                Assert.Equal("test exception", RootException(error!).Message);
            }
            else
            {
                Assert.Equal(expected, await server.CreateClient().GetStringAsync("/" + script));
            }
            Assert.True(captured!.IsDisposed);
            Assert.Equal(1, shutdown);
            Assert.Equal(1, session.Closes);
            Assert.Equal(1, session.Persists);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task RequestCallbackFailureDisposesExactlyOnce(bool runner)
        {
            Context? captured = null;
            var shutdown = 0;
            using var server = ScriptRunnerTests.Server(runner, before: ctx =>
            {
                captured = ctx;
                ctx.RegisterShutdownCallback(_ => Interlocked.Increment(ref shutdown));
                throw new InvalidOperationException("callback failed");
            });
            var error = await Record.ExceptionAsync(() => server.CreateClient().GetAsync("/a.php"));
            Assert.NotNull(error);
            Assert.IsType<InvalidOperationException>(RootException(error!));
            Assert.Equal("callback failed", RootException(error!).Message);
            Assert.True(captured!.IsDisposed);
            Assert.Equal(1, shutdown);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ShutdownExceptionPropagatesAndDeletesUploads(bool runner)
        {
            Context? captured = null;
            string? upload = null;
            var shutdown = 0;
            using var server = ScriptRunnerTests.Server(runner, "a.php", before: ctx =>
            {
                captured = ctx;
                upload = ctx.Files["upload"].AsArray()!["tmp_name"].ToString(ctx);
                Assert.True(File.Exists(upload));
                ctx.RegisterShutdownCallback(_ =>
                {
                    Interlocked.Increment(ref shutdown);
                    throw new InvalidOperationException("shutdown failed");
                });
            });
            using var content = Upload();
            var error = await Record.ExceptionAsync(() => server.CreateClient().PostAsync("/a.php", content));
            Assert.NotNull(error);
            Assert.IsType<InvalidOperationException>(RootException(error!));
            Assert.Equal("shutdown failed", RootException(error!).Message);
            Assert.True(captured!.IsDisposed);
            Assert.Equal(1, shutdown);
            Assert.False(File.Exists(upload));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DefaultAspNetSessionIsCommitted(bool runner)
        {
            var session = new RecordingSession();
            Context? captured = null;
            using var server = ScriptRunnerTests.Server(runner, "a.php", before: ctx =>
            {
                captured = ctx;
                Assert.Equal("AspNetCore", ctx.HttpPhpContext!.SessionHandler.HandlerName);
                Assert.True(ctx.HttpPhpContext!.SessionHandler.StartSession(ctx, ctx.HttpPhpContext));
                ctx.Session!["answer"] = 42;
            }, prepare: http => http.Features.Set<ISessionFeature>(new SessionFeature { Session = session }));
            Assert.Equal("a", await server.CreateClient().GetStringAsync("/a.php"));
            Assert.True(captured!.IsDisposed);
            Assert.Equal(1, session.Commits);
            Assert.True(session.TryGetValue("answer", out var bytes));
            Assert.Equal("i:42;", System.Text.Encoding.UTF8.GetString(bytes));
        }

        static MultipartFormDataContent Upload()
        {
            var content = new MultipartFormDataContent();
            content.Add(new StringContent("uploaded data"), "upload", "example.txt");
            return content;
        }

        static Exception RootException(Exception error)
        {
            while (error.InnerException != null) error = error.InnerException;
            return error;
        }

        sealed class FileSessionHandler : PhpSessionHandler, IDisposable
        {
            public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "session-" + Guid.NewGuid().ToString("N"));
            FileStream? _stream;
            public int Closes;
            public int Persists;
            public override string HandlerName => "test";
            public override string GetSessionName(IHttpPhpContext webctx) => "test";
            public override bool SetSessionName(IHttpPhpContext webctx, string name) => false;
            public override string GetSessionId(IHttpPhpContext webctx) => "test";
            public override PhpArray Load(IHttpPhpContext webctx)
            {
                _stream = File.Open(Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return new PhpArray();
            }
            public override bool Persist(IHttpPhpContext webctx, PhpArray session)
            {
                Interlocked.Increment(ref Persists);
                _stream!.Dispose();
                return true;
            }
            public override void CloseSession(Context ctx, IHttpPhpContext webctx, bool abandon)
            {
                Interlocked.Increment(ref Closes);
                base.CloseSession(ctx, webctx, abandon);
            }
            public override void Abandon(IHttpPhpContext webctx) => _stream?.Dispose();
            public void Dispose()
            {
                _stream?.Dispose();
                File.Delete(Path);
            }
        }

        sealed class RecordingSession : ISession
        {
            readonly Dictionary<string, byte[]> _items = new();
            public int Commits;
            public bool IsAvailable => true;
            public string Id => "test";
            public IEnumerable<string> Keys => _items.Keys;
            public void Clear() => _items.Clear();
            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref Commits);
                return Task.CompletedTask;
            }
            public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public void Remove(string key) => _items.Remove(key);
            public void Set(string key, byte[] value) => _items[key] = value;
            public bool TryGetValue(string key, out byte[] value) => _items.TryGetValue(key, out value!);
        }
    }
}
