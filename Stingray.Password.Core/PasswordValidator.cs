using Stingray.Password.Data;

namespace Stingray.Password.Core;

public static class PasswordValidator
{
    public static string Validate(string password, PasswordOptions options)
    {
        string error = OptionsValidator.Validate(options);
        if (error.Length > 0)
        {
            return error;
        }

        if (string.IsNullOrEmpty(password) || !options.Length.Contains(password.Length))
        {
            return "Password length is outside the selected range.";
        }

        string letters = new(password.Where(char.IsAsciiLetter).ToArray());
        return CheckCounts(password, options)
            ?? CheckPositions(password, letters, options)
            ?? CheckWords(letters, options)
            ?? string.Empty;
    }

    private static string? CheckCounts(string password, PasswordOptions options)
    {
        int numbers = password.Count(char.IsAsciiDigit);
        int uppercase = password.Count(char.IsAsciiLetterUpper);
        int lowercase = password.Count(char.IsAsciiLetterLower);
        int symbols = password.Length - numbers - uppercase - lowercase;
        if (!options.Numbers.Contains(numbers))
        {
            return "Number count is outside the selected range.";
        }

        if (!options.AvailableSpecials.Contains(symbols))
        {
            return "Special character count is outside the selected range.";
        }

        if (!options.Uppercase.Contains(uppercase))
        {
            return "Uppercase count is outside the selected range.";
        }

        return lowercase < options.MinimumLowercase
            ? "Too few lowercase letters." : null;
    }

    private static string? CheckPositions(string password, string letters,
        PasswordOptions options)
    {
        var placement = new Placement(letters, options.Style);
        int gap = 0;
        foreach (char character in password)
        {
            if (char.IsAsciiLetter(character))
            {
                gap++;
                continue;
            }

            bool digit = char.IsAsciiDigit(character);
            if (!digit && !options.Symbols.Contains(character))
            {
                return "The password contains a character outside the allowed set.";
            }

            Positions position = digit ? options.NumberPosition : options.SpecialPosition;
            if (!placement.Allows(position, gap))
            {
                return digit ? "Check the number position." : "Check the special character position.";
            }
        }

        return null;
    }

    private static string? CheckWords(string letters, PasswordOptions options)
    {
        if (options.Style == WordStyles.Unreadable)
        {
            return null;
        }

        if (letters.Length == 0 || !char.IsAsciiLetterUpper(letters[0]))
        {
            return "Each word must start with a capital letter.";
        }

        if (!options.Words.Contains(letters.Count(char.IsAsciiLetterUpper)))
        {
            return "Word count is outside the selected range.";
        }

        int start = 0;
        for (int index = 1; index <= letters.Length; index++)
        {
            if (index == letters.Length || char.IsAsciiLetterUpper(letters[index]))
            {
                string word = letters[start..index].ToLowerInvariant();
                if (!MatchesStyle(word, options.Style))
                {
                    return "A word does not match the selected word style.";
                }
                start = index;
            }
        }

        return null;
    }

    private static bool MatchesStyle(string word, WordStyles style)
    {
        if (style == WordStyles.PopularWords)
        {
            return EnglishDictionary.OfLength(word.Length).Contains(word);
        }

        if (style == WordStyles.AllWords)
        {
            return EnglishDictionary.Contains(word);
        }

        return word.Length is >= EnglishDictionary.ShortestWord
            and <= GenerationPlan.LongestNonsense
            && LetterGenerator.IsPronounceable(word)
            && !EnglishDictionary.Contains(word);
    }
}
