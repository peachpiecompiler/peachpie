#nullable enable

using Pchp.Core;
using Pchp.Core.Reflection;
using Pchp.Core.Resources;
using Pchp.Library.Resources;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pchp.Library
{
    [PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Core)]
    public static class Functions
    {
        #region func_num_args, func_get_arg, func_get_args

        /// <summary>
		/// Retrieves the number of arguments passed to the current user-function.
		/// </summary>
		public static int func_num_args([ImportValue(ImportValueAttribute.ValueSpec.CallerArgs)] PhpValue[] args)
        {
            if (args == null)
            {
                //PhpException.Throw(PhpError.Warning, ErrResources.no_function_context);
                throw new InvalidOperationException(ErrResources.no_function_context);
            }

            return args.Length;
        }

        /// <summary>
        /// Retrieves an argument passed to the current user-function.
        /// </summary>
        /// <remarks><seealso cref="PhpStack.GetArgument"/></remarks>
        public static PhpValue func_get_arg(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.CallerArgs)] PhpValue[] args, int position)
        {
            if (position < 0) { ctx.ArgumentValueError(nameof(func_get_arg), 1, nameof(position), "must be greater than or equal to 0", " The argument number should be >= 0"); return PhpValue.False; }

            if (args == null)
            {
                // Argument #{0} not passed to the function/method
                PhpException.Throw(PhpError.Warning, Core.Resources.ErrResources.argument_not_passed_to_function, position.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return PhpValue.False;
            }

            if (position >= args.Length) { ctx.ArgumentValueError(nameof(func_get_arg), 1, nameof(position), "must be less than the number of the arguments passed to the currently executed function", $" Argument {position} not passed to function"); return PhpValue.False; }

            //
            return args[position].DeepCopy();
        }

        /// <summary>
        /// Returns an array of arguments of the current user-defined function. 
        /// </summary>
        /// <remarks><seealso cref="PhpStack.GetArguments"/>
        /// Also throws warning if called from global scope.</remarks>
        public static PhpArray func_get_args([ImportValue(ImportValueAttribute.ValueSpec.CallerArgs)] PhpValue[] args)
        {
            // NOTE: when called from global code, we should return FALSE,
            // but we're reporting it in compile time already

            if (args == null)
            {
                //PhpException.Throw(PhpError.Warning, ErrResources.no_function_context);
                throw new InvalidOperationException(ErrResources.no_function_context);
            }

            var result = new PhpArray(args.Length);

            for (int i = 0; i < args.Length; i++)
            {
                result.AddValue(args[i].DeepCopy());
            }

            //
            return result;
        }

        #endregion

        #region function_exists, get_defined_functions

        /// <summary>
        /// Checks the list of defined functions, both built-in and user-defined.
        /// </summary>
        /// <returns>Whether the function is declared.</returns>
        public static bool function_exists(Context ctx, string function_name)
        {
            return ctx.GetDeclaredFunction(function_name) != null;
        }

        /// <summary>
		/// Retrieves defined functions.
		/// </summary>
        /// <param name="ctx">Current runtime context.</param>
		/// <returns>
		/// The <see cref="PhpArray"/> containing two entries with keys "internal" and "user".
		/// The former's value is a <see cref="PhpArray"/> containing PHP library functions as values.
		/// The latter's value is a <see cref="PhpArray"/> containing user defined functions as values.
		/// Keys of both these arrays are integers starting from 0.
		/// </returns>
		/// <remarks>User functions which are declared conditionally and was not declared yet is considered as not existent.</remarks>
		public static PhpArray get_defined_functions(Context ctx)
        {
            var library = new PhpArray(500);
            var user = new PhpArray();

            foreach (var routine in ctx.GetDeclaredFunctions())
            {
                (routine.IsUserFunction ? user : library).AddValue(routine.Name);
            }

            //
            return new PhpArray(2)
            {
                {  "internal", library },
                { "user", user },
            };
        }

        #endregion        
    }
}

namespace Pchp.Library.Standard
{
    [PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Standard)]
    public static class Functions
    {
        #region call_user_func, call_user_func_array

        /// <summary>
		/// Calls a function or a method defined by callback with given arguments.
		/// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="function">Target callback.</param>
		/// <param name="args">The arguments.</param>
		/// <returns>The return value.</returns>
		public static PhpValue call_user_func(Context ctx, IPhpCallable function, params PhpValue[] args)
        {
            if (function == null)
            {
                PhpException.ArgumentNull("function");
                return PhpValue.Null;
            }
            else if (!PhpVariable.IsValidBoundCallback(ctx, function))
            {
                PhpException.InvalidArgument(nameof(function));
                return PhpValue.Null;
            }

            Debug.Assert(args != null);

            // invoke the callback:
            return function.Invoke(ctx, args);
        }

        /// <summary>
        /// Calls a function or a method defined by callback with arguments stored in an array.
        /// </summary>
        /// <param name="ctx">Current runtime context.</param>
        /// <param name="function">Target callback.</param>
        /// <param name="args">Arguments. Can be null.</param>
        /// <returns>The returned value.</returns>
        public static PhpValue call_user_func_array(Context ctx, IPhpCallable function, PhpArray args)
        {
            return call_user_func(ctx, function, args.GetValues());
        }

        /// <summary>
        /// Calls a user defined function or method given by the function parameter, with the following arguments.
        /// This function must be called within a method context, it can't be used outside a class.
        /// It uses the late static binding.
        /// </summary>
        public static PhpValue forward_static_call(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.CallerStaticClass)] PhpTypeInfo @static, IPhpCallable function, params PhpValue[] args)
        {
            return (function is PhpCallback phpc)
                ? phpc.BindToStatic(ctx, @static)(ctx, args)
                : call_user_func(ctx, function, args);
        }

        /// <summary>
        /// Calls a user defined function or method given by the function parameter.
        /// This function must be called within a method context, it can't be used outside a class.
        /// It uses the late static binding.
        /// All arguments of the forwarded method are passed as values, and as an array, similarly to <see cref="call_user_func_array"/>.
        /// </summary>
        public static PhpValue forward_static_call_array(Context ctx, [ImportValue(ImportValueAttribute.ValueSpec.CallerStaticClass)] PhpTypeInfo @static, IPhpCallable function, PhpArray args)
        {
            return forward_static_call(ctx, @static, function, args.GetValues());
        }

        #endregion

        #region register_shutdown_function

        /// <summary>
        /// Registers callback which will be called when script processing is complete but before the request
        /// has been complete.
        /// Function has no return value.
        /// </summary>
        /// <param name="ctx">Runtime context. Cannot be <c>null</c>.</param>
        /// <param name="function">The function which is called after main code of the script is finishes execution.</param>
        /// <param name="arguments">Parameters for the <paramref name="function"/>.</param>
        /// <remarks>
        /// Although, there is explicitly written in the PHP manual that it is not possible 
        /// to send an output to a browser via echo or another output handling functions you can actually do so.
        /// </remarks>
        public static void register_shutdown_function(Context ctx, IPhpCallable function, params PhpValue[] arguments)
        {
            if (function == null)
            {
                PhpException.ArgumentNull(nameof(function));
                return;
            }

            ctx.RegisterShutdownCallback((_ctx) => function.Invoke(_ctx, arguments));
        }

        #endregion
    }
}
