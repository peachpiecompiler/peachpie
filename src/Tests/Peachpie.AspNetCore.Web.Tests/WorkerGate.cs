using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Peachpie.AspNetCore.Web.Tests
{
    // PHP waits in managed test code, without touching its context during cleanup.
    public sealed class WorkerGate : IDisposable
    {
        static readonly ConcurrentDictionary<string, WorkerGate> Gates = new();
        readonly ManualResetEventSlim _release = new();
        public string Id { get; } = Guid.NewGuid().ToString("N");
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Exited { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public WorkerGate() => Gates[Id] = this;

        public static void Wait(string id)
        {
            var gate = Gates[id];
            gate.Entered.TrySetResult(true);
            try
            {
                if (!gate._release.Wait(TimeSpan.FromSeconds(30)))
                    throw new TimeoutException("The test did not release the worker gate.");
            }
            finally
            {
                gate.Exited.TrySetResult(true);
            }
        }

        internal void Release() => _release.Set();

        public void Dispose()
        {
            Release();
            Gates.TryRemove(Id, out _);
            _release.Dispose();
        }
    }
}
