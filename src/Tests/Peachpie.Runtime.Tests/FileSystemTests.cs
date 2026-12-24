using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Library;
using Pchp.Library.Streams;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class FileSystemTests
    {
        [TestMethod]
        public void CopyLocalFileWithContext()
        {
            var source = Path.GetTempFileName();
            var destination = Path.GetTempFileName();
            var bytes = new byte[] { 0, 0xff, 0x80, 10, 65 };
            try
            {
                File.WriteAllBytes(source, bytes);
                using (var ctx = Context.CreateEmpty())
                using (var context = new StreamContext())
                {
                    Assert.IsTrue(PhpPath.copy(ctx, source, destination, context));
                    CollectionAssert.AreEqual(bytes, File.ReadAllBytes(destination));
                    Assert.IsTrue(PhpPath.copy(ctx, source, destination));
                    CollectionAssert.AreEqual(bytes, File.ReadAllBytes(destination));
                    Assert.IsTrue(PhpPath.copy(ctx, source, destination, null));
                }
            }
            finally
            {
                File.Delete(source);
                File.Delete(destination);
            }
        }

        [TestMethod]
        public void CopyPassesContextToBothWrappers()
        {
            using (var ctx = Context.CreateEmpty())
            using (var context = new StreamContext(new PhpArray
            {
                { "copytest", new PhpArray { { "token", "accepted" } } },
            }))
            {
                var reader = new CopyWrapper("copysource");
                var writer = new CopyWrapper("copydestination");
                Assert.IsTrue(StreamWrapper.RegisterUserWrapper(ctx, reader.Scheme, reader));
                Assert.IsTrue(StreamWrapper.RegisterUserWrapper(ctx, writer.Scheme, writer));

                Assert.IsTrue(PhpPath.copy(ctx, "copysource://file", "copydestination://file", context));
                Assert.AreSame(context, reader.OpenContext);
                Assert.AreSame(context, writer.OpenContext);
                CollectionAssert.AreEqual(reader.Bytes, writer.Written.ToArray());

                Assert.IsTrue(PhpPath.copy(ctx, "copysource://file", "copydestination://file"));
                Assert.AreSame(StreamContext.Default, reader.OpenContext);
                Assert.AreSame(StreamContext.Default, writer.OpenContext);
            }
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void CopyHandlesWrapperOpenFailure(bool failReader)
        {
            using (var ctx = Context.CreateEmpty())
            using (var context = new StreamContext())
            {
                var reader = new CopyWrapper("copysource") { FailOpen = failReader };
                var writer = new CopyWrapper("copydestination") { FailOpen = !failReader };
                Assert.IsTrue(StreamWrapper.RegisterUserWrapper(ctx, reader.Scheme, reader));
                Assert.IsTrue(StreamWrapper.RegisterUserWrapper(ctx, writer.Scheme, writer));

                Assert.IsFalse(PhpPath.copy(ctx, "copysource://file", "copydestination://file", context));
                Assert.AreSame(context, reader.OpenContext);
                if (failReader)
                {
                    Assert.IsNull(writer.OpenContext);
                }
                else
                {
                    Assert.AreSame(context, writer.OpenContext);
                    Assert.IsTrue(reader.Disposed);
                }
            }
        }

        [TestMethod]
        public void CopyWithContextCompilesFromPhp()
        {
            using (var ctx = Context.CreateEmpty())
            {
                var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
                {
                    Context = ctx,
                    IsSubmission = false,
                    Location = new Location(Path.GetFullPath("copy_context.php"), 0, 0),
                }, @"<?php
$source = tempnam(sys_get_temp_dir(), 'copy');
$destination = $source . '.copy';
try {
    file_put_contents($source, 'payload');
    return copy($source, $destination, stream_context_create())
        && file_get_contents($destination) === 'payload';
} finally {
    unlink($source);
    if (file_exists($destination)) unlink($destination);
}");
                Assert.IsTrue(script.Evaluate(ctx, ctx.Globals, null).Boolean);
            }
        }

        [TestMethod]
        public void StrtotimeCompilesAndRunsWithMatchingLibraries()
        {
            using (var ctx = Context.CreateEmpty())
            {
                var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
                {
                    Context = ctx,
                    IsSubmission = false,
                    Location = new Location(Path.GetFullPath("strtotime.php"), 0, 0),
                }, @"<?php
return strtotime('2020-01-02 03:04:05 UTC') === 1577934245
    && strtotime('not a date') === false;");
                Assert.IsTrue(script.Evaluate(ctx, ctx.Globals, null).Boolean);
            }
        }

        sealed class CopyWrapper : StreamWrapper
        {
            public readonly byte[] Bytes = { 0, 0xff, 0x80, 65 };
            public StreamContext OpenContext;
            public MemoryStream Written;
            public bool FailOpen;
            public bool Disposed;

            public CopyWrapper(string scheme) { Scheme = scheme; }
            public override string Label => Scheme;
            public override string Scheme { get; }
            public override bool IsUrl => false;

            public override PhpStream Open(Context ctx, ref string path, string mode, StreamOpenOptions options, StreamContext context)
            {
                OpenContext = context;
                if (FailOpen) return null;
                var stream = mode == "rb" ? new MemoryStream(Bytes) : (Written = new MemoryStream());
                return new NativeStream(ctx, stream, this,
                    mode == "rb" ? StreamAccessOptions.Read : StreamAccessOptions.Write, path, context);
            }

            public override void Dispose()
            {
                Disposed = true;
                base.Dispose();
            }
        }
    }
}
