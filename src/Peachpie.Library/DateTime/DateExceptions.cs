using System;
using Pchp.Core;

namespace Pchp.Library.DateTime
{
    // PHP 8.3 date exception hierarchy (ext/date/php_date.stub.php).
    // Only the classes PeachPie throws so far are declared.

    /// <summary>
    /// Parent class for all date exceptions (PHP 8.3+).
    /// </summary>
    [PhpType(PhpTypeAttribute.InheritName), PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Date)]
    public class DateException : Spl.Exception
    {
        [PhpFieldsOnlyCtor]
        protected DateException() { }

        public DateException(string message = "", long code = 0, Spl.Throwable previous = null)
            : base(message, code, previous)
        {
        }
    }

    /// <summary>
    /// Thrown by <see cref="DatePeriod"/> when it is constructed from invalid arguments (PHP 8.3+).
    /// </summary>
    [PhpType(PhpTypeAttribute.InheritName), PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Date)]
    public class DateMalformedPeriodStringException : DateException
    {
        [PhpFieldsOnlyCtor]
        protected DateMalformedPeriodStringException() { }

        public DateMalformedPeriodStringException(string message = "", long code = 0, Spl.Throwable previous = null)
            : base(message, code, previous)
        {
        }
    }
}
