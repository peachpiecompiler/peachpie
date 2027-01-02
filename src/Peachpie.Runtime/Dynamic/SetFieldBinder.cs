using System;
using System.Diagnostics;
using System.Dynamic;
using System.Linq;
using System.Linq.Expressions;
using Pchp.CodeAnalysis.Semantics;
using Pchp.Core.Reflection;

namespace Pchp.Core.Dynamic
{
    class SetFieldBinder : DynamicMetaObjectBinder
    {
        readonly string _name;
        readonly Type _classContext;
        readonly AccessMask _access;

        /// <summary>
        /// Packed <see cref="ConversionCallSite"/> of the store: the mode of the file of the assignment and its language version.
        /// </summary>
        readonly int _callsite;

        /// <summary>
        /// <c>void</c>, or the type of the value of the assignment the call site returns: the value as stored.
        /// </summary>
        readonly Type _returnType;

        public SetFieldBinder(string name, RuntimeTypeHandle classContext, RuntimeTypeHandle returnType, AccessMask access, int callsite)
        {
            _name = name;
            _classContext = Type.GetTypeFromHandle(classContext);
            _returnType = Type.GetTypeFromHandle(returnType);
            _access = access & AccessMask.WriteMask;
            _callsite = callsite;
        }

        public override DynamicMetaObject Bind(DynamicMetaObject target, DynamicMetaObject[] args)
        {
            bool hasTargetInstance = (target.LimitType != typeof(TargetTypeParam));

            var bound = new CallSiteContext(!hasTargetInstance)
            {
                ClassContext = _classContext,
                Name = _name,
            }
            .ProcessArgs(target, args, hasTargetInstance);

            //
            if (hasTargetInstance)
            {
                var isobject = bound.TargetType != null;
                if (isobject == false)
                {
                    // VariableMisusedAsObject
                    return new DynamicMetaObject(
                        WithValue(BinderHelpers.VariableMisusedAsObject(target.Expression, false), bound.Arguments.FirstOrDefault(), bound.Context),
                        bound.Restrictions);
                }

                // instance := (T)instance
                bound.TargetInstance = Expression.Convert(bound.TargetInstance, bound.TargetType.Type.AsType());
            }

            // value converted to the property's type, in the mode of the file of the assignment
            var value = bound.Arguments.FirstOrDefault();
            if (value != null)
            {
                value = BinderHelpers.BindStoredValue(bound.TargetType, bound.ClassContext, !hasTargetInstance, bound.Name, value, _access, _callsite, bound.Context);
            }

            if (_returnType == typeof(void))
            {
                return new DynamicMetaObject(BindSetter(bound, value), bound.Restrictions);
            }

            // Template: { stored = value; setter(stored); return stored; }
            var stored = Expression.Variable(value.Type, "stored");
            var setter = Expression.Block(new[] { stored }, Expression.Assign(stored, value), WithValue(BindSetter(bound, stored), stored, bound.Context));

            return new DynamicMetaObject(setter, bound.Restrictions);
        }

        Expression BindSetter(CallSiteContext bound, Expression value) =>
            BinderHelpers.BindField(bound.TargetType, bound.ClassContext, bound.TargetInstance, bound.Name, bound.Context, _access, value)
            ?? throw new InvalidOperationException(); // unexpected

        /// <summary>The store, followed by the value of the assignment if the call site returns it.</summary>
        Expression WithValue(Expression store, Expression value, Expression ctx) =>
            _returnType == typeof(void) || value == null ? store : Expression.Block(store, ConvertExpression.Bind(value, _returnType, ctx));
    }
}
