using System.Text.RegularExpressions;

namespace Performeter.Core.Developer;

public static partial class LogLevel
{
    public static string Classify(string line)
    {
        if (Error().IsMatch(line)) return "Error";
        if (Warning().IsMatch(line)) return "Warning";
        return "Info";
    }

    [GeneratedRegex(@"\b(?:error|err|fatal|critical|fail(?:ed|ure)?|\w*exception)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex Error();

    [GeneratedRegex(@"\b(?:warn(?:ing)?|wrn)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Warning();
}
