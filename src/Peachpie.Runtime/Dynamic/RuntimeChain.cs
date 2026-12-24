using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Text;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core.Reflection;

namespace Pchp.Core.Dynamic
{
    /// <summary>
    /// Describes what operation is being performed within the <see cref="IRuntimeChain"/>.
    /// </summary>
    public enum RuntimeChainOperation : sbyte
    {
        End = 0,

        Value,   // local variable or evaluated value

        Property,   // resolving property

        ArrayItem,  // resolving array item
    }

    /// <summary>
    /// Describes an operation of accessing a variable/property/item in runtime.
    /// This operation will be defined by compiler and value resolved by runtime dynamically.
    /// </summary>
    public interface IRuntimeChain
    {
        /// <summary>
        /// Gets the operation type.
        /// </summary>
        RuntimeChainOperation Operation { get; }

        PhpValue GetValue(PhpValue value, Context ctx, Type classContext);

        PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext);

        // TODO: SetValue()

        ///// <summary>
        ///// Gets expression providing <c>read</c> operation.
        ///// The result type of the expression may be anything and it has to be converted to the target type.
        ///// </summary>
        //DynamicMetaObject BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context);

        ///// <summary>
        ///// Gets expression providing <c>readref</c> operation.
        ///// The result type of the expression is <see cref="PhpAlias"/>.
        ///// </summary>
        //DynamicMetaObject BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context);
    }
}

namespace Pchp.Core.Dynamic.RuntimeChain
{
    [DebuggerDisplay("$${Next}")]
    [DebuggerNonUserCode]
    public struct Value<TNext> : IRuntimeChain where TNext : IRuntimeChain
    {
        public TNext Next; // can be "ChainEnd"

        public RuntimeChainOperation Operation => RuntimeChainOperation.Value;

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext)
        {
            return Next.GetValue(value, ctx, classContext);
        }

        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext)
        {
            return Next.GetAlias(ref Ensure(ref value), ctx, classContext);
        }

        ref PhpValue Ensure(ref PhpValue value)
        {
            Debug.Assert(Next.Operation != RuntimeChainOperation.End);

            switch (Next.Operation)
            {
                case RuntimeChainOperation.Value:
                    break;

                case RuntimeChainOperation.Property:
                    PhpValue.EnsureObject(ref value);
                    break;

                case RuntimeChainOperation.ArrayItem:
                    PhpValue.EnsureArray(ref value);
                    break;

                default:
                    throw new InvalidOperationException();
            }

            //
            return ref value;
        }

        //public DynamicMetaObject BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    var result = receiver;

        //    // load & unwrap <receiver>
        //    if (receiver.Expression.Type == Cache.Types.IndirectLocal)
        //    {
        //        // Template: <receiver>.Value
        //        result = new DynamicMetaObject(
        //            Expression.Property(receiver.Expression, Cache.IndirectLocal.Value),
        //            BindingRestrictions.Empty,
        //            ((IndirectLocal)receiver.Value).Value);
        //    }
        //    else if (receiver.Expression.Type == typeof(PhpAlias))
        //    {
        //        // Template: <receiver>.Value
        //        result = new DynamicMetaObject(
        //            Expression.Field(receiver.Expression, Cache.PhpAlias.Value),
        //            BindingRestrictions.Empty,
        //            ((PhpAlias)receiver.Value).Value);
        //    }

        //    // chain:
        //    return (Next.Operation != RuntimeChainOperation.End)
        //        ? Next.BindRead(result, Expression.Field(self, "Next"), classContext, context)
        //        : result;
        //}

        //public DynamicMetaObject BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}
    }

    /// <summary>A static storage location, resolved by the ordinary property binders.</summary>
    [DebuggerNonUserCode]
    public struct StaticProperty<TNext> : IRuntimeChain where TNext : IRuntimeChain
    {
        public TNext Next;
        public string Name;

        public RuntimeChainOperation Operation => RuntimeChainOperation.Value;

        PhpValue _snapshot;
        bool _hasSnapshot;

        /// <summary>
        /// Captures PHP fields by value before later arguments are evaluated,
        /// while keeping the original storage available for reference arguments.
        /// </summary>
        public void CaptureValue(Context ctx, PhpTypeInfo type, RuntimeTypeHandle scope)
        {
            if (type.IsPhpType && BinderHelpers.TryResolveDeclaredProperty(type, Type.GetTypeFromHandle(scope), true, Name, out var property) &&
                property is PhpPropertyInfo.ClrFieldProperty)
            {
                var value = property.GetValue(ctx, null).GetValue();
                _snapshot = value.DeepCopy();
                _hasSnapshot = true;
            }
        }

        static readonly CallSite<Func<CallSite, TargetTypeParam, Context, CallerTypeParam, NameParam<string>, PhpValue>> s_value =
            CallSite<Func<CallSite, TargetTypeParam, Context, CallerTypeParam, NameParam<string>, PhpValue>>.Create(
                BinderFactory.GetField(null, default, typeof(PhpValue).TypeHandle, AccessMask.Read));

        static readonly CallSite<Func<CallSite, TargetTypeParam, Context, CallerTypeParam, NameParam<string>, PhpAlias>> s_alias =
            CallSite<Func<CallSite, TargetTypeParam, Context, CallerTypeParam, NameParam<string>, PhpAlias>>.Create(
                BinderFactory.GetField(null, default, typeof(PhpAlias).TypeHandle, AccessMask.ReadRef));

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext)
        {
            var result = _hasSnapshot ? _snapshot : s_value.Target(s_value, new TargetTypeParam((PhpTypeInfo)value.Object), ctx,
                new CallerTypeParam(classContext?.TypeHandle ?? default), new NameParam<string>(Name));
            return Next.GetValue(result, ctx, classContext);
        }

        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext)
        {
            var alias = s_alias.Target(s_alias, new TargetTypeParam((PhpTypeInfo)value.Object), ctx,
                new CallerTypeParam(classContext?.TypeHandle ?? default), new NameParam<string>(Name));
            if (Next.Operation == RuntimeChainOperation.End)
            {
                return alias;
            }
            var result = PhpValue.Create(alias);
            return Next.GetAlias(ref result, ctx, classContext);
        }
    }

    [DebuggerDisplay("->{Name,nq}{Next}")]
    [DebuggerNonUserCode]
    public struct Property<TNext> : IRuntimeChain where TNext : IRuntimeChain
    {
        public TNext Next; // can be "ChainEnd"

        public string Name;

        public RuntimeChainOperation Operation => RuntimeChainOperation.Property;

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext)
        {
            var receiver = value.AsObject();
            if (receiver != null)
            {
                // CONSIDER: value = Operators.PropertyGetValue( .. )

                var t = receiver.GetPhpTypeInfo();
                if (BinderHelpers.TryResolveDeclaredProperty(t, classContext, false, Name, out var p))
                {
                    value = p.GetValue(ctx, receiver);
                }
                else
                {
                    value = Operators.RuntimePropertyGetValue(ctx, t, receiver, propertyName: Name, quiet: false);
                }

                return Next.GetValue(value, ctx, classContext);
            }
            else
            {
                PhpException.VariableMisusedAsObject(value, false);
                return PhpValue.Null;
            }
        }

        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext)
        {
            var receiver = PhpValue.EnsureObject(ref value);
            var t = receiver.GetPhpTypeInfo();

            PhpValue tmp;

            if (BinderHelpers.TryResolveDeclaredProperty(t, classContext, false, Name, out var prop))
            {
                switch (Next.Operation)
                {
                    case RuntimeChainOperation.Property:
                        tmp = PhpValue.FromClass(prop.EnsureObject(ctx, receiver));
                        break;

                    case RuntimeChainOperation.ArrayItem:
                        tmp = PhpValue.Create(prop.EnsureArray(ctx, receiver));
                        break;

                    case RuntimeChainOperation.End:
                        return prop.EnsureAlias(ctx, receiver);

                    default:
                        throw new InvalidOperationException();
                }
            }
            else
            {
                // Template: runtimeflds.Contains(key) ? runtimeflds.EnsureObject(key) : ( __get(key) ?? runtimeflds.EnsureObject(key))

                var runtimeFields = t.GetRuntimeFields(receiver);
                if (runtimeFields == null || !runtimeFields.Contains(Name))
                {
                    //
                    var __get = t.RuntimeMethods[TypeMethods.MagicMethods.__get];
                    if (__get != null)
                    {
                        // NOTE: magic methods must have public visibility, therefore the visibility check is unnecessary

                        // int subkey1 = access.Write() ? 1 : access.Unset() ? 2 : access.Isset() ? 3 : 4;
                        int subkey = Name.GetHashCode() ^ (1 << 4/*subkey1*/);

                        using (var token = new Context.RecursionCheckToken(ctx, receiver, subkey))
                        {
                            if (!token.IsInRecursion)
                            {
                                tmp = __get.Invoke(ctx, receiver, Name);
                                return Next.GetAlias(ref tmp, ctx, classContext);
                            }
                        }
                    }
                }

                if (runtimeFields == null)
                {
                    runtimeFields = t.EnsureRuntimeFields(receiver);
                }

                //

                switch (Next.Operation)
                {
                    case RuntimeChainOperation.Property:
                        tmp = PhpValue.FromClass(runtimeFields.EnsureItemObject(Name));
                        break;

                    case RuntimeChainOperation.ArrayItem:
                        tmp = PhpValue.Create(runtimeFields.EnsureItemArray(Name));
                        break;

                    case RuntimeChainOperation.End:
                        return runtimeFields.EnsureItemAlias(Name);

                    default:
                        throw new InvalidOperationException();
                }
            }

            // chain:
            return Next.GetAlias(ref tmp, ctx, classContext);
        }

        ///// <summary>
        ///// Already loaded value if any.
        ///// </summary>
        //internal PhpValue Value;

        //public DynamicMetaObject BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    if (BinderHelpers.TryTargetAsObject(receiver, out var instance))
        //    {
        //        Expression expr;
        //        object value;
        //        var restrictions = receiver.Restrictions.Merge(instance.Restrictions);

        //        var receiver_type = instance.RuntimeType.GetPhpTypeInfo();

        //        var p = BinderHelpers.ResolveDeclaredProperty(receiver_type, classContext, @static: false, name: Name);
        //        if (p != null)
        //        {
        //            // field is simple instance field/property:
        //            // Template: <receiver>.<field>
        //            expr = p.Bind(context.Expression, instance.Expression);
        //            value = p.GetValue(null, instance.Value);
        //        }
        //        else
        //        {
        //            // resolve the value and
        //            // remember it so it won't get evaluated twice!
        //            this.Value = Operators.RuntimePropertyGetValue((Context)context.Value, receiver_type, instance.Value, Name);

        //            // property is more complex (runtime field or magic method has to be called)
        //            // Cache the value, since it might be used for further restrictions and evaluation itself.

        //            // Template: self.Value.IsDefault ? (self.Value = <RuntimePropertyGetValue>) : self.Value;
        //            var self_value = Expression.Field(self, "Value");
        //            expr = Expression.Condition(
        //                test: Expression.Property(self_value, Cache.Properties.PhpValue_IsDefault), // self.Value.IsDefault
        //                ifTrue: Expression.Assign(self_value, Expression.Call(Cache.Operators.RuntimePropertyGetValue.Method, context.Expression, Expression.Constant(receiver_type), instance.Expression, Expression.Constant(Name))),
        //                ifFalse: self_value);
        //            value = (object)this.Value;
        //        }

        //        //
        //        //if (NameIsDynamic)
        //        {
        //            // Name == self.<Name>
        //            restrictions = BindingRestrictions.GetExpressionRestriction(
        //                    Expression.Equal(Expression.Constant(Name), Expression.Field(self, "Name")))
        //                .Merge(restrictions);
        //        }

        //        var result = new DynamicMetaObject(expr, restrictions, value);

        //        if (Next.Operation != RuntimeChainOperation.End)
        //        {
        //            return Next.BindRead(result, Expression.Field(self, "Next"), classContext, context);
        //        }
        //        else
        //        {
        //            return result;
        //        }
        //    }
        //    else
        //    {
        //        // invalid receiver type:
        //        // VariableMisusedAsObject( receiver, false )
        //        // return;
        //        return new DynamicMetaObject(
        //            BinderHelpers.VariableMisusedAsObject(receiver.Expression, false),
        //            receiver.Restrictions.Merge(instance.Restrictions)
        //            );
        //    }
        //}

        //public DynamicMetaObject BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}
    }

    [DebuggerDisplay("[{Key,nq}]{Next}")]
    [DebuggerNonUserCode]
    public struct ArrayItem<TNext> : IRuntimeChain where TNext : IRuntimeChain
    {
        public TNext Next; // can be "ChainEnd"

        public PhpValue Key;

        public RuntimeChainOperation Operation => RuntimeChainOperation.ArrayItem;

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext)
        {
            value = value.GetArrayItem(Key);

            return (Next.Operation != RuntimeChainOperation.End)
                ? Next.GetValue(value, ctx, classContext)
                : value;
        }

        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext)
        {
            PhpValue tmp;

            if (value.AsObject() is ArrayAccess arrayaccess)
            {
                // special case for ArrayAccess avoids conversion to IntStringKey

                tmp = arrayaccess.offsetGet(Key);

                switch (Next.Operation)
                {
                    case RuntimeChainOperation.ArrayItem:
                        tmp = PhpValue.EnsureAlias(ref tmp);
                        break;

                    case RuntimeChainOperation.Property:
                        tmp = PhpValue.FromClass(PhpValue.EnsureObject(ref tmp));
                        break;

                    case RuntimeChainOperation.End:
                        return PhpValue.EnsureAlias(ref tmp);

                    default:
                        throw new InvalidOperationException();
                }
            }
            else
            {
                var arr = PhpValue.EnsureArray(ref value);

                switch (Next.Operation)
                {
                    case RuntimeChainOperation.ArrayItem:
                        tmp = PhpValue.Create(arr.EnsureItemArray(Key));
                        break;

                    case RuntimeChainOperation.Property:
                        tmp = PhpValue.FromClass(arr.EnsureItemObject(Key));
                        break;

                    case RuntimeChainOperation.End:
                        return arr.EnsureItemAlias(Key);

                    default:
                        throw new InvalidOperationException();
                }
            }

            //
            return Next.GetAlias(ref tmp, ctx, classContext);
        }

        //public DynamicMetaObject BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}

        //public DynamicMetaObject BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}
    }

    [DebuggerDisplay("[]{Next}")]
    [DebuggerNonUserCode]
    public struct ArrayNewItem<TNext> : IRuntimeChain where TNext : IRuntimeChain
    {
        public TNext Next; // can be "ChainEnd"

        public RuntimeChainOperation Operation => RuntimeChainOperation.ArrayItem;

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext)
        {
            throw new NotSupportedException();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext)
        {
            // Match EnsureArray's ordinary fast path without running CLR
            // storage tests or growing the hot method enough to prevent inlining.
            if (value.TypeCode == PhpTypeCode.PhpArray)
            {
                return AppendToPhpArray(value.Array, ctx, classContext);
            }
            if (value.TypeCode == PhpTypeCode.Alias && value.Alias is PhpValueAlias cell && cell.Value.TypeCode == PhpTypeCode.PhpArray)
            {
                return AppendToPhpArray(cell.Value.Array, ctx, classContext);
            }
            return GetAliasSlow(ref value, ctx, classContext);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        PhpAlias AppendToPhpArray(PhpArray array, Context ctx, Type classContext)
        {
            var item = PhpValue.Null;
            var result = Next.GetAlias(ref item, ctx, classContext);
            ((IPhpArray)array).AddValue(item);
            return result;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        PhpAlias GetAliasSlow(ref PhpValue value, Context ctx, Type classContext)
        {
            var list = value.AsObject() switch
            {
                System.Collections.IList direct => direct,
                Operators.ListAsPhpArray adapter => adapter.List,
                _ => null,
            };
            if (Next.Operation == RuntimeChainOperation.End && list != null)
            {
                var index = list.Count;
                ClrItemWriteBack.AddDefault(list);
                return new Operators.ClrItemAlias(Operators.EnsureArray(list), list, new IntStringKey(index), ctx);
            }

            var result = PhpValue.Null;
            var alias = Next.GetAlias(ref result, ctx, classContext);

            PhpValue.EnsureArray(ref value).AddValue(result);

            return alias;
        }

        //public DynamicMetaObject BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}

        //public DynamicMetaObject BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context)
        //{
        //    throw new NotImplementedException();
        //}
    }

    [DebuggerDisplay(";")]
    [DebuggerNonUserCode]
    public readonly struct ChainEnd : IRuntimeChain // void struct
    {
        RuntimeChainOperation IRuntimeChain.Operation => RuntimeChainOperation.End; // -1

        public PhpAlias GetAlias(ref PhpValue value, Context ctx, Type classContext) => PhpValue.EnsureAlias(ref value);

        public PhpValue GetValue(PhpValue value, Context ctx, Type classContext) => value;

        //DynamicMetaObject IRuntimeChain.BindRead(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context) => throw new InvalidOperationException();

        //DynamicMetaObject IRuntimeChain.BindReadRef(DynamicMetaObject receiver, Expression self, Type classContext, DynamicMetaObject context) => throw new InvalidOperationException();
    }

    /// <summary>Typed CLR indexer writes for ref/out write-back; PHP arrays keep their reference semantics.</summary>
    static class ClrItemWriteBack
    {
        sealed class Accessors
        {
            internal readonly Action<Context, object, PhpValue, PhpValue> Set;
            internal readonly Action<object> AddDefault;

            internal Accessors(Type type)
            {
                var ctx = Expression.Parameter(typeof(Context), "ctx");
                var receiver = Expression.Parameter(typeof(object), "receiver");
                var key = Expression.Parameter(typeof(PhpValue), "key");
                var value = Expression.Parameter(typeof(PhpValue), "value");
                Expression slot = null;
                Type element = null;
                Type list = null;

                if (type.IsArray && type.GetArrayRank() == 1)
                {
                    element = type.GetElementType();
                    slot = Expression.ArrayAccess(Expression.Convert(receiver, type), ConvertExpression.Bind(key, typeof(int), ctx));
                }
                else
                {
                    foreach (var candidate in type.GetInterfaces())
                    {
                        if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IList<>))
                        {
                            list = candidate;
                            element = list.GenericTypeArguments[0];
                            slot = Expression.Property(Expression.Convert(receiver, list), "Item", ConvertExpression.Bind(key, typeof(int), ctx));
                            break;
                        }
                    }
                }

                if (slot != null)
                {
                    Set = Expression.Lambda<Action<Context, object, PhpValue, PhpValue>>(
                        Expression.Block(Expression.Assign(slot, element == typeof(object) ? ConvertExpression.Bind_ToClr(value, ctx) : ConvertExpression.Bind(value, element, ctx)), Expression.Empty()),
                        ctx, receiver, key, value).Compile();
                }
                else
                {
                    Set = (c, r, k, v) => Operators.EnsureArray(r).SetItemValue(k, v);
                }

                if (list != null)
                {
                    var collection = typeof(ICollection<>).MakeGenericType(element);
                    AddDefault = Expression.Lambda<Action<object>>(
                        Expression.Call(Expression.Convert(receiver, collection), collection.GetMethod("Add"),
                            Expression.Default(element)), receiver).Compile();
                }
                else
                {
                    AddDefault = r => Operators.EnsureArray(r).AddValue(PhpValue.Null);
                }
            }
        }

        static readonly ConditionalWeakTable<Type, Accessors> s_accessors = new();

        internal static void SetValue(Context ctx, object receiver, PhpValue key, PhpValue value)
            => s_accessors.GetValue(receiver.GetType(), t => new Accessors(t)).Set(ctx, receiver, key, value);

        internal static void AddDefault(object receiver)
            => s_accessors.GetValue(receiver.GetType(), t => new Accessors(t)).AddDefault(receiver);
    }
}
