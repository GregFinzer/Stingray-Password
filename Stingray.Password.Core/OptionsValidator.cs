using static Stingray.Password.Core.PasswordOptions;

namespace Stingray.Password.Core;

public static class OptionsValidator
{
    public static string Validate(PasswordOptions options)
    {
        string error = ValidateRanges(options);
        if (error.Length > 0)
        {
            return error;
        }

        if (!Enum.IsDefined(options.Style) ||
            !Enum.IsDefined(options.NumberPosition) ||
            !Enum.IsDefined(options.SpecialPosition))
        {
            return "Select a word style and both character positions.";
        }

        error = ValidateSymbols(options);
        if (error.Length > 0)
        {
            return error;
        }

        return GenerationPlan.Find(options).Length > 0 ? string.Empty :
            "The counts cannot fit this length. Check word lengths, case and character counts.";
    }

    private static string ValidateRanges(PasswordOptions options)
    {
        if (options.Count is < 1 or > BatchLimit)
        {
            return $"Passwords to generate must be between 1 and {BatchLimit}.";
        }

        if (options.MinimumLowercase is < 0 or > LengthLimit)
        {
            return $"Minimum lowercase must be between 0 and {LengthLimit}.";
        }

        return Check(options.Length, "Length", 1)
            ?? Check(options.Numbers, "Numbers")
            ?? Check(options.Specials, "Special characters")
            ?? Check(options.Uppercase, "Uppercase letters")
            ?? Check(options.Words, "Words",
                options.Style == WordStyles.Unreadable ? 0 : 1)
            ?? string.Empty;
    }

    private static string? Check(Limits range, string label, int minimum = 0)
    {
        if (range.Minimum < minimum || range.Maximum < minimum ||
            range.Maximum > LengthLimit || range.Minimum > LengthLimit)
        {
            return $"{label} must be between {minimum} and {LengthLimit}.";
        }

        return range.IsEmpty
            ? $"{label} maximum must be at least the minimum." : null;
    }

    private static string ValidateSymbols(PasswordOptions options)
    {
        if (string.IsNullOrEmpty(options.Symbols))
        {
            return options.Specials.Minimum > 0
                ? "Enter valid special characters or set their minimum to zero."
                : string.Empty;
        }

        return options.Symbols.Any(IsInvalidSymbol)
            ? "Special characters must be punctuation or symbols without spaces."
            : string.Empty;
    }

    private static bool IsInvalidSymbol(char value) =>
        !(char.IsPunctuation(value) || char.IsSymbol(value));
}
