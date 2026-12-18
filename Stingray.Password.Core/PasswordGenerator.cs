using System.Security.Cryptography;

namespace Stingray.Password.Core;

public static class PasswordGenerator
{
    private const string Digits = "0123456789";

    /// <exception cref="ArgumentException">Invalid or impossible settings.</exception>
    public static string[] Generate(PasswordOptions options)
    {
        string error = OptionsValidator.Validate(options);
        if (error.Length > 0)
        {
            throw new ArgumentException(error, nameof(options));
        }

        GenerationPlan[] plans = GenerationPlan.Find(options);
        var passwords = new string[options.Count];
        for (int index = 0; index < passwords.Length; index++)
        {
            GenerationPlan plan = plans[RandomNumberGenerator.GetInt32(plans.Length)];
            passwords[index] = GenerateOne(options, plan);
        }

        return passwords;
    }

    private static string GenerateOne(PasswordOptions options, GenerationPlan plan)
    {
        int letters = plan.PickLetters(options.Style);
        int minimum = options.Length.Minimum - letters;
        int maximum = options.Length.Maximum - letters;
        int numbers = options.Numbers.Intersect(minimum - options.AvailableSpecials.Maximum,
            maximum - options.AvailableSpecials.Minimum).Pick();
        int specials = options.AvailableSpecials.Intersect(minimum - numbers,
            maximum - numbers).Pick();

        string text = LetterGenerator.Create(options, letters, plan.Words);
        var placement = new Placement(text, options.Style);
        placement.Insert(options.NumberPosition, Digits, numbers);
        placement.Insert(options.SpecialPosition, options.Symbols, specials);
        return placement.ToString();
    }
}
