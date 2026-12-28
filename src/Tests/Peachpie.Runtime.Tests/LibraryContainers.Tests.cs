using System;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pchp.Core;

namespace Peachpie.Runtime.Tests
{
    /// <summary>
    /// The compiler imports a library functions container as a whole,
    /// so all functions of a container exist in the same PHP language versions.
    /// </summary>
    [TestClass]
    public class LibraryContainersTests
    {
        static readonly Assembly[] s_libraries =
        {
            typeof(Pchp.Library.Strings).Assembly,
            typeof(Peachpie.Library.Graphics.PhpGd2).Assembly,
        };

        [TestMethod]
        public void FunctionsOfContainerHaveOneLanguageVersionRange()
        {
            var mixed = s_libraries
                .SelectMany(ass => ass.GetExportedTypes())
                .Where(t => t.IsAbstract && t.IsSealed) // static class
                .Where(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Select(LanguageVersionRange)
                    .Distinct()
                    .Count() > 1)
                .Select(t => t.FullName)
                .ToList();

            Assert.AreEqual("", string.Join(", ", mixed));
        }

        static string LanguageVersionRange(MethodInfo method)
        {
            var range = method.GetCustomAttribute<PhpLanguageVersionAttribute>();
            return range != null ? $"{range.Min}-{range.Max}" : "";
        }
    }
}
