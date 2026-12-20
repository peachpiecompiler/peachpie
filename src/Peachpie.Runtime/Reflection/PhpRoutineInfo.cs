#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Pchp.Core.Reflection
{
    /// <summary>
    /// Runtime information about a function.
    /// </summary>
    [DebuggerDisplay("{Name,nq}")]
    [DebuggerNonUserCode]
    public abstract class RoutineInfo : IPhpCallable, ICloneable
    {
        /// <summary>
        /// Index to the routine slot.
        /// <c>0</c> is an uninitialized index.
        /// </summary>
        public int Index { get; internal set; }

        /// <summary>
        /// Gets value indicating the routine was declared in a users code.
        /// Otherwise the function is a library function.
        /// </summary>
        public bool IsUserFunction => Index > 0;

        /// <summary>
        /// Gets the routine name, cannot be <c>null</c> or empty.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets routine callable delegate.
        /// </summary>
        public abstract PhpCallable PhpCallable { get; }

        /// <summary>
        /// Invokes the routine.
        /// </summary>
        public virtual PhpValue Invoke(Context ctx, object? target, PhpValue p0) => Invoke(ctx, target, MemoryMarshal.CreateReadOnlySpan(ref p0, 1));

        /// <summary>
        /// Invokes the routine.
        /// </summary>
        public virtual PhpValue Invoke(Context ctx, object? target, params ReadOnlySpan<PhpValue> arguments) => PhpCallable(ctx, arguments);
        
        //ulong _aliasedParams; // bit field corresponding to parameters that are passed by reference
        //_routineFlags;    // routine requirements, accessibility

        // TODO: PHPDoc

        /// <summary>
        /// Gets methods representing the routine.
        /// </summary>
        public abstract MethodInfo[] Methods { get; }

        /// <summary>
        /// Gets the method declaring type.
        /// Might get <c>null</c> if the routine represents a global function or a delegate.
        /// </summary>
        public abstract PhpTypeInfo? DeclaringType { get; }

        /// <summary>Target instance when binding the MethodInfo call.</summary>
        internal virtual object? Target => null;

        /// <summary>
        /// Invokes the routine converting the arguments as the caller would, given its packed <c>ConversionCallSite</c>
        /// (the caller's <c>strict_types</c> mode and language version). <c>0</c> converts in the routine's own mode, as <see cref="Invoke(Context, object?, ReadOnlySpan{PhpValue})"/>.
        /// Routines the runtime does not bind itself ignore <paramref name="callsite"/>.
        /// </summary>
        internal virtual PhpValue InvokeWithCallSite(Context ctx, object? target, int callsite, ReadOnlySpan<PhpValue> arguments) => Invoke(ctx, target, arguments);

        /// <summary>
        /// Delegate bound for one packed <c>ConversionCallSite</c>.
        /// An application runs one language version and calls come from strict files only, so one cached slot per routine is enough.
        /// </summary>
        internal sealed class CallSiteBound<TDelegate>
        {
            public readonly int CallSite;
            public readonly TDelegate Delegate;

            CallSiteBound(int callsite, TDelegate @delegate)
            {
                CallSite = callsite;
                Delegate = @delegate;
            }

            /// <summary>Gets the delegate in <paramref name="slot"/> for <paramref name="callsite"/>, binding it on first use.</summary>
            public static TDelegate Get<TState>(ref CallSiteBound<TDelegate>? slot, int callsite, TState state, Func<TState, int, TDelegate> bind)
            {
                var bound = slot;
                if (bound == null || bound.CallSite != callsite)
                {
                    slot = bound = new CallSiteBound<TDelegate>(callsite, bind(state, callsite));
                }

                return bound.Delegate;
            }
        }

        protected RoutineInfo(int index, string name)
        {
            Index = index;
            Name = name;
        }

        /// <summary>
        /// Used by compiler generated code.
        /// Creates instance of <see cref="RoutineInfo"/> representing a user PHP function.
        /// </summary>
        /// <param name="name">Function name.</param>
        /// <param name="handle">CLR method handle.</param>
        /// <param name="overloads">Additional method handles of the method overloads.</param>
        /// <returns>Instance of routine info with uninitialized slot index and unbound delegate.</returns>
        public static RoutineInfo CreateUserRoutine(string name, RuntimeMethodHandle handle, params RuntimeMethodHandle[] overloads) => PhpRoutineInfo.Create(name, handle, overloads);

        /// <summary>
        /// Creates instance of <see cref="RoutineInfo"/> representing a CLR methods (handling overloads).
        /// </summary>
        /// <param name="name">Function name.</param>
        /// <param name="handles">CLR methods.</param>
        /// <returns>Instance of routine info with uninitialized slot index and unbound delegate.</returns>
        public static RoutineInfo CreateUserRoutine(string name, MethodInfo[] handles) => PhpMethodInfo.Create(0, name, handles);

        /// <summary>
        /// Creates user routine from a CLR delegate.
        /// </summary>
        /// <param name="name">PHP routine name.</param>
        /// <param name="delegate">.NET delegate.</param>
        /// <returns>Instance of routine info with uninitialized slot index and unbound delegate.</returns>
        public static RoutineInfo CreateUserRoutine(string name, Delegate @delegate) => new DelegateRoutineInfo(name, @delegate);

        #region IPhpCallable

        PhpValue IPhpCallable.Invoke(Context ctx, params ReadOnlySpan<PhpValue> arguments) => Invoke(ctx, Target, arguments);

        PhpValue IPhpCallable.ToPhpValue() => PhpValue.Null;

        #endregion

        object ICloneable.Clone() => this;
    }

    [DebuggerNonUserCode]
    internal class PhpRoutineInfo : RoutineInfo
    {
        readonly RuntimeMethodHandle _handle;
        PhpCallable? _lazyDelegate;

        /// <summary>
        /// CLR method handle.
        /// </summary>
        protected RuntimeMethodHandle Handle => _handle;

        public override int GetHashCode() => _handle.GetHashCode();

        public override MethodInfo[] Methods => new[] { GetMethodFromHandle(_handle) };

        public override PhpTypeInfo? DeclaringType => null;

        public override PhpCallable PhpCallable => _lazyDelegate ?? BindDelegate();

        PhpCallable BindDelegate() => _lazyDelegate = Dynamic.BinderHelpers.BindToPhpCallable(Methods);

        CallSiteBound<PhpCallable>? _lazyCallSiteDelegate;

        internal override PhpValue InvokeWithCallSite(Context ctx, object? target, int callsite, ReadOnlySpan<PhpValue> arguments) => callsite == 0
            ? Invoke(ctx, target, arguments)
            : CallSiteBound<PhpCallable>.Get(ref _lazyCallSiteDelegate, callsite, this, static (routine, cs) => Dynamic.BinderHelpers.BindToPhpCallable(routine.Methods, cs))(ctx, arguments);

        private static MethodInfo/*!*/GetMethodFromHandle(RuntimeMethodHandle handle) => (MethodInfo)(MethodBase.GetMethodFromHandle(handle) ?? throw new InvalidOperationException());

        internal static PhpRoutineInfo Create(string name, RuntimeMethodHandle handle, params RuntimeMethodHandle[] overloads)
        {
            return (overloads.Length == 0)
                ? new PhpRoutineInfo(name, handle)
                : new PhpRoutineInfoWithOverloads(name, handle, overloads);
        }

        protected PhpRoutineInfo(string name, RuntimeMethodHandle handle)
            : base(0, name)
        {
            _handle = handle;
        }

        #region PhpRoutineInfoWithOverloads

        sealed class PhpRoutineInfoWithOverloads : PhpRoutineInfo
        {
            readonly RuntimeMethodHandle[] _overloads;

            public PhpRoutineInfoWithOverloads(string name, RuntimeMethodHandle handle, RuntimeMethodHandle[] overloads)
                : base(name, handle)
            {
                _overloads = overloads ?? throw new ArgumentNullException(nameof(overloads));
            }

            public override MethodInfo[] Methods
            {
                get
                {
                    var overloads = _overloads;

                    // [Method] + Overloads

                    var methods = new MethodInfo[1 + overloads.Length];
                    methods[0] = GetMethodFromHandle(Handle);
                    for (int i = 0; i < overloads.Length; i++)
                    {
                        methods[1 + i] = GetMethodFromHandle(overloads[i]);
                    }

                    //
                    return methods;
                }
            }
        }

        #endregion
    }

    /// <summary>Represents anonymous function with special <see cref="Closure"/> parameter.</summary>
    [DebuggerNonUserCode]
    internal sealed class PhpAnonymousRoutineInfo : PhpRoutineInfo
    {
        public PhpAnonymousRoutineInfo(string name, RuntimeMethodHandle handle)
            : base(name, handle)
        {
        }
    }

    [DebuggerNonUserCode]
    internal class DelegateRoutineInfo : RoutineInfo
    {
        readonly Delegate _delegate;
        PhpInvokable? _lazyInvokable;

        /// <summary>
        /// Cache of already bound methods,
        /// avoids unnecessary allocations and dynamic code emit.
        /// </summary>
        static readonly Dictionary<MethodInfo, PhpInvokable> s_bound = new Dictionary<MethodInfo, PhpInvokable>();

        public override MethodInfo[] Methods => new[] { _delegate.GetMethodInfo() };

        public override PhpTypeInfo? DeclaringType => null;

        internal override object? Target => _delegate.Target;

        public override int GetHashCode() => _delegate.GetHashCode();

        internal PhpInvokable PhpInvokable => _lazyInvokable ?? BindDelegate();

        PhpInvokable BindDelegate()
        {
            var method = _delegate.GetMethodInfo();

            if (!s_bound.TryGetValue(method, out _lazyInvokable))   // TODO: RW lock
            {
                lock (s_bound)
                {
                    s_bound[method] = _lazyInvokable = Dynamic.BinderHelpers.BindToPhpInvokable(new[] { method });
                }
            }

            //
            return _lazyInvokable;
        }

        public override PhpCallable PhpCallable => (ctx, args) => PhpInvokable(ctx, Target, args);

        public override PhpValue Invoke(Context ctx, object? target, params ReadOnlySpan<PhpValue> arguments) => PhpInvokable(ctx, target, arguments);
        
        public DelegateRoutineInfo(string name, Delegate @delegate)
            : base(0, name)
        {
            _delegate = @delegate ?? throw new ArgumentNullException(nameof(@delegate));
        }
    }

    [DebuggerNonUserCode]
    internal class ClrRoutineInfo : RoutineInfo
    {
        PhpCallable? _lazyDelegate;

        MethodInfo[] _methods;

        public override MethodInfo[] Methods => _methods;

        public override PhpTypeInfo? DeclaringType => null;

        public override PhpCallable PhpCallable => _lazyDelegate ?? BindDelegate();

        PhpCallable BindDelegate()
        {
            return _lazyDelegate = Dynamic.BinderHelpers.BindToPhpCallable(Methods);
        }

        CallSiteBound<PhpCallable>? _lazyCallSiteDelegate;

        internal override PhpValue InvokeWithCallSite(Context ctx, object? target, int callsite, ReadOnlySpan<PhpValue> arguments) => callsite == 0
            ? Invoke(ctx, target, arguments)
            : CallSiteBound<PhpCallable>.Get(ref _lazyCallSiteDelegate, callsite, this, static (routine, cs) => Dynamic.BinderHelpers.BindToPhpCallable(routine.Methods, cs))(ctx, arguments);

        public ClrRoutineInfo(int index, string name, MethodInfo method)
            : base(index, name)
        {
            _methods = new MethodInfo[] { method };
        }

        internal void AddOverload(MethodInfo method)
        {
            if (Array.IndexOf(_methods, method) < 0)
            {
                Array.Resize(ref _methods, _methods.Length + 1);
                _methods[_methods.Length - 1] = method;

                //
                _lazyDelegate = null;
                _lazyCallSiteDelegate = null;
            }
        }
    }

    /// <summary>
    /// PHP routine representing class methods.
    /// </summary>
    [DebuggerNonUserCode]
    internal class PhpMethodInfo : RoutineInfo
    {
        #region PhpMethodInfoWithBoundType

        sealed class PhpMethodInfoWithBoundType : PhpMethodInfo
        {
            public override PhpTypeInfo LateStaticType { get; }

            public PhpMethodInfoWithBoundType(int index, string name, MethodInfo[] methods, PhpTypeInfo lateStaticType)
                : base(index, name, methods)
            {
                LateStaticType = lateStaticType ?? throw new ArgumentNullException(nameof(lateStaticType));
            }
        }

        #endregion

        /// <summary>
        /// Creates instance of <see cref="PhpMethodInfo"/>.
        /// </summary>
        public static PhpMethodInfo Create(int index, string name, MethodInfo[] methods, PhpTypeInfo? callertype = null)
        {
            if (callertype != null)
            {
                if (callertype.Type.IsClass && methods.Any(Dynamic.BinderHelpers.HasLateStaticParameter))
                {
                    // if method requires late static bound type, remember it:
                    return new PhpMethodInfoWithBoundType(index, name, methods, lateStaticType: callertype);
                }

                // reuse PhpMethodInfo from base type if possible
                if (AllDeclaredInBase(methods, callertype.Type) &&
                    callertype.BaseType != null &&
                    callertype.BaseType.RuntimeMethods[name] is PhpMethodInfo frombase)
                {
                    return frombase;
                }
            }

            return new PhpMethodInfo(index, name, methods);
        }

        static bool AllDeclaredInBase(MethodInfo[] methods, Type callertype)
        {
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].DeclaringType == callertype) return false;
            }

            return true;
        }

        PhpInvokable? _lazyDelegate;

        /// <summary>
        /// Array of CLR methods. Cannot be <c>null</c> or empty.
        /// </summary>
        public override MethodInfo[] Methods => _methods;
        readonly MethodInfo[] _methods;

        public override PhpTypeInfo DeclaringType => _methods[0].DeclaringType.GetPhpTypeInfo();

        /// <summary>Optional. Bound static type.</summary>
        public virtual PhpTypeInfo? LateStaticType => null;

        protected PhpMethodInfo(int index, string name, MethodInfo[] methods)
            : base(index, name)
        {
            _methods = methods;
        }

        internal PhpInvokable PhpInvokable => _lazyDelegate ?? BindDelegate();

        PhpInvokable BindDelegate()
        {
            return _lazyDelegate = Dynamic.BinderHelpers.BindToPhpInvokable(_methods, LateStaticType);
        }

        CallSiteBound<PhpInvokable>? _lazyCallSiteDelegate;

        internal override PhpValue InvokeWithCallSite(Context ctx, object? target, int callsite, ReadOnlySpan<PhpValue> arguments) => callsite == 0
            ? Invoke(ctx, target, arguments)
            : CallSiteBound<PhpInvokable>.Get(ref _lazyCallSiteDelegate, callsite, this, static (routine, cs) => Dynamic.BinderHelpers.BindToPhpInvokable(routine._methods, routine.LateStaticType, cs))(ctx, target, arguments);

        public override PhpCallable PhpCallable
        {
            get
            {
                Debug.Assert(_methods.All(TypeMembersUtils.s_isMethodStatic));
                return (ctx, args) => Invoke(ctx, null, args);
            }
        }

        public override PhpValue Invoke(Context ctx, object? target, params ReadOnlySpan<PhpValue> arguments) => PhpInvokable(ctx, target, arguments);
    }
}
