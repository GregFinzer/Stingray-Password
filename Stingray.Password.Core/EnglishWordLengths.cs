using Stingray.Password.Data;

namespace Stingray.Password.Core;

internal static class EnglishWordLengths
{
    internal static readonly int[] Available = Enumerable.Range(1, EnglishDictionary.LongestEnglishWord)
        .Where(length => EnglishDictionary.AllOfLength(length).Count > 0).ToArray();

    private static readonly bool[,] Possible = Build();

    internal static bool CanMake(int words, int letters) =>
        words >= 0 && words <= PasswordOptions.LengthLimit &&
        letters >= 0 && letters <= PasswordOptions.LengthLimit && Possible[words, letters];

    internal static bool HasTotal(int words, Limits letters)
    {
        for (int total = letters.Minimum; total <= letters.Maximum; total++)
            if (CanMake(words, total)) return true;
        return false;
    }

    internal static int PickTotal(int words, Limits letters)
    {
        int[] totals = Enumerable.Range(letters.Minimum, letters.Maximum - letters.Minimum + 1)
            .Where(total => CanMake(words, total)).ToArray();
        return totals[System.Security.Cryptography.RandomNumberGenerator.GetInt32(totals.Length)];
    }

    private static bool[,] Build()
    {
        const int limit = PasswordOptions.LengthLimit;
        var possible = new bool[limit + 1, limit + 1];
        possible[0, 0] = true;
        for (int words = 1; words <= limit; words++)
        {
            for (int letters = words; letters <= Math.Min(limit, words * Available[^1]); letters++)
            {
                foreach (int length in Available)
                {
                    if (length > letters) break;
                    if (possible[words - 1, letters - length])
                    {
                        possible[words, letters] = true;
                        break;
                    }
                }
            }
        }
        return possible;
    }
}
