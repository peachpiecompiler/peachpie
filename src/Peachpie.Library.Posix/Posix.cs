using System;
using System.Globalization;
using System.IO;
using Pchp.Core;

[assembly: PhpExtension("posix")]

namespace Pchp.Library.Posix
{
    /// <summary>
    /// User and group information from the local POSIX account databases.
    /// </summary>
    [PhpExtension("posix")]
    public static class Posix
    {
        static string[] FindEntry(string path, uint id, int fieldCount)
        {
            try
            {
                foreach (var line in File.ReadLines(path))
                {
                    if (line.Length == 0 || line[0] == '#') continue;

                    var fields = line.Split(':');
                    if (fields.Length >= fieldCount &&
                        uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var entryId) &&
                        entryId == id)
                    {
                        return fields;
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            return null;
        }

        /// <summary>
        /// Looks up a user in /etc/passwd. Returns false if the account or database is unavailable.
        /// </summary>
        [return: CastToFalse]
        public static PhpArray posix_getpwuid(long user_id)
        {
            var entry = FindEntry("/etc/passwd", unchecked((uint)user_id), 7);
            if (entry == null || !uint.TryParse(entry[3], NumberStyles.None, CultureInfo.InvariantCulture, out var groupId))
            {
                return null;
            }

            return new PhpArray(7)
            {
                { "name", entry[0] },
                { "passwd", entry[1] },
                { "uid", (long)unchecked((uint)user_id) },
                { "gid", (long)groupId },
                { "gecos", entry[4] },
                { "dir", entry[5] },
                { "shell", entry[6] },
            };
        }

        /// <summary>
        /// Looks up a group in /etc/group. Returns false if the group or database is unavailable.
        /// </summary>
        [return: CastToFalse]
        public static PhpArray posix_getgrgid(long group_id)
        {
            var entry = FindEntry("/etc/group", unchecked((uint)group_id), 4);
            if (entry == null) return null;

            var members = new PhpArray();
            foreach (var member in entry[3].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                members.Add(member);
            }

            return new PhpArray(4)
            {
                { "name", entry[0] },
                { "passwd", entry[1] },
                { "members", members },
                { "gid", (long)unchecked((uint)group_id) },
            };
        }
    }
}
