#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Pchp.CodeAnalysis.Symbols;

namespace Pchp.CodeAnalysis.Semantics
{
    /// <summary>
    /// <see cref="ITypeFacts{TType, TMethod}"/> over compiler symbols, for the shared <see cref="ConversionResolver{TType, TMethod}"/>.
    /// </summary>
    internal sealed class CompilerTypeFacts : ITypeFacts<TypeSymbol, MethodSymbol>
    {
        readonly PhpCompilation _compilation;
        readonly ConcurrentDictionary<TypeSymbol, ConversionMethod<TypeSymbol, MethodSymbol>[]> _operators = new ConcurrentDictionary<TypeSymbol, ConversionMethod<TypeSymbol, MethodSymbol>[]>();
        ConversionMethod<TypeSymbol, MethodSymbol>[]? _lazyConversionMethods;

        public CompilerTypeFacts(PhpCompilation compilation)
        {
            _compilation = compilation ?? throw new ArgumentNullException(nameof(compilation));
        }

        CoreTypes CoreTypes => _compilation.CoreTypes;

        public TypeSymbol PhpValue => CoreTypes.PhpValue.Symbol;

        public TypeSymbol Long => CoreTypes.Long.Symbol;

        public IReadOnlyList<ConversionMethod<TypeSymbol, MethodSymbol>> ConversionMethods =>
            _lazyConversionMethods ??= Describe(CoreTypes.Conversions.Symbol.GetMembers());

        public IReadOnlyList<ConversionMethod<TypeSymbol, MethodSymbol>> Operators(TypeSymbol type) => _operators.GetOrAdd(type, t =>
            t is NamedTypeSymbol && !t.IsErrorType()
                ? Describe(t.GetMembers(WellKnownMemberNames.ImplicitConversionName).AddRange(t.GetMembers(WellKnownMemberNames.ExplicitConversionName)))
                : Array.Empty<ConversionMethod<TypeSymbol, MethodSymbol>>());

        ConversionMethod<TypeSymbol, MethodSymbol>[] Describe(IEnumerable<Symbol> members)
        {
            var result = new List<ConversionMethod<TypeSymbol, MethodSymbol>>();
            foreach (var m in members.OfType<MethodSymbol>())
            {
                if (!m.IsStatic || m.DeclaredAccessibility != Accessibility.Public) continue;

                var ps = m.Parameters;
                if (ps.Length == 0) continue;

                var isTry = m.ReturnType.SpecialType == SpecialType.System_Boolean && ps.Length >= 2 && ps[ps.Length - 1].RefKind == RefKind.Out;
                var resultType = isTry ? ps[ps.Length - 1].Type : m.ReturnType;
                var count = isTry ? ps.Length - 1 : ps.Length;
                var takesContext = count >= 2 && SpecialParameterSymbol.IsContextParameter(ps[1]);
                var extra = count - (takesContext ? 2 : 1);

                if (extra < 0 || ps.Take(count).Any(p => p.RefKind != RefKind.None)) continue;

                Version? min = null, max = null;
                var attr = m.GetAttributes().FirstOrDefault(a => a.AttributeClass == CoreTypes.PhpLanguageVersionAttribute.Symbol);
                if (attr != null && attr.CommonConstructorArguments.Length == 2)
                {
                    if (attr.CommonConstructorArguments[0].Value is string s0) min = Version.Parse(s0);
                    if (attr.CommonConstructorArguments[1].Value is string s1) max = Version.Parse(s1);
                }

                result.Add(new ConversionMethod<TypeSymbol, MethodSymbol>(
                    m, m.Name, resultType, ps[0].Type, takesContext, isTry, isGenericDefinition: m.Arity == 1, min, max, extra));
            }

            return result.ToArray();
        }

        public PhpKind Classify(TypeSymbol type)
        {
            if (type == null || type.IsErrorType()) return PhpKind.Other;

            switch (type.SpecialType)
            {
                case SpecialType.System_Void: return PhpKind.Void;
                case SpecialType.System_Boolean: return PhpKind.Boolean;
                case SpecialType.System_Int64: return PhpKind.Long;
                case SpecialType.System_Int32: return PhpKind.Int32;
                case SpecialType.System_Double: return PhpKind.Double;
                case SpecialType.System_String: return PhpKind.String;
                case SpecialType.System_Object: return PhpKind.Object;
                case SpecialType.None: break;
                default: return PhpKind.Other;
            }

            var ct = CoreTypes;
            if (type == ct.PhpString) return PhpKind.PhpString;
            if (type == ct.PhpNumber) return PhpKind.PhpNumber;
            if (type == ct.PhpValue) return PhpKind.PhpValue;
            if (type == ct.PhpAlias) return PhpKind.PhpAlias;
            if (type == ct.PhpArray) return PhpKind.PhpArray;
            if (type == ct.Context) return PhpKind.Context;
            if (type.IsOfType(ct.PhpResource)) return PhpKind.Resource;

            if (type.IsReferenceType && type is NamedTypeSymbol &&
                (type.TypeKind == TypeKind.Class || type.TypeKind == TypeKind.Interface))
            {
                // PHP values with their own representation and CLR interop types the resolver does not handle:
                if (type.IsOfType(ct.IPhpArray) || type.IsDelegateType() || type == ct.IPhpCallable || type == ct.PhpString_Blob ||
                    type == ct.IPhpEnumerable || type == ct.PhpHashtable)
                {
                    return PhpKind.Other;
                }

                return PhpKind.Class;
            }

            return PhpKind.Other;
        }

        public bool IsAssignableTo(TypeSymbol from, TypeSymbol to) => from == to || from.IsOfType(to);

        public bool IsReferenceType(TypeSymbol type) => type.IsReferenceType;

        public MethodSymbol MakeGeneric(MethodSymbol definition, TypeSymbol typeArgument) => definition.Construct(typeArgument);

        public string MethodName(MethodSymbol method) => method.Name;

        public string PhpTypeName(TypeSymbol type) => Classify(type) switch
        {
            PhpKind.Boolean => "bool",
            PhpKind.Long or PhpKind.Int32 => "int",
            PhpKind.Double => "float",
            PhpKind.String or PhpKind.PhpString => "string",
            PhpKind.PhpArray => "array",
            PhpKind.Object => "object",
            PhpKind.Resource => "resource",
            PhpKind.PhpValue => "mixed",
            _ => type is NamedTypeSymbol nt ? nt.PhpQualifiedName().ToString() : type.Name,
        };
    }
}
