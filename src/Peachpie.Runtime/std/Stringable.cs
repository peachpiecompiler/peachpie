using System.ComponentModel;
using Pchp.Core;

/// <summary>
/// Built-in interface for classes that implement the __toString().
/// </summary>
[EditorBrowsable(EditorBrowsableState.Advanced)]
[PhpType(PhpTypeAttribute.InheritName), PhpExtension("Core"), PhpLanguageVersion("8.0", null)]
public interface Stringable
{
    /// <summary>
    /// Converts object to string.
    /// </summary>
    string __toString();
}
