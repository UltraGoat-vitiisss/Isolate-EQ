using System.Text.RegularExpressions;

namespace IsolateEQ;

// The standard cable's newer releases can expose a secondary 16-channel
// playback endpoint. It is not a second cable. We still refuse automatic
// switching if it carries audio, or if other cable pairs are present.
public static class CableEndpointRules
{
    public static bool IsAuxiliary16Channel(string name)=>
        name.Contains("VB-Audio Virtual Cable",StringComparison.OrdinalIgnoreCase)
        && Regex.IsMatch(name,@"^\s*(?:\d+\s*-\s*)?CABLE In 16 Ch\s*\(",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
}
