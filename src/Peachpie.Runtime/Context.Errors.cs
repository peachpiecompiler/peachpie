using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Pchp.Core
{
    partial class Context
    {
        // Runtime diagnostics do not always receive a Context argument.
        // Keep their reporting mask local to the asynchronous execution flow.
        static readonly System.Threading.AsyncLocal<Context> s_errorContext = new System.Threading.AsyncLocal<Context>();
        readonly Context _previousErrorContext;

        internal static Context CurrentErrorContext
        {
            get
            {
                var ctx = s_errorContext.Value;
                while (ctx != null && ctx.IsDisposed)
                {
                    ctx = ctx._previousErrorContext;
                }

                return ctx;
            }
        }

        void EnsureErrorContext()
        {
            if (CurrentErrorContext != this)
            {
                s_errorContext.Value = this;
            }
        }

        /// <summary>
        /// Gets or sets the error reporting mask. The @ operator temporarily
        /// overrides this mask without changing its stored value.
        /// </summary>
        public PhpError ReportErrors
        {
            get => _reportErrors;
            set
            {
                if (value != (PhpError)PhpErrorSets.All || CurrentErrorContext != null)
                {
                    EnsureErrorContext();
                }

                _reportErrors = value;
            }
        }
        PhpError _reportErrors = (PhpError)PhpErrorSets.All;

        internal bool IsHandlingError { get; set; }

        /// <summary>
        /// Sets the user error handler for this context, including runtime diagnostics.
        /// </summary>
        /// <param name="handler">The handler, or <c>null</c> to restore default handling.</param>
        /// <param name="errorTypes">The severities handled by the callback.</param>
        public void SetErrorHandler(IPhpCallable handler, PhpError errorTypes)
        {
            if (handler != null)
            {
                EnsureErrorContext();
            }

            var config = Configuration.Core;
            config.UserErrorHandler = handler;
            config.UserErrorTypes = errorTypes;
        }

        /// <summary>
        /// Gets whether error reporting is disabled or enabled.
        /// </summary>
        public bool ErrorReportingDisabled => _errorReportingDisabled != 0; // && !config.ErrorControl.IgnoreAtOperator;
        int _errorReportingDisabled;

        /// <summary>
        /// Disables error reporting. Can be called for multiple times. To enable reporting again 
        /// <see cref="EnableErrorReporting"/> should be called as many times as <see cref="DisableErrorReporting"/> was.
        /// </summary>
        public void DisableErrorReporting()
        {
            EnsureErrorContext();
            _errorReportingDisabled++;
        }

        /// <summary>
        /// Enables error reporting disabled by a single call to <see cref="DisableErrorReporting"/>.
        /// </summary>
        public void EnableErrorReporting()
        {
            if (_errorReportingDisabled > 0)
                _errorReportingDisabled--;
        }

        /// <summary>
        /// Performs debug assertion.
        /// </summary>
        /// <param name="condition">Condition to be checked.</param>
        /// <param name="action">Either nothing, a message or a <c>Throwable</c>(implementing <see cref="Exception"/>).</param>
        /// <returns></returns>
        public bool Assert(bool condition, PhpValue action = default)
        {
            if (condition == false)
            {
                AssertFailed(action);
            }

            //
            return condition;
        }

        /// <summary>
        /// Invoked by runtime when PHP assertion fails.
        /// </summary>
        protected virtual void AssertFailed(PhpValue action = default)
        {
            // exception to be thrown
            var userexception = action.AsObject() as Exception;
            var usermessage = action.AsString();

            var exception = userexception ?? PhpException.AssertionErrorException(usermessage ?? string.Empty);

            throw exception;
        }
    }
}
