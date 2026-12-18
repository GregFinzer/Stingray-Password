using Stingray.Password.Data;

namespace Stingray.Password.Core;

internal readonly record struct GenerationPlan(int Words, Limits Letters)
{
    internal const int LongestNonsense = 16;

    internal static int MaximumWordLength(WordStyles style) =>
        style switch
        {
            WordStyles.PopularWords => EnglishDictionary.LongestWord,
            WordStyles.AllWords => EnglishDictionary.LongestEnglishWord,
            _ => LongestNonsense
        };

    internal int PickLetters(WordStyles style) => style == WordStyles.AllWords
        ? EnglishWordLengths.PickTotal(Words, Letters) : Letters.Pick();

    internal static GenerationPlan[] Find(PasswordOptions options)
    {
        Limits letters = AvailableLetters(options);
        if (options.Style == WordStyles.Unreadable)
        {
            return letters.IsEmpty ? [] : [new GenerationPlan(0, letters)];
        }

        var plans = new List<GenerationPlan>();
        Limits words = options.Words.Intersect(options.Uppercase.Minimum,
            options.Uppercase.Maximum);
        int longest = MaximumWordLength(options.Style);
        for (int count = words.Minimum; count <= words.Maximum; count++)
        {
            int minimum = Math.Max(count * (options.Style == WordStyles.AllWords ? 1 : EnglishDictionary.ShortestWord),
                count + options.MinimumLowercase);
            Limits possible = letters.Intersect(minimum, count * longest);
            if (!possible.IsEmpty && (options.Style != WordStyles.AllWords || EnglishWordLengths.HasTotal(count, possible)))
            {
                plans.Add(new GenerationPlan(count, possible));
            }
        }

        return plans.ToArray();
    }

    private static Limits AvailableLetters(PasswordOptions options)
    {
        int minimum = options.Uppercase.Minimum + options.MinimumLowercase;
        int required = options.Length.Minimum - options.Numbers.Maximum
            - options.AvailableSpecials.Maximum;
        int capacity = options.Length.Maximum - options.Numbers.Minimum
            - options.AvailableSpecials.Minimum;
        return new Limits(Math.Max(minimum, required), capacity);
    }
}
