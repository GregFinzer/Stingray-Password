using System.Security.Cryptography;
using System.Text;
using Stingray.Password.Data;

namespace Stingray.Password.Core;

internal static class LetterGenerator
{
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Onsets = "bcdfghjklmnprstvwz";
    private const string Vowels = "aeiou";
    private const string Endings = "bdfgklmnprstxz";
    private const int PairLength = 2;
    private static readonly string[] Clusters =
        ["bl", "br", "ch", "cl", "cr", "dr", "fl", "fr", "gl", "gr",
         "pl", "pr", "sh", "sk", "sl", "sm", "sn", "sp", "st", "tr"];

    internal static int Pick(this Limits range) =>
        RandomNumberGenerator.GetInt32(range.Minimum, range.Maximum + 1);

    internal static string Create(PasswordOptions options, int count, int words)
    {
        if (options.Style == WordStyles.Unreadable)
        {
            return MixedLetters(options, count);
        }

        int longest = GenerationPlan.MaximumWordLength(options.Style);
        int shortest = EnglishDictionary.ShortestWord;
        var result = new StringBuilder(count);
        for (int remaining = words - 1; remaining >= 0; remaining--)
        {
            int available = count - result.Length;
            int length;
            if (options.Style == WordStyles.AllWords)
            {
                int[] lengths = EnglishWordLengths.Available
                    .Where(value => EnglishWordLengths.CanMake(remaining, available - value)).ToArray();
                length = lengths[RandomNumberGenerator.GetInt32(lengths.Length)];
            }
            else
            {
                var lengths = new Limits(shortest, longest);
                length = lengths.Intersect(available - remaining * longest,
                    available - remaining * shortest).Pick();
            }
            string word = options.Style switch
            {
                WordStyles.PopularWords => DictionaryWord(EnglishDictionary.OfLength(length)),
                WordStyles.AllWords => DictionaryWord(EnglishDictionary.AllOfLength(length)),
                _ => Nonsense(length)
            };
            result.Append(char.ToUpperInvariant(word[0])).Append(word.AsSpan(1));
        }

        return result.ToString();
    }

    private static string MixedLetters(PasswordOptions options, int count)
    {
        int maximum = count - options.MinimumLowercase;
        int upper = options.Uppercase.Intersect(0, maximum).Pick();
        char[] letters = RandomNumberGenerator.GetItems<char>(Lowercase, count);
        for (int index = 0; index < upper; index++)
        {
            letters[index] = char.ToUpperInvariant(letters[index]);
        }

        RandomNumberGenerator.Shuffle<char>(letters);
        return new string(letters);
    }

    private static string DictionaryWord(IReadOnlyList<string> words) =>
        words[RandomNumberGenerator.GetInt32(words.Count)];

    internal static bool IsPronounceable(string word)
    {
        int start = 0;
        while (start < word.Length - 1)
        {
            if (!Vowels.Contains(word[start + 1]))
            {
                if (!Clusters.Contains(word.Substring(start, PairLength)))
                {
                    return false;
                }
                start++;
            }
            else if (!Onsets.Contains(word[start]))
            {
                return false;
            }

            if (start + 1 >= word.Length || !Vowels.Contains(word[start + 1]))
            {
                return false;
            }
            start += PairLength;
        }

        return start == word.Length || Endings.Contains(word[start]);
    }

    private static string Nonsense(int length)
    {
        string candidate;
        do
        {
            candidate = BuildSyllables(length);
        } while (EnglishDictionary.Contains(candidate));

        return candidate;
    }

    private static string BuildSyllables(int length)
    {
        var word = new StringBuilder(length);
        while (length - word.Length > PairLength)
        {
            int remaining = length - word.Length;
            bool useCluster = remaining > EnglishDictionary.ShortestWord
                && RandomNumberGenerator.GetInt32(2) == 0;
            if (useCluster)
            {
                word.Append(Clusters[RandomNumberGenerator.GetInt32(Clusters.Length)]);
            }
            else
            {
                word.Append(RandomCharacter(Onsets));
            }

            word.Append(RandomCharacter(Vowels));
        }

        if (length - word.Length == PairLength)
        {
            word.Append(RandomCharacter(Onsets)).Append(RandomCharacter(Vowels));
        }
        else
        {
            word.Append(RandomCharacter(Endings));
        }

        return word.ToString();
    }

    internal static char RandomCharacter(string values) =>
        values[RandomNumberGenerator.GetInt32(values.Length)];
}
