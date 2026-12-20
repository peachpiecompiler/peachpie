using System;
using System.IO;
using System.IO.Compression;
using Pchp.Core;

namespace Pchp.Library
{
    internal sealed class ZipExtension
    {
        public ZipExtension()
        {
            Streams.StreamWrapper.RegisterSystemWrapper(new Streams.ZipStreamWrapper());
        }
    }
}

namespace Pchp.Library.Streams
{
    internal sealed class ZipStreamWrapper : StreamWrapper
    {
        public override string Label => "zip";

        public override string Scheme => "zip";

        public override bool IsUrl => false;

        public override PhpStream Open(Context ctx, ref string path, string mode, StreamOpenOptions options, StreamContext context)
        {
            if (!ParseMode(ctx, mode, options, out _, out _, out var access) ||
                !CheckOptions(access, FileAccess.Read, path))
            {
                return null;
            }

            int separator = path.IndexOf('#', 6);
            if (separator < 0 || separator == path.Length - 1)
            {
                PhpException.Throw(PhpError.Warning, "Invalid ZIP archive URL");
                return null;
            }

            System.IO.Compression.ZipArchive archive = null;
            try
            {
                var file = File.Open(path.Substring(6, separator - 6), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                try
                {
                    archive = new System.IO.Compression.ZipArchive(file, ZipArchiveMode.Read);
                }
                catch
                {
                    file.Dispose();
                    throw;
                }

                var entry = archive.GetEntry(path.Substring(separator + 1));
                if (entry == null)
                {
                    PhpException.Throw(PhpError.Warning, "ZIP entry not found");
                    return null;
                }

                long time = entry.LastWriteTime.ToUnixTimeSeconds();
                var stat = new StatStruct(
                    st_mode: FileModeFlags.File,
                    st_size: entry.Length,
                    st_atime: time,
                    st_mtime: time,
                    st_ctime: time);
                var result = new OwnedZipEntryStream(ctx, entry.Open(), this, path, context, archive, stat);
                archive = null; // The stream owns the archive until fclose().
                return result;
            }
            catch (System.Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                PhpException.Throw(PhpError.Warning, e.Message);
                return null;
            }
            finally
            {
                archive?.Dispose();
            }
        }
    }

    internal class ZipEntryStream : NativeStream
    {
        internal ZipEntryStream(Context ctx, Stream stream, StreamWrapper wrapper, string path, StreamContext context)
            : base(ctx, stream, wrapper, StreamAccessOptions.Read, path, context)
        {
        }

        // Borrowed getStream() handles have no stat callback in PHP.
        public override StatStruct Stat() => default;
    }

    internal sealed class OwnedZipEntryStream : ZipEntryStream
    {
        private System.IO.Compression.ZipArchive _archive;
        private readonly StatStruct _stat;

        internal OwnedZipEntryStream(Context ctx, Stream stream, StreamWrapper wrapper, string path, StreamContext context,
            System.IO.Compression.ZipArchive archive, StatStruct stat)
            : base(ctx, stream, wrapper, path, context)
        {
            _archive = archive;
            _stat = stat;
        }

        public override StatStruct Stat() => _stat;

        protected override void FreeManaged()
        {
            try
            {
                base.FreeManaged();
            }
            finally
            {
                _archive?.Dispose();
                _archive = null;
            }
        }
    }
}
