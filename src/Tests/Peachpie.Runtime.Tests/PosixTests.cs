using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;
using Pchp.Library.Posix;

namespace Peachpie.Runtime.Tests
{
    [TestClass]
    public class PosixTests
    {
        [TestMethod]
        public void LocalUserLookup()
        {
            if (!File.Exists("/etc/passwd"))
            {
                Assert.IsNull(Posix.posix_getpwuid(0));
                return;
            }

            var entries = File.ReadAllLines("/etc/passwd").Where(line => line.Length != 0 && line[0] != '#')
                .Select(line => line.Split(':')).Where(entry => entry.Length >= 7).ToArray();
            foreach (var entry in entries)
            {
                var uid = long.Parse(entry[2], CultureInfo.InvariantCulture);
                var user = Posix.posix_getpwuid(uid);
                // Multiple names may share an ID; the first entry is returned.
                if (entries.First(e => e[2] == entry[2]) != entry) continue;
                Assert.AreEqual(7, user.Count);
                Assert.AreEqual(entry[0], user["name"].String);
                Assert.AreEqual(entry[1], user["passwd"].String);
                Assert.AreEqual(uid, user["uid"].Long);
                Assert.AreEqual(long.Parse(entry[3], CultureInfo.InvariantCulture), user["gid"].Long);
                Assert.AreEqual(entry[4], user["gecos"].String);
                Assert.AreEqual(entry[5], user["dir"].String);
                Assert.AreEqual(entry[6], user["shell"].String);
                Assert.AreEqual(entry[0], Posix.posix_getpwuid(uid + 0x100000000L)["name"].String);
            }
        }

        [TestMethod]
        public void LocalGroupLookup()
        {
            if (!File.Exists("/etc/group"))
            {
                Assert.IsNull(Posix.posix_getgrgid(0));
                return;
            }

            var entries = File.ReadAllLines("/etc/group").Where(line => line.Length != 0 && line[0] != '#')
                .Select(line => line.Split(':')).Where(entry => entry.Length >= 4).ToArray();
            foreach (var entry in entries)
            {
                var gid = long.Parse(entry[2], CultureInfo.InvariantCulture);
                var group = Posix.posix_getgrgid(gid);
                if (entries.First(e => e[2] == entry[2]) != entry) continue;
                Assert.AreEqual(4, group.Count);
                Assert.AreEqual(entry[0], group["name"].String);
                Assert.AreEqual(entry[1], group["passwd"].String);
                Assert.AreEqual(gid, group["gid"].Long);
                var members = entry[3].Split(',').Where(member => member.Length != 0).ToArray();
                var actualMembers = group["members"].Array;
                Assert.AreEqual(members.Length, actualMembers.Count);
                for (var i = 0; i < members.Length; i++)
                {
                    Assert.AreEqual(members[i], actualMembers[i].String);
                }
                Assert.AreEqual(entry[0], Posix.posix_getgrgid(gid + 0x100000000L)["name"].String);
            }
        }

        [TestMethod]
        public void MissingAccountsReturnFalseFromPhp()
        {
            using (var ctx = Context.CreateEmpty())
            {
                var script = Context.DefaultScriptingProvider.CreateScript(new Context.ScriptOptions
                {
                    Context = ctx,
                    IsSubmission = false,
                    Location = new Location(Path.GetFullPath("posix_lookup.php"), 0, 0),
                    AdditionalReferences = new[] { typeof(Posix).Assembly.Location },
                }, @"<?php
return function_exists('posix_getpwuid') && function_exists('posix_getgrgid')
    && posix_getpwuid(-1) === false && posix_getgrgid(-1) === false;");
                Assert.IsTrue(script.Evaluate(ctx, ctx.Globals, null).Boolean);
            }
        }
    }
}
