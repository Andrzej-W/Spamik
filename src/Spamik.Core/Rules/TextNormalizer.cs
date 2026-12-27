using System.Globalization;
using System.Text;

namespace Spamik.Core.Rules;

internal static class TextNormalizer
{
    /// <summary>
    /// Brings texts to one form, so that they compare correctly regardless of the character set used in the message.
    /// For example "ą" can be a single character or "a" followed by a combining ogonek. Invisible characters, which
    /// spammers insert to break up words, are removed.
    /// </summary>
    public static string Normalize(string text) => IsPrintableAscii(text) ? text : Clean(text, removeInvisible: true);

    /// <summary>
    /// Prepares a text for display. Line breaks and other control characters become spaces, and characters that
    /// change the writing direction are removed, because they can make an address look like another one.
    /// </summary>
    public static string ToDisplayText(string text) =>
        IsPrintableAscii(text) ? text : Clean(text, removeInvisible: false);

    private static string Clean(string text, bool removeInvisible)
    {
        var builder = new StringBuilder(text.Length);

        // EnumerateRunes replaces invalid surrogates, which Normalize would reject.
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsControl(rune))
            {
                builder.Append(' ');
            }
            else if (!IsDirectionMark(rune) && !(removeInvisible && Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format))
            {
                builder.Append(rune);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool IsDirectionMark(Rune rune) => rune.Value is (>= 0x202A and <= 0x202E) or (>= 0x2066 and <= 0x2069);

    private static bool IsPrintableAscii(string text) => !text.AsSpan().ContainsAnyExceptInRange(' ', '~');
}
