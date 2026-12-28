using System.Text;

namespace Peachpie.NET.Sdk.Tools
{
    internal static class ResponseFileUtilities
    {
        // Response-file parsing preserves literal backslashes, including PHP
        // namespace separators. Escape embedded quotes and place trailing
        // backslashes outside the quotes so they cannot escape the closing quote.
        public static string QuoteArgument(string argument)
        {
            if (argument.IndexOf('"') < 0 &&
                (argument.Length == 0 || argument[argument.Length - 1] != '\\'))
            {
                return "\"" + argument + "\"";
            }

            var result = new StringBuilder(argument.Length + 2);
            result.Append('"');
            int backslashes = 0;
            foreach (char c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                result.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes);
                result.Append(c);
                backslashes = 0;
            }
            result.Append('"');
            result.Append('\\', backslashes);
            return result.ToString();
        }
    }
}
