#nullable enable

using Pchp.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Pchp.Core.Utilities;
using System.Diagnostics;
using System_DateTime = System.DateTime;
using System.Globalization;

namespace Pchp.Library
{
    [PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Core)]
    public static class Miscellaneous
    {
        /// <summary>
        /// Gets "zend" engine version compatible version string.
        /// </summary>
        public static string zend_version() => "3." + Environment.PHP_MINOR_VERSION + ".0" + ContextExtensions.GetRuntimeVersionSuffix();

        /// <summary>
        /// Find out whether an extension is loaded.
        /// </summary>
        /// <param name="extension_name">The extension name.</param>
        /// <returns>Returns <c>TRUE</c> if the extension identified by name is loaded, <c>FALSE</c> otherwise.</returns>
        public static bool extension_loaded(string extension_name) => Context.IsExtensionLoaded(extension_name);

        /// <summary>
        /// Returns an array with names of all loaded native extensions.
        /// </summary>
        /// <param name="zend_extensions">Only return Zend extensions.</param>
        public static PhpArray get_loaded_extensions(bool zend_extensions = false)
        {
            if (zend_extensions)
            {
                throw new NotImplementedException(nameof(zend_extensions));
            }

            var extensions = Context.GetLoadedExtensions();
            var result = new PhpArray(extensions.Count);

            foreach (var e in extensions)
            {
                result.Add(PhpValue.Create(e));
            }

            return result;
        }

        /// <summary>
		/// Returns an array with names of the functions of a native extension.
		/// </summary>
        /// <param name="extension_name">Internal extension name (e.g. <c>sockets</c>).</param>
        /// <returns>The array of function names or <c>null</c> if the <paramref name="extension_name"/> is not loaded.</returns>
        [return: CastToFalse]
        public static PhpArray? get_extension_funcs(string extension_name)
        {
            var result = new PhpArray();
            foreach (var e in Context.GetRoutinesByExtension(extension_name))
            {
                result.Add(PhpValue.Create(e.Name));
            }

            // gets NULL (FALSE) if there are no functions
            return result.Count != 0 ? result : null;
        }

        ///// <summary>
        ///// Returns an array of all currently active resources, optionally filtered by resource type.
        ///// </summary>
        ///// <param name="ctx">Runtime context.</param>
        ///// <param name="type">
        ///// If defined, this will cause get_resources() to only return resources of the given type. A list of resource types is available.
        ///// If the string <code>Unknown</code> is provided as the type, then only resources that are of an unknown type will be returned.
        ///// If omitted, all resources will be returned.
        ///// </param>
        ///// <returns>Returns an array of currently active resources, indexed by resource number.</returns>
        //[return: NotNull]
        //public static PhpArray get_resources(Context ctx, string type = null)
        //{
        //    throw new NotSupportedException();
        //}

        #region get_required_files, get_included_files

        /// <summary>
        /// Returns an array of included file paths.
        /// </summary>
        /// <returns>The array of paths to included files (without duplicates).</returns>
        public static PhpArray get_required_files(Context ctx) => get_included_files(ctx);

        /// <summary>
        /// Returns an array of included file paths.
        /// </summary>
        /// <returns>The array of paths to included files (without duplicates).</returns>
        public static PhpArray get_included_files(Context ctx)
        {
            var result = new PhpArray();

            foreach (var script in ctx.GetIncludedScripts())
            {
                result.Add((PhpValue)System.IO.Path.GetFullPath(System.IO.Path.Combine(ctx.RootPath, script.Path)));
            }

            //
            return result;
        }

        #endregion

        public static bool gc_enabled()
        {
            return true;    // status of the circular reference collector
        }

        /// <summary>
        /// Forces collection of any existing garbage cycles.
        /// </summary>
        public static void gc_collect_cycles() => GC.Collect();

        /// <summary>Ignored.</summary>
        public static void gc_enable() { }

        /// <summary>Ignored.</summary>
        public static void gc_disable() { }

        /// <summary>Ignored.</summary>
        public static int gc_mem_caches() => 0;
    }
}

namespace Pchp.Library.Standard
{
    [PhpExtension(PhpExtensionAttribute.KnownExtensionNames.Standard)]
    public static class Miscellaneous
    {
        #region microtime, hrtime

        /// <summary>
        /// Returns the string "msec sec" where sec is the current time measured in the number of seconds
        /// since the Unix Epoch (0:00:00 January 1, 1970 GMT), and msec is the microseconds part.
        /// </summary>
        /// <returns>String containing number of miliseconds, space and number of seconds.</returns>
        public static string microtime()
        {
            // time from 1970
            TimeSpan fromUnixEpoch = System_DateTime.UtcNow - DateTimeUtils.UtcStartOfUnixEpoch;

            // seconds part to return
            long seconds = (long)fromUnixEpoch.TotalSeconds;

            // only remaining time less than one second
            TimeSpan mSec = fromUnixEpoch.Subtract(new TimeSpan(seconds * 10000000)); // convert seconds to 100 ns
            double remaining = ((double)mSec.Ticks) / 10000000; // convert from 100ns to seconds

            return Core.Convert.ToString(remaining) + " " + seconds.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Returns the fractional time in seconds from the start of the UNIX epoch.
        /// </summary>
        /// <param name="returnDouble"><c>true</c> to return the double, <c>false</c> to return string.</param>
        /// <returns><see cref="string"/> containing number of miliseconds, space and number of seconds
        /// if <paramref name="returnDouble"/> is <c>false</c> and <see cref="double"/>
        /// containing the fractional count of seconds otherwise.</returns>
        public static PhpValue microtime(bool returnDouble)
        {
            if (returnDouble)
                return PhpValue.Create((System_DateTime.UtcNow - DateTimeUtils.UtcStartOfUnixEpoch).TotalSeconds);
            else
                return PhpValue.Create(microtime());
        }

        /// <summary>
        /// Get the system's high resolution time.
        /// </summary>
        /// <param name="get_as_number">
        /// Whether the high resolution time should be returned as array or number.
        /// Default is to return the value as array.
        /// </param>
        /// <returns>
        /// Returns nanoseconds of internal system counter.
        /// If <paramref name="get_as_number"/> is <c>false</c>, the return value is split to array <code>[seconds, nanoseconds]</code>.
        /// </returns>
        /// <remarks>Internally the function uses <see cref="Stopwatch"/> which depends on the current platform implementation.</remarks>
        public static PhpValue hrtime(bool get_as_number = false)
        {
            var ticks = Stopwatch.GetTimestamp();

            const long ns = 1_000_000_000;

            // convert ticks to nanoseconds
            var seconds = ticks / Stopwatch.Frequency;
            var nanoseconds = (ticks - (seconds * Stopwatch.Frequency)) * ns / Stopwatch.Frequency;

            if (get_as_number)
            {
                return seconds * ns + nanoseconds;
            }
            else
            {
                // [seconds, nanoseconds]
                return new PhpArray(2) { seconds, nanoseconds };
            }
        }

        #endregion

        #region gettimeofday

        /// <summary>
        /// Gets time information.
        /// </summary>
        /// <remarks>
        /// It returns <see cref="PhpArray"/> containing the following 4 entries:
        /// <list type="table">
        /// <item><term><c>"sec"</c></term><description>Unix timestamp (seconds since the Unix Epoch)</description></item>
        /// <item><term><c>"usec"</c></term><description>microseconds</description></item>
        /// <item><term><c>"minuteswest"</c></term><description>minutes west of Greenwich (doesn't take daylight savings time in consideration)</description></item>
        /// <item><term><c>"dsttime"</c></term><description>type of DST correction (+1 or 0, determined only by the current time zone not by the time)</description></item>
        /// </list>
        /// </remarks>
        /// <returns>Associative array</returns>
        public static PhpArray gettimeofday(Context ctx)
        {
            return GetTimeOfDay(System_DateTime.UtcNow, DateTime.PhpTimeZone.GetCurrentTimeZone(ctx));
        }

        public static object gettimeofday(Context ctx, bool returnDouble)
        {
            if (returnDouble)
            {
                return (DateTime.DateTimeFunctions.GetNow(ctx) - DateTimeUtils.UtcStartOfUnixEpoch).TotalSeconds;
            }
            else
            {
                return gettimeofday(ctx);
            }
        }

        internal static PhpArray GetTimeOfDay(System_DateTime utc, TimeZoneInfo/*!*/ zone)
        {
            var local = TimeZoneInfo.ConvertTime(utc, zone);

            //int current_dst = 0;
            if (zone.IsDaylightSavingTime(local))
            {
                // TODO: current_dst
                //var rules = zone.GetAdjustmentRules();
                //for (int i = 0; i < rules.Length; i++)
                //{
                //    if (rules[i].DateStart <= local && rules[i].DateEnd >= local)
                //    {
                //        current_dst = (int)rules[i].DaylightDelta.TotalHours;
                //        break;
                //    }
                //}
            }

            const int ticks_per_microsecond = (int)TimeSpan.TicksPerMillisecond / 1000;

            var result = new PhpArray(4);

            result["sec"] = PhpValue.Create(DateTimeUtils.UtcToUnixTimeStamp(utc));
            result["usec"] = PhpValue.Create((int)(local.Ticks % TimeSpan.TicksPerSecond) / ticks_per_microsecond);
            result["minuteswest"] = PhpValue.Create((int)(utc - local).TotalMinutes);
            //result["dsttime"] = PhpValue.Create(current_dst);

            return result;
        }

        #endregion

        #region get_current_user

        /// <summary>
        /// Gets the name of the current user.
        /// </summary>
        /// <returns>The name of the current user.</returns>
        public static string get_current_user() => System.Environment.UserName;

        #endregion

        #region php_uname, memory_get_usage, php_sapi_name

        /// <summary>
        /// Retrieves specific version information about OS.
        /// </summary>
        /// <param name="mode">
        /// <list type="bullet">
        /// <term>'a'</term><description>This is the default. Contains all modes in the sequence "s n r v m".</description>
        /// <term>'s'</term><description>Operating system name, e.g. "Windows NT", "Windows 9x".</description>
        /// <term>'n'</term><description>Host name, e.g. "www.php-compiler.net".</description>
        /// <term>'r'</term><description>Release name, e.g. "5.1".</description>
        /// <term>'v'</term><description>Version information. Varies a lot between operating systems, e.g. "build 2600".</description>
        /// <term>'m'</term><description>Machine type. eg. "i586".</description>
        /// </list>
        /// </param>
        /// <returns>OS version.</returns>
        public static string php_uname(string mode = "a")
        {
            string system, host, release, version, machine;

            if (CurrentPlatform.IsWindows) system = "Windows NT";
            else if (CurrentPlatform.IsOsx) system = "OSX";
            else system = "Unix";

            host = System.Net.Dns.GetHostName();

            machine = System.Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? string.Empty;
            if (machine == "x86") machine = "i586";    // TODO

            release = "0"; // String.Concat(Environment.OSVersion.Version.Major, ".", Environment.OSVersion.Version.Minor);
            version = RuntimeInformation.OSDescription; // String.Concat("build ", Environment.OSVersion.Version.Build);

            //
            if (!string.IsNullOrEmpty(mode))
            {
                switch (mode[0])
                {
                    case 's': return system;
                    case 'r': return release;
                    case 'v': return version;
                    case 'm': return machine;
                    case 'n': return host;
                }
            }

            //
            return $"{system} {host} {release} {version} {machine}";
        }

        /// <summary>
        /// Retrieves the size of the current process working set in bytes.
        /// </summary>
        /// <param name="real_usage">
        /// "Set this to TRUE to get the real size of memory allocated from system.
        /// If not set or FALSE only the memory used by emalloc() is reported."</param>
        /// <returns>The size.</returns>
        public static long memory_get_usage(bool real_usage = false)
        {
            //if (real_usage == false)// TODO: real_usage = false
            //    PhpException.ArgumentValueNotSupported("real_usage");

            long ws = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64;
            if (ws > int.MaxValue) return int.MaxValue;
            return (int)ws;
        }

        /// <summary>
        /// Returns the peak of memory, in bytes, that's been allocated to the PHP script.
        /// </summary>
        /// <param name="real_usage">
        /// Set this to TRUE to get the real size of memory allocated from system.
        /// If not set or FALSE only the memory used by emalloc() is reported.</param>
        /// <returns>The size.</returns>
        public static long memory_get_peak_usage(bool real_usage = false)
        {
            //if (real_usage == false)// TODO: real_usage = false
            //    PhpException.ArgumentValueNotSupported("real_usage");

            long ws = System.Diagnostics.Process.GetCurrentProcess().NonpagedSystemMemorySize64;    // can't get current thread's memory
            if (ws > int.MaxValue) return int.MaxValue;
            return (int)ws;
        }

        /// <summary>
        /// Returns the type of web server interface.
        /// </summary>
        /// <returns>The "isapi" string if runned under webserver (ASP.NET works via ISAPI) or "cli" otherwise.</returns>
        public static string php_sapi_name(Context ctx) => ctx.ServerApi;

        #endregion

        #region getmypid, getlastmod, getmyuid, posix_getpid

        /// <summary>
        /// Returns the PID of the current process. 
        /// </summary>
        /// <returns>The PID.</returns>
        /// <remarks>
        /// The current thread ID instead of process ID - 
        /// oftenly used to get a unique ID of the current "request" 
        /// but PID is always the same in .NET. 
        /// In this way we get different values for different requests and also we don't expose system process ID
        /// </remarks>
        public static int getmypid()
        {
            return System.Threading.Thread.CurrentThread.ManagedThreadId;
            //return System.Diagnostics.Process.GetCurrentProcess().Id;
        }

        /// <summary>
        /// Return the process identifier of the current process.
        /// </summary>
        /// <remarks>
        /// The current thread ID instead of process ID - 
        /// oftenly used to get a unique ID of the current "request" 
        /// but PID is always the same in .NET. 
        /// In this way we get different values for different requests and also we don't expose system process ID
        /// </remarks>
        public static int posix_getpid()
        {
            return System.Threading.Thread.CurrentThread.ManagedThreadId;
            //return System.Diagnostics.Process.GetCurrentProcess().Id;
        }

        /// <summary>
        /// Gets time of last page modification. 
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <returns>The UNIX timestamp or -1 on error.</returns>
        [return: CastToFalse]
        public static long getlastmod(Context ctx)
        {
            try
            {
                var file = ctx.MainScriptFile.Path;
                if (file == null)
                {
                    return -1;
                }

                return DateTimeUtils.UtcToUnixTimeStamp(System.IO.File.GetLastWriteTime(System.IO.Path.Combine(ctx.RootPath, file)).ToUniversalTime());
            }
            catch (System.Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// Not supported.
        /// </summary>
        /// <returns>Zero.</returns>
        [return: CastToFalse]
        public static int getmyuid()
        {
            PhpException.FunctionNotSupported(nameof(getmyuid));
            return -1;
        }

        #endregion

        /// <summary>
        /// gethostname() gets the standard host name for the local machine. 
        /// </summary>
        /// <returns>Returns a string with the hostname on success, otherwise FALSE is returned. </returns>
        [return: CastToFalse]
        public static string? gethostname()
        {
            string? host;
            try
            {
                host = System.Net.Dns.GetHostName();
            }
            catch
            {
                host = null;
            }

            return host;
        }

        /// <summary>
        /// This function flushes all response data to the client and finishes the request.
        /// This allows for time consuming tasks to be performed without leaving the connection to the client open.
        /// </summary>
        public static bool fastcgi_finish_request(Context ctx)
        {
            var webctx = ctx.HttpPhpContext;
            if (webctx != null)
            {
                try
                {
                    // finish the request
                    webctx.Flush(endRequest: true);

                    return true;
                }
                catch (ObjectDisposedException)
                {
                    // already ended
                }
            }

            //
            return false;
        }

        /// <summary>
        /// Returns a unique identifier for the current thread.
        /// </summary>
        public static int zend_thread_id() => System.Threading.Thread.CurrentThread.ManagedThreadId;

        #region Helpers

        /// <summary>
        /// Compares parts of varsions delimited by '.'.
        /// </summary>
        /// <param name="part1">A part of the first version.</param>
        /// <param name="part2">A part of the second version.</param>
        /// <returns>The result of parts comparison (-1,0,+1).</returns>
        static int CompareParts(string part1, string part2)
        {
            string[] parts = { "dev", "alpha", "a", "beta", "b", "RC", " ", "#", "pl", "p" };
            int[] order = { -1, 0, 1, 1, 2, 2, 3, 4, 5, 6, 6 };

            int i = Array.IndexOf(parts, part1);
            int j = Array.IndexOf(parts, part2);
            return Math.Sign(order[i + 1] - order[j + 1]);
        }

        /// <summary>
		/// Parses a version and splits it into an array of parts.
		/// </summary>
		/// <param name="version">The version to be parsed (can be a <B>null</B> reference).</param>
        /// <param name="result">Version parts will be added there.</param>
		/// <returns>If we collected version parts.</returns>
		/// <remarks>
		/// Non-alphanumeric characters are eliminated.
		/// The version is split in between a digit following a non-digit and by   
		/// characters '.', '-', '+', '_'. 
		/// </remarks>
		static bool VersionToArray(string version, List<string> result)
        {
            if (string.IsNullOrEmpty(version))
            {
                return false;
            }

            var sb = ObjectPools.GetStringBuilder();
            char last = '\0';

            for (int i = 0; i < version.Length; i++)
            {
                var ch = version[i];
                if (ch == '-' || ch == '+' || ch == '_' || ch == '.')
                {
                    if (last != '.')
                    {
                        sb.Append(last = '.');
                    }
                }
                else if (i > 0 && (char.IsDigit(ch) ^ char.IsDigit(version[i - 1])))
                {
                    if (last != '.')
                    {
                        sb.Append('.');
                    }
                    sb.Append(last = ch);
                }
                else if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(last = ch);
                }
                else
                {
                    if (last != '.')
                    {
                        sb.Append(last = '.');
                    }
                }
            }

            // split into {result}
            int from = 0;
            for (int i = 0; i < sb.Length; i++)
            {
                if (sb[i] == '.')
                {
                    result.Add(sb.ToString(from, i - from));
                    from = i + 1;
                }
            }
            
            if (from < sb.Length)
            {
                result.Add(sb.ToString(from, sb.Length - from));
            }
            
            //
            ObjectPools.Return(sb);
            return true;
        }

        #endregion

        [return: CastToFalse]
        public static string? phpversion(string? extension = null)
        {
            if (extension != null)
            {
#if DEBUG // too distracting with WordPress, won't be fixed anyways
                PhpException.FunctionNotSupported(nameof(phpversion));
#endif
                return null; // false;
            }

            return Library.Environment.PHP_MAJOR_VERSION + "." + Library.Environment.PHP_MINOR_VERSION + "." + Library.Environment.PHP_RELEASE_VERSION;
        }

        /// <summary>
        /// Compares two "PHP-standardized" version number strings.
        /// </summary>
        public static int version_compare(string version1, string version2)
        {
            var v1 = ListPool<string>.Pool.Get();
            var v2 = ListPool<string>.Pool.Get();

            try
            {

                VersionToArray(version1, v1);
                VersionToArray(version2, v2);

                int result;

                for (int i = 0; i < Math.Max(v1.Count, v2.Count); i++)
                {
                    string item1 = (i < v1.Count) ? v1[i] : " ";
                    string item2 = (i < v2.Count) ? v2[i] : " ";

                    if (item1.Length == 0) item1 = "0";
                    if (item2.Length == 0) item2 = "0";

                    if (char.IsDigit(item1[0]) && char.IsDigit(item2[0]))
                    {
                        result = Comparison.Compare(Pchp.Core.Convert.StringToLongInteger(item1), Pchp.Core.Convert.StringToLongInteger(item2));
                    }
                    else
                    {
                        result = CompareParts(char.IsDigit(item1[0]) ? "#" : item1, char.IsDigit(item2[0]) ? "#" : item2);
                    }

                    if (result != 0)
                    {
                        return result;
                    }
                }

            }
            finally
            {
                ListPool<string>.Pool.Return(v1);
                ListPool<string>.Pool.Return(v2);
            }

            return 0;
        }

        /// <summary>
        /// The body of the three-argument <c>version_compare</c> (<see cref="StandardPhp7.version_compare"/>, <see cref="StandardPhp8.version_compare"/>):
        /// compares two "PHP-standardized" version number strings with <paramref name="operator"/>.
        /// An operator that is not a comparison operator is a <c>ValueError</c> at PHP 8; PHP 7 silently uses the first operator
        /// in <see cref="s_php7Operators"/> that <paramref name="operator"/> is a prefix of (<c>null</c> counts as <c>""</c>), else returns <c>null</c>.
        /// </summary>
        internal static bool? VersionCompare(Context ctx, string version1, string version2, string @operator)
        {
            var compare = version_compare(version1, version2);
            var result = CompareByOperator(compare, @operator);
            if (result.HasValue) return result;

            ctx.ArgumentValueError(nameof(version_compare), 3, nameof(@operator), "must be a valid comparison operator", php7: null);
            var php7Operator = Array.Find(s_php7Operators, op => op.StartsWith(@operator ?? string.Empty, StringComparison.Ordinal));
            return php7Operator != null ? CompareByOperator(compare, php7Operator) : null;
        }

        /// <summary>The comparison operators in the order PHP 7 tries them (ext/standard/versioning.c).</summary>
        static readonly string[] s_php7Operators = { "<", "lt", "<=", "le", ">", "gt", ">=", "ge", "==", "=", "eq", "!=", "<>", "ne" };

        /// <summary>
        /// The result of <paramref name="compare"/> (a <c>version_compare</c> result) under <paramref name="operator"/>,
        /// or <c>null</c> if <paramref name="operator"/> is not a comparison operator.
        /// </summary>
        static bool? CompareByOperator(int compare, string @operator)
        {
            switch (@operator)
            {
                case "<":
                case "lt": return compare < 0;

                case "<=":
                case "le": return compare <= 0;

                case ">":
                case "gt": return compare > 0;

                case ">=":
                case "ge": return compare >= 0;

                case "==":
                case "=":
                case "eq": return compare == 0;

                case "!=":
                case "<>":
                case "ne": return compare != 0;

                default: return null;
            }
        }

        /// <summary>
        /// Loads extension dynamically.
        /// </summary>
        public static bool dl(string library)
        {
            PhpException.FunctionNotSupported(nameof(dl));
            return false;
        }

        #region usleep, sleep

        /// <summary>
        /// The body of <c>usleep</c> (<see cref="StandardPhp7.usleep"/>, <see cref="StandardPhp8.usleep"/>):
        /// delays execution in microseconds, or returns <c>false</c> after PHP 7's warning if <paramref name="microseconds"/> is negative.
        /// </summary>
        internal static bool USleep(Context ctx, long microseconds)
        {
            if (microseconds < 0) { ctx.ArgumentValueError(nameof(StandardPhp8.usleep), 1, nameof(microseconds), "must be greater than or equal to 0", "Number of microseconds must be greater than or equal to 0"); return false; }
            System.Threading.Thread.Sleep((int)(microseconds / 1000L));
            return true;
        }

        /// <summary>
        /// The body of <c>sleep</c> (<see cref="StandardPhp7.sleep"/>, <see cref="StandardPhp8.sleep"/>):
        /// delays execution and returns <c>0</c>, or <c>null</c> after PHP 7's warning if <paramref name="seconds"/> is negative.
        /// </summary>
        internal static int? Sleep(Context ctx, long seconds)
        {
            if (seconds < 0) { ctx.ArgumentValueError(nameof(StandardPhp8.sleep), 1, nameof(seconds), "must be greater than or equal to 0", "Number of seconds must be greater than or equal to 0"); return null; }
            System.Threading.Thread.Sleep((int)(seconds * 1000L));
            return 0;
        }

        /// <summary>
        /// Delay for a number of seconds and nanoseconds.
        /// </summary>
        /// <returns><c>true</c>, or <c>false</c> after PHP 7's warning if an argument is negative.</returns>
        public static bool time_nanosleep(Context ctx, long seconds, long nanoseconds)
        {
            if (seconds < 0) { ctx.ArgumentValueError(nameof(time_nanosleep), 1, nameof(seconds), "must be greater than or equal to 0", "The seconds value must be greater than 0"); return false; }
            if (nanoseconds < 0) { ctx.ArgumentValueError(nameof(time_nanosleep), 2, nameof(nanoseconds), "must be greater than or equal to 0", "The nanoseconds value must be greater than 0"); return false; }
            System.Threading.Thread.Sleep((int)(seconds * 1000L + nanoseconds / 1000000L));
            return true;
        }

        /// <summary>
        /// Makes the script sleep until the specified <paramref name="timestamp"/>.
        /// </summary>
        /// <param name="timestamp">The timestamp when the script should wake.</param>
        /// <returns>Returns <c>TRUE</c> on success or <c>FALSE</c> on failure.</returns>
        /// <exception cref="PhpException">If the specified timestamp is in the past, this function will generate a <c>E_WARNING</c>.</exception>
        public static bool time_sleep_until(double timestamp)
        {
            var now = (System.DateTime.UtcNow - DateTimeUtils.UtcStartOfUnixEpoch).TotalSeconds;    // see microtime(TRUE)
            var sleep_ms = (timestamp - now) * 1000.0;

            if (sleep_ms > 0.0)
            {
                System.Threading.Thread.Sleep((int)sleep_ms);
                return true;
            }
            else
            {
                // note: php throws warning even if time is current time

                PhpException.Throw(PhpError.Warning, Resources.LibResources.time_sleep_until_in_past);
                return false;
            }
        }

        #endregion

        /// <summary>
        /// Checks the given <paramref name="assertion"/> and take appropriate action if its result is <c>FALSE</c>.
        /// </summary>
        /// <param name="ctx">Runtime context.</param>
        /// <param name="assertion"></param>
        /// <param name="action"></param>
        /// <returns>Assertion value.</returns>
        public static bool assert(Context ctx, PhpValue assertion, PhpValue action = default)
        {
            // TODO: check assertion is enabled

            if (assertion.IsString())
            {
                PhpException.InvalidArgumentType(nameof(assertion), PhpVariable.TypeNameBoolean);
                return true;
            }

            return ctx.Assert((bool)assertion, action);
        }
    }
}
