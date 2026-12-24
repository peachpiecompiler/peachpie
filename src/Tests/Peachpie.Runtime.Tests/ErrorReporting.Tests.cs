using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Errors = Pchp.Library.Errors;

namespace Peachpie.Runtime.Tests
{
    [TestClass, DoNotParallelize]
    public class ErrorReportingTests
    {
        const string Prefix = "error-reporting-test:";

        sealed class TraceCapture : TraceListener
        {
            public List<string> Messages { get; } = new List<string>();

            public override void Write(string message) { }

            public override void WriteLine(string message)
            {
                if (message != null && message.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    Messages.Add(message);
                }
            }

            public override void WriteLine(string message, string category) => WriteLine(message);
        }

        sealed class EventCapture : EventListener
        {
            public List<string> Messages { get; } = new List<string>();

            protected override void OnEventSourceCreated(EventSource eventSource)
            {
                if (eventSource.Name == "PeachPie")
                {
                    EnableEvents(eventSource, EventLevel.Verbose);
                }
            }

            protected override void OnEventWritten(EventWrittenEventArgs eventData)
            {
                if (eventData.Payload?.Count > 0 && eventData.Payload[0] is string message &&
                    message.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    Messages.Add(message);
                }
            }
        }

        sealed class ErrorHandler : IPhpCallable
        {
            public PhpValue Result { get; set; }
            public int Calls { get; private set; }
            public Action<Context> OnInvoke { get; set; }

            public PhpValue ToPhpValue() => PhpValue.Null;

            public PhpValue Invoke(Context ctx, params PhpValue[] arguments)
            {
                Calls++;
                OnInvoke?.Invoke(ctx);
                return Result;
            }
        }

        static void Observe(Action<List<string>> action)
        {
            var messages = new List<string>();
            PhpException.ThrowHandler observer = (severity, message) =>
            {
                if (message.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    messages.Add(message);
                }
            };
            PhpException.OnError += observer;
            try
            {
                action(messages);
            }
            finally
            {
                PhpException.OnError -= observer;
            }
        }

        [TestMethod]
        public void ReportingMaskFiltersAllDiagnosticSinks()
        {
            using var ctx = Context.CreateEmpty();
            using var trace = new TraceCapture();
            using var events = new EventCapture();
            Trace.Listeners.Add(trace);
            try
            {
                Observe(messages =>
                {
                    var severities = new[]
                    {
                        PhpError.E_NOTICE, PhpError.E_WARNING, PhpError.E_DEPRECATED, PhpError.E_STRICT,
                        PhpError.E_USER_NOTICE, PhpError.E_USER_DEPRECATED,
                    };
                    foreach (var severity in severities)
                    {
                        Errors.error_reporting(ctx, (PhpError)PhpErrorSets.All & ~severity);
                        PhpException.Throw(severity, Prefix + "masked");
                        PhpException.TriggerError(ctx, severity, Prefix + "masked");
                        PhpException.NotifiyOnError(severity, Prefix + "masked");

                        Errors.error_reporting(ctx, (PhpError)PhpErrorSets.All);
                        PhpException.Throw(severity, Prefix + "enabled");
                    }

                    var expected = Enumerable.Repeat(Prefix + "enabled", severities.Length).ToArray();
                    CollectionAssert.AreEqual(expected, messages);
                    CollectionAssert.AreEqual(expected, trace.Messages);
                    CollectionAssert.AreEqual(expected, events.Messages);
                });
            }
            finally
            {
                Trace.Listeners.Remove(trace);
            }
        }

        [TestMethod]
        public void ExcludingNoticeDeprecatedAndStrictUsesThePhpMask()
        {
            using var ctx = Context.CreateEmpty();
            Assert.AreEqual((int)PhpErrorSets.All, Errors.E_ALL);
            Assert.AreEqual((int)PhpErrorSets.All, (int)PhpError.E_ALL);
            Errors.error_reporting(ctx, (PhpError)(Errors.E_ALL ^ Errors.E_NOTICE ^ Errors.E_DEPRECATED ^ Errors.E_STRICT));
            Observe(messages =>
            {
                foreach (var severity in new[] { PhpError.E_NOTICE, PhpError.E_DEPRECATED, PhpError.E_STRICT })
                {
                    PhpException.Throw(severity, Prefix + "excluded");
                }

                PhpException.Throw(PhpError.E_WARNING, Prefix + "warning");
                CollectionAssert.AreEqual(new[] { Prefix + "warning" }, messages);
            });
        }

        [TestMethod]
        public void NestedSuppressionRestoresReportingMask()
        {
            using var ctx = Context.CreateEmpty();
            Errors.error_reporting(ctx, PhpError.E_USER_NOTICE);
            Observe(messages =>
            {
                ctx.DisableErrorReporting();
                try
                {
                    Assert.AreEqual(0, Errors.error_reporting(ctx));
                    ctx.DisableErrorReporting();
                    try
                    {
                        PhpException.Throw(PhpError.E_USER_NOTICE, Prefix + "nested");
                    }
                    finally
                    {
                        ctx.EnableErrorReporting();
                    }

                    PhpException.Throw(PhpError.E_USER_NOTICE, Prefix + "suppressed");
                }
                finally
                {
                    ctx.EnableErrorReporting();
                }

                Assert.AreEqual((int)PhpError.E_USER_NOTICE, Errors.error_reporting(ctx));
                PhpException.Throw(PhpError.E_USER_NOTICE, Prefix + "restored");
                CollectionAssert.AreEqual(new[] { Prefix + "restored" }, messages);
            });
        }

        [TestMethod]
        public void HandlersRunForMaskedErrorsAndOnlyFalseFallsBack()
        {
            using var ctx = Context.CreateEmpty();
            var handler = new ErrorHandler();
            Errors.set_error_handler(ctx, handler, (PhpErrorSets)PhpError.E_USER_NOTICE);
            Observe(messages =>
            {
                foreach (var result in new[] { PhpValue.True, PhpValue.Null, PhpValue.Create(0L), PhpValue.False })
                {
                    handler.Result = result;
                    foreach (var mask in new[] { (PhpError)0, PhpError.E_USER_NOTICE })
                    {
                        Errors.error_reporting(ctx, mask);
                        Errors.trigger_error(ctx, Prefix + "handler");
                    }
                }

                Assert.AreEqual(8, handler.Calls);
                CollectionAssert.AreEqual(new[] { Prefix + "handler" }, messages);
            });
        }

        [TestMethod]
        public void RuntimeDiagnosticsHonorUserHandlerReturnValue()
        {
            using var ctx = Context.CreateEmpty();
            var handler = new ErrorHandler();
            Errors.set_error_handler(ctx, handler, (PhpErrorSets)PhpError.E_NOTICE);
            Observe(messages =>
            {
                foreach (var result in new[] { PhpValue.True, PhpValue.Null, PhpValue.Create(0L), PhpValue.False })
                {
                    handler.Result = result;
                    PhpException.Throw(PhpError.E_NOTICE, Prefix + "runtime");
                }

                Errors.error_reporting(ctx, 0);
                PhpException.Throw(PhpError.E_NOTICE, Prefix + "masked-runtime");
                Assert.AreEqual(5, handler.Calls);
                CollectionAssert.AreEqual(new[] { Prefix + "runtime" }, messages);
            });
        }

        [TestMethod]
        public void ErrorsRaisedByHandlerUseDefaultReporting()
        {
            using var ctx = Context.CreateEmpty();
            var handler = new ErrorHandler
            {
                Result = PhpValue.True,
                OnInvoke = context => PhpException.Throw(PhpError.E_NOTICE, Prefix + "inside-handler"),
            };
            Errors.set_error_handler(ctx, handler, (PhpErrorSets)PhpError.E_NOTICE);
            Observe(messages =>
            {
                PhpException.Throw(PhpError.E_NOTICE, Prefix + "handled");
                Assert.AreEqual(1, handler.Calls);
                CollectionAssert.AreEqual(new[] { Prefix + "inside-handler" }, messages);
            });
        }

        [TestMethod]
        public void MaskedFatalStillTerminates()
        {
            using var ctx = Context.CreateEmpty();
            Errors.error_reporting(ctx, 0);
            Observe(messages =>
            {
                Assert.ThrowsException<PhpFatalErrorException>(() =>
                    PhpException.Throw(PhpError.E_USER_ERROR, Prefix + "fatal"));
                Assert.ThrowsException<PhpFatalErrorException>(() =>
                    Errors.trigger_error(ctx, Prefix + "fatal", PhpError.E_USER_ERROR));
                Assert.AreEqual(0, messages.Count);
            });
        }

        [TestMethod]
        public void SuppressionKeepsPhp8FatalDiagnosticsVisible()
        {
            using var ctx = Context.CreateEmpty();
            using var trace = new TraceCapture();
            using var events = new EventCapture();
            Trace.Listeners.Add(trace);
            ctx.DisableErrorReporting();
            try
            {
                Observe(messages =>
                {
                    Assert.ThrowsException<PhpFatalErrorException>(() =>
                        PhpException.Throw(PhpError.E_ERROR, Prefix + "fatal-at"));
                    var expected = new[] { Prefix + "fatal-at" };
                    CollectionAssert.AreEqual(expected, messages);
                    CollectionAssert.AreEqual(expected, trace.Messages);
                    CollectionAssert.AreEqual(expected, events.Messages);
                });
            }
            finally
            {
                ctx.EnableErrorReporting();
                Trace.Listeners.Remove(trace);
            }
        }

        [TestMethod]
        public void DisposingNestedContextsRestoresOuterMask()
        {
            using var outer = Context.CreateEmpty();
            Errors.error_reporting(outer, 0);
            Observe(messages =>
            {
                using (var inner = Context.CreateEmpty())
                {
                    PhpException.Throw(PhpError.E_NOTICE, Prefix + "inner");
                    Errors.trigger_error(outer, Prefix + "explicit-outer");
                }

                PhpException.Throw(PhpError.E_NOTICE, Prefix + "outer");
                CollectionAssert.AreEqual(new[] { Prefix + "inner" }, messages);
            });
        }

        [TestMethod]
        public async Task ContextCreatedInAnotherFlowUsesItsOwnMask()
        {
            using var outer = Context.CreateEmpty();
            Errors.error_reporting(outer, 0);
            using var ctx = await Task.Run(() => Context.CreateEmpty());
            Errors.error_reporting(ctx, (PhpError)PhpErrorSets.All);
            Observe(messages =>
            {
                PhpException.Throw(PhpError.E_NOTICE, Prefix + "rebound");
                CollectionAssert.AreEqual(new[] { Prefix + "rebound" }, messages);
            });
        }

        [TestMethod]
        public void DiagnosticsOutsideContextRemainVisible()
        {
            using (var ctx = Context.CreateEmpty())
            {
                Errors.error_reporting(ctx, 0);
            }

            Observe(messages =>
            {
                PhpException.NotifiyOnError(PhpError.E_NOTICE, Prefix + "host");
                CollectionAssert.AreEqual(new[] { Prefix + "host" }, messages);
            });
        }

        [TestMethod]
        public void ExplicitErrorLogRemainsVisibleUnderSuppression()
        {
            using var ctx = Context.CreateEmpty();
            using var trace = new TraceCapture();
            using var events = new EventCapture();
            Errors.error_reporting(ctx, 0);
            ctx.DisableErrorReporting();
            Trace.Listeners.Add(trace);
            try
            {
                Observe(messages =>
                {
                    Assert.IsTrue(Pchp.Library.Standard.Errors.error_log(Prefix + "explicit"));
                    Assert.AreEqual(0, messages.Count);
                    CollectionAssert.AreEqual(new[] { Prefix + "explicit" }, trace.Messages);
                    CollectionAssert.AreEqual(new[] { Prefix + "explicit" }, events.Messages);
                });
            }
            finally
            {
                Trace.Listeners.Remove(trace);
                ctx.EnableErrorReporting();
            }
        }

        [TestMethod]
        public void CompiledPhpHonorsMaskSuppressionAndHandledErrors()
        {
            using var ctx = Context.CreateEmpty();
            var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
            {
                Context = ctx,
                IsSubmission = false,
                Location = new Location(System.IO.Path.GetFullPath("error-reporting.php"), 0, 0),
            }, @"<?php
error_reporting(0);
trigger_error('error-reporting-test:masked');
error_reporting(E_USER_NOTICE);
trigger_error('error-reporting-test:enabled');
@trigger_error('error-reporting-test:suppressed');
set_error_handler(function () { return true; });
trigger_error('error-reporting-test:handled');
restore_error_handler();
error_reporting(E_NOTICE);
$handled = 0;
set_error_handler(function () use (&$handled) { $handled++; return true; });
$value = (new stdClass())->missing;
restore_error_handler();
return $handled;
");
            Observe(messages =>
            {
                Assert.AreEqual(1L, script.Evaluate(ctx, ctx.Globals, null).Long);
                CollectionAssert.AreEqual(new[] { Prefix + "enabled" }, messages);
            });
        }

        [TestMethod]
        public async Task ConcurrentContextsKeepIndependentMasks()
        {
            var messages = new ConcurrentBag<string>();
            PhpException.ThrowHandler observer = (severity, message) =>
            {
                if (message.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    messages.Add(message);
                }
            };
            PhpException.OnError += observer;
            try
            {
                await Task.WhenAll(Enumerable.Range(0, 16).Select(index => Task.Run(async () =>
                {
                    using var ctx = Context.CreateEmpty();
                    Errors.error_reporting(ctx, (index & 1) == 0 ? PhpError.E_NOTICE : 0);
                    await Task.Yield();
                    PhpException.Throw(PhpError.E_NOTICE, Prefix + index);
                })));
                CollectionAssert.AreEquivalent(
                    Enumerable.Range(0, 8).Select(index => Prefix + (index * 2)).ToArray(), messages.ToArray());
            }
            finally
            {
                PhpException.OnError -= observer;
            }
        }
    }
}
