using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Text;
using Pchp.CodeAnalysis;
using Pchp.CodeAnalysis.Symbols;
using Xunit;

namespace Peachpie.DiagnosticTests
{
    public class SourceMemberLookupTests
    {
        static PhpCompilation CreateCompilation(string code)
        {
            var tree = PhpSyntaxTree.ParseCode(SourceText.From(code, Encoding.UTF8),
                PhpParseOptions.Default, PhpParseOptions.Default, "members.php");
            var compilation = (PhpCompilation)DiagnosticTest.CreateEmptyCompilation().AddSyntaxTrees(tree);
            _ = compilation.Assembly; // Bind core types before querying source symbols.
            return compilation;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(16)]
        public void LookupPreservesCaseAndOrder(int extraMethods)
        {
            var methods = string.Concat(Enumerable.Range(0, extraMethods)
                .Select(i => $"public function Method{i}() {{}}"));
            var compilation = CreateCompilation(@"<?php
class Members {
    public function MixedCase() {}
    public $Value = 1, $value = 2;
" + methods + "}");
            var type = compilation.UserDeclaredTypes.OfType<SourceTypeSymbol>().Single();

            Assert.Single(type.GetMembers("MixedCase"));
            Assert.Empty(type.GetMembers("mixedcase"));
            Assert.Single(type.GetMembersByPhpName("mIXEDcASE"));
            Assert.Equal(new[] { "Value" }, type.GetMembers("Value").Select(m => m.Name));
            Assert.Equal(new[] { "value" }, type.GetMembers("value").Select(m => m.Name));
            Assert.Equal(new[] { "Value", "value" }, type.GetMembersByPhpName("VALUE").Select(m => m.Name));
            Assert.Empty(type.GetMembers("missing"));
            Assert.Empty(type.GetMembersByPhpName("missing"));
        }

        [Fact]
        public void LookupReflectsConstantFolding()
        {
            var compilation = CreateCompilation(@"<?php
class Constants {
    const Folded = 2 + 3;
    const Values = array(11, 13);
    public static $shared = 23;
    public $p0, $p1, $p2, $p3, $p4, $p5;
    public function Read() { return self::Folded; }
}");
            var type = compilation.UserDeclaredTypes.OfType<SourceTypeSymbol>().Single();
            var folded = type.GetDeclaredMembers().Single(m => m.Name == "Folded");

            // Initialize both name indexes before analysis changes field ownership.
            Assert.Empty(type.GetMembers("Folded"));
            Assert.Empty(type.GetMembersByPhpName("FOLDED"));
            Assert.NotSame(type, folded.ContainingType);

            Assert.Empty(compilation.GetDiagnostics());

            Assert.Same(type, folded.ContainingType);
            Assert.Same(folded, Assert.Single(type.GetMembers("Folded")));
            Assert.Same(folded, Assert.Single(type.GetMembersByPhpName("FOLDED")));
            Assert.Contains(folded, type.GetMembers());
            Assert.Empty(type.GetMembers("Values"));
            Assert.Empty(type.GetMembers("shared"));

            using (var pe = new MemoryStream())
            {
                var result = compilation.Emit(pe);
                Assert.True(result.Success, string.Join("\n", result.Diagnostics));
            }
        }

        [Fact]
        public void ConcurrentLookupPreservesTraitAliasesAndFields()
        {
            var compilation = CreateCompilation(@"<?php
trait First {
    public $shared = 7;
    public function FromTrait() { return $this->shared; }
    public function ForAlias() { return $this->shared; }
}
trait Second { public $shared = 7; }
class Members {
    use First, Second { ForAlias as AliasMethod; }
    public $p0, $p1, $p2, $p3, $p4, $p5;
    public function OwnMethod() {}
}");
            var type = compilation.UserDeclaredTypes.OfType<SourceTypeSymbol>().Single(t => t.Name == "Members");

            Parallel.For(0, 128, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
            {
                Assert.Single(type.GetMembersByPhpName("fROMtRAIT"));
                Assert.Single(type.GetMembersByPhpName("aLIASmETHOD"));
                Assert.Single(type.GetMembers("shared"));
                Assert.Empty(type.GetMembers("unknown" + i));
                Assert.Empty(type.GetMembersByPhpName("unknown" + i));
            });

            var expected = type.GetDeclaredMembers().Where(m => m.ContainingType == type).ToArray();
            Assert.Equal(expected, type.GetMembers());
            Assert.Empty(compilation.GetDiagnostics());
        }
    }
}
