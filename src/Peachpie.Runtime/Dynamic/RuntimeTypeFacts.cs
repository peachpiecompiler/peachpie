#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core.Reflection;

namespace Pchp.Core.Dynamic
{
    /// <summary>
    /// <see cref="ITypeFacts{TType, TMethod}"/> over <see cref="Type"/> and <see cref="MethodInfo"/>, for the shared <see cref="ConversionResolver{TType, TMethod}"/>.
    /// </summary>
    internal sealed class RuntimeTypeFacts : ITypeFacts<Type, MethodInfo>
    {
        public static readonly RuntimeTypeFacts Instance = new RuntimeTypeFacts();

        RuntimeTypeFacts()
        {
            ConversionMethods = typeof(Conversions)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Select(Describe)
                .Where(m => m != null)
                .ToArray()!;
        }

        public Type PhpValue => typeof(PhpValue);

        public Type Long => typeof(long);

        public IReadOnlyList<ConversionMethod<Type, MethodInfo>> ConversionMethods { get; }

        readonly ConcurrentDictionary<Type, ConversionMethod<Type, MethodInfo>[]> _operators = new ConcurrentDictionary<Type, ConversionMethod<Type, MethodInfo>[]>();

        public IReadOnlyList<ConversionMethod<Type, MethodInfo>> Operators(Type type) => _operators.GetOrAdd(type, t =>
            t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(m => m.Name == "op_Implicit" || m.Name == "op_Explicit")
                .Select(Describe)
                .Where(m => m != null)
                .ToArray()!);

        static ConversionMethod<Type, MethodInfo>? Describe(MethodInfo m)
        {
            var ps = m.GetParameters();
            if (ps.Length == 0) return null;

            var isTry = m.ReturnType == typeof(bool) && ps.Length >= 2 && ps[ps.Length - 1].IsOut;
            var result = isTry ? ps[ps.Length - 1].ParameterType.GetElementType()! : m.ReturnType;
            var count = isTry ? ps.Length - 1 : ps.Length;
            var takesContext = count >= 2 && ps[1].ParameterType == typeof(Context);
            var extra = count - (takesContext ? 2 : 1);

            if (extra < 0 || ps[0].ParameterType.IsByRef || ps.Take(count).Any(p => p.ParameterType.IsByRef))
            {
                return null;
            }

            var version = m.GetCustomAttribute<PhpLanguageVersionAttribute>();

            return new ConversionMethod<Type, MethodInfo>(
                m, m.Name, result, ps[0].ParameterType, takesContext, isTry,
                isGenericDefinition: m.IsGenericMethodDefinition,
                version?.Min, version?.Max, extra);
        }

        public PhpKind Classify(Type type)
        {
            if (type == typeof(void)) return PhpKind.Void;
            if (type == typeof(bool)) return PhpKind.Boolean;
            if (type == typeof(long)) return PhpKind.Long;
            if (type == typeof(int)) return PhpKind.Int32;
            if (type == typeof(double)) return PhpKind.Double;
            if (type == typeof(string)) return PhpKind.String;
            if (type == typeof(PhpString)) return PhpKind.PhpString;
            if (type == typeof(PhpNumber)) return PhpKind.PhpNumber;
            if (type == typeof(PhpValue)) return PhpKind.PhpValue;
            if (type == typeof(PhpAlias)) return PhpKind.PhpAlias;
            if (type == typeof(PhpArray)) return PhpKind.PhpArray;
            if (type == typeof(object)) return PhpKind.Object;
            if (type == typeof(Context)) return PhpKind.Context;
            if (typeof(PhpResource).IsAssignableFrom(type)) return PhpKind.Resource;
            if (type.IsGenericParameter) return PhpKind.Class;

            if (type.IsClass || type.IsInterface)
            {
                // PHP values with their own representation, CLR interop types the resolver does not handle:
                if (typeof(IPhpArray).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type) || type.IsArray || type == typeof(IPhpCallable) ||
                    type == typeof(PhpString.Blob))
                {
                    return PhpKind.Other;
                }

                return PhpKind.Class;
            }

            return PhpKind.Other;
        }

        public bool IsAssignableTo(Type from, Type to) => to.IsAssignableFrom(from);

        public bool IsReferenceType(Type type) => !type.IsValueType && type != typeof(void);

        public MethodInfo MakeGeneric(MethodInfo definition, Type typeArgument) => definition.MakeGenericMethod(typeArgument);

        public string MethodName(MethodInfo method) => method.Name;

        public string PhpTypeName(Type type) => Classify(type) switch
        {
            PhpKind.Boolean => PhpVariable.TypeNameBool,
            PhpKind.Long or PhpKind.Int32 => PhpVariable.TypeNameInt,
            PhpKind.Double => PhpVariable.TypeNameFloat,
            PhpKind.String or PhpKind.PhpString => PhpVariable.TypeNameString,
            PhpKind.PhpArray => PhpArray.PhpTypeName,
            PhpKind.Object => PhpVariable.TypeNameObject,
            PhpKind.Resource => PhpResource.PhpTypeName,
            PhpKind.PhpValue => "mixed",
            _ => type.GetPhpTypeInfo().Name,
        };
    }
}
