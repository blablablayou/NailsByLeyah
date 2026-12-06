using System.Text;

namespace NailsByLeah.Api.Validation;

/// <summary>
/// Keeps slurs and common profanity out of names and usernames. Look-alike characters (n1gga, $hit, f@ck), symbols
/// between letters (n*gga, n-i-g-g-a) and repeated letters (niggaaa) are ignored, so the same word is caught however
/// it is typed. Only whole words are compared, so "class" or "assess" are never blocked.
/// </summary>
public static class ProfanityFilter
{
    private static readonly string[] Terms =
    {
        "nigga", "nigger", "ngga", "fuck", "fack", "fucker", "fucking", "shit", "bitch", "bastard", "asshole",
        "cunt", "pussy", "dick", "puta", "putangina", "tangina", "gago", "tanga", "ulol", "bobo", "tarantado",
        "lintik", "pakyu",
    };

    private static readonly HashSet<string> Blocked = Terms.Select(Collapse).ToHashSet();

    /// <summary>True when any word in the text, or the whole text with its spacing removed, is a blocked term.</summary>
    public static bool IsBlocked(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        // The spacing is removed before collapsing, so letters split by spaces ("n i g g a") still merge their repeats.
        return words.Select(Collapse).Any(Blocked.Contains) || Blocked.Contains(Collapse(string.Concat(words)));
    }

    private static string Collapse(string word)
    {
        var letters = new StringBuilder();
        foreach (var ch in word.ToLowerInvariant())
        {
            var letter = Letter(ch);
            if (letter is null) continue; // a symbol or punctuation, ignored
            if (letters.Length > 0 && letters[^1] == letter) continue; // a repeated letter counts once
            letters.Append(letter.Value);
        }
        return letters.ToString();
    }

    private static char? Letter(char ch) => ch switch
    {
        >= 'a' and <= 'z' => ch,
        '1' or '!' or '|' => 'i',
        '0' => 'o',
        '3' => 'e',
        '4' or '@' => 'a',
        '5' or '$' => 's',
        '7' => 't',
        _ => null,
    };
}
