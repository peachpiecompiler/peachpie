using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Library.Streams;
using PhpZipArchive = Pchp.Library.ZipArchive;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class ZipArchiveTests
    {
        private string _directory;
        private string _path;
        private byte[] _xml;
        private byte[] _binary;

        [ClassInitialize]
        public static void InitializeExtension(TestContext testContext)
        {
            using (var ctx = Context.CreateEmpty())
            {
                var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
                {
                    Context = ctx,
                    IsSubmission = false,
                    Location = new Location(Path.GetFullPath("zip.php"), 0, 0),
                    AdditionalReferences = new[] { typeof(PhpZipArchive).Assembly.Location },
                }, "<?php ;");
                script.Evaluate(ctx, ctx.Globals, null);
            }
        }

        [TestInitialize]
        public void Initialize()
        {
            _directory = Path.Combine(Path.GetTempPath(), "Zip Tests " + Guid.NewGuid());
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "uploaded workbook.tmp");
            _xml = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook><sheet name=\"日本語\"/></workbook>");
            _binary = new byte[512 * 1024];
            new Random(965).NextBytes(_binary);

            using (var file = File.Create(_path))
            using (var archive = new System.IO.Compression.ZipArchive(file, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "xl/workbook.xml", _xml);
                WriteEntry(archive, "data.bin", _binary);
                WriteEntry(archive, "empty", Array.Empty<byte>());
                WriteEntry(archive, "name#with space", _xml);
            }
        }

        private static void WriteEntry(System.IO.Compression.ZipArchive archive, string name, byte[] data)
        {
            using (var stream = archive.CreateEntry(name, CompressionLevel.Optimal).Open())
            {
                stream.Write(data, 0, data.Length);
            }
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_directory, recursive: true);
        }

        private Context CreateContext()
        {
            var ctx = Context.CreateEmpty();
            ctx.WorkingDirectory = _directory;
            return ctx;
        }

        private static void AssertOpened(PhpValue result)
        {
            Assert.IsTrue(result.IsBoolean && result.Boolean, "Expected TRUE, got " + result.ToString());
        }

        [DataTestMethod]
        [DataRow(FileShare.Read)]
        [DataRow(FileShare.ReadWrite | FileShare.Delete)]
        public void SharedWriterAllowsCompleteAndPartialReads(FileShare sharing)
        {
            var original = File.ReadAllBytes(_path);
            using (var writer = File.Open(_path, FileMode.Open, FileAccess.ReadWrite, sharing))
            using (var ctx = CreateContext())
            {
                var archive = new PhpZipArchive();
                try
                {
                    AssertOpened(archive.open(ctx, _path));
                    Assert.AreEqual(0, archive.locateName("xl/workbook.xml"));
                    CollectionAssert.AreEqual(_xml, archive.getFromName("xl/workbook.xml").ToBytes(ctx));
                    CollectionAssert.AreEqual(_xml, archive.getFromIndex(0).ToBytes(ctx));
                    Assert.AreEqual("<?xml", archive.getFromName("xl/workbook.xml", 5).ToString(ctx));
                    CollectionAssert.AreEqual(_xml, archive.getFromName("xl/workbook.xml", _xml.Length + 100).ToBytes(ctx));
                    CollectionAssert.AreEqual(_xml, archive.getFromName("XL/WORKBOOK.XML", 0, PhpZipArchive.FL_NOCASE).ToBytes(ctx));
                    Assert.IsTrue(archive.getFromName("missing").IsDefault);
                    Assert.AreEqual(0, archive.getFromName("empty").Length);

                    // A decompression stream can return fewer bytes than requested.
                    CollectionAssert.AreEqual(_binary, archive.getFromName("data.bin").ToBytes(ctx));
                    CollectionAssert.AreEqual(_binary, archive.getFromIndex(1).ToBytes(ctx));
                    Assert.AreEqual(_binary.Length - 1, archive.getFromName("data.bin", _binary.Length - 1).Length);

                    using (var stream = archive.getStream(ctx, "xl/workbook.xml"))
                    {
                        Assert.IsFalse(stream.Stat().IsFile);
                        CollectionAssert.AreEqual(_xml, stream.ReadContents().ToPhpString().ToBytes(ctx));
                    }

                    CollectionAssert.AreEqual(_xml, archive.getFromName("xl/workbook.xml").ToBytes(ctx));
                }
                finally
                {
                    archive.close();
                }

                Assert.IsTrue(writer.CanWrite);
            }

            CollectionAssert.AreEqual(original, File.ReadAllBytes(_path));
        }

        [TestMethod]
        public void ReadOnlyArchiveReadsPastShortDecompressionReads()
        {
            File.SetAttributes(_path, FileAttributes.ReadOnly);
            try
            {
                using (var ctx = CreateContext())
                {
                    var archive = new PhpZipArchive();
                    AssertOpened(archive.open(ctx, _path));
                    try
                    {
                        CollectionAssert.AreEqual(_binary, archive.getFromName("data.bin").ToBytes(ctx));
                        CollectionAssert.AreEqual(_binary, archive.getFromIndex(1).ToBytes(ctx));
                        Assert.AreEqual(_binary.Length - 1, archive.getFromName("data.bin", _binary.Length - 1).Length);
                    }
                    finally
                    {
                        archive.close();
                    }
                }
            }
            finally
            {
                File.SetAttributes(_path, FileAttributes.Normal);
            }
        }

        [TestMethod]
        public void ExclusiveWriterReturnsAnOpenError()
        {
            using (var writer = File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            using (var ctx = CreateContext())
            {
                var archive = new PhpZipArchive();
                Assert.AreEqual((long)PhpZipArchive.ER_OPEN, archive.open(ctx, _path).Long);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void WrapperReadsAbsoluteAndRelativePathsWithSharedWriter(bool relative)
        {
            using (var writer = File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            using (var ctx = CreateContext())
            {
                string path = relative ? Path.GetFileName(_path) : _path;
                using (var stream = PhpStream.Open(ctx, "zip://" + path + "#xl/workbook.xml", "rb"))
                {
                    Assert.IsNotNull(stream);
                    Assert.IsTrue(stream.Stat().IsFile);
                    Assert.AreEqual((long)_xml.Length, stream.Stat().st_size);
                    Assert.AreEqual((long)_xml.Length, Pchp.Library.PhpPath.fstat(stream)["size"].ToLong());
                    CollectionAssert.AreEqual(_xml, stream.ReadContents().ToPhpString().ToBytes(ctx));
                }

                using (var stream = PhpStream.Open(ctx, "zip://" + path + "#data.bin", "rb"))
                {
                    Assert.IsNotNull(stream);
                    CollectionAssert.AreEqual(_binary, stream.ReadContents().ToPhpString().ToBytes(ctx));
                }

                Assert.IsTrue(writer.CanWrite);
            }

            // Closing each wrapper stream must also close its archive and file handle.
            using (File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }

        [TestMethod]
        public void WrapperHandlesEmptyEntriesAndHashesInEntryNames()
        {
            using (var ctx = CreateContext())
            {
                using (var stream = PhpStream.Open(ctx, "zip://" + _path + "#empty", "rb"))
                {
                    Assert.IsNotNull(stream);
                    Assert.AreEqual(0L, stream.Stat().st_size);
                    Assert.AreEqual(0, stream.ReadContents().ToPhpString().Length);
                }

                using (var stream = PhpStream.Open(ctx, "zip://" + _path + "#name#with space", "rb"))
                {
                    Assert.IsNotNull(stream);
                    CollectionAssert.AreEqual(_xml, stream.ReadContents().ToPhpString().ToBytes(ctx));
                }
            }
        }

        [TestMethod]
        public void WrapperRejectsMissingEntriesInvalidArchivesAndWriteModes()
        {
            using (var ctx = CreateContext())
            {
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path + "#missing", "rb"));
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path, "rb"));
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path + "#", "rb"));
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path + "#xl/workbook.xml", "w"));
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path + "#xl/workbook.xml", "r+"));

                using (File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                File.WriteAllText(_path, "not an archive");
                Assert.IsNull(PhpStream.Open(ctx, "zip://" + _path + "#xl/workbook.xml", "rb"));
                var archive = new PhpZipArchive();
                Assert.AreEqual((long)PhpZipArchive.ER_INCONS, archive.open(ctx, _path).Long);
                using (File.Open(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            }
        }

        [TestMethod]
        public void ExistingArchivesCanStillBeEdited()
        {
            using (var ctx = CreateContext())
            {
                var archive = new PhpZipArchive();
                AssertOpened(archive.open(ctx, _path));
                try
                {
                    Assert.IsTrue(archive.addFromString("added", _xml));
                    Assert.IsTrue(archive.deleteName("data.bin"));
                }
                finally
                {
                    archive.close();
                }

                AssertOpened(archive.open(ctx, _path));
                try
                {
                    CollectionAssert.AreEqual(_xml, archive.getFromName("added").ToBytes(ctx));
                    Assert.IsTrue(archive.getFromName("data.bin").IsDefault);
                }
                finally
                {
                    archive.close();
                }
            }
        }
    }
}
