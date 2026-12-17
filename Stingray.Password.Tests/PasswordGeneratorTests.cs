using System.Text.RegularExpressions;
using Stingray.Password.Core;
using Stingray.Password.Data;
using Xunit;

namespace Stingray.Password.Tests;

public class PasswordGeneratorTests
{
    public static TheoryData<WordStyles, Positions, Positions> Combinations
    {
        get
        {
            var cases = new TheoryData<WordStyles, Positions, Positions>();
            foreach (WordStyles style in Enum.GetValues<WordStyles>())
            foreach (Positions numbers in Enum.GetValues<Positions>())
            foreach (Positions symbols in Enum.GetValues<Positions>())
            {
                cases.Add(style, numbers, symbols);
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void GeneratedPasswordsPassValidation(WordStyles style,
        Positions numbers, Positions symbols)
    {
        var options = new PasswordOptions
        {
            Style = style,
            NumberPosition = numbers,
            SpecialPosition = symbols,
            Numbers = new Limits(1, 4),
            Specials = new Limits(1, 3),
            Symbols = "#!",
            Uppercase = new Limits(2, 3),
            Count = 25
        };

        string[] results = PasswordGenerator.Generate(options);
        Assert.Equal(options.Count, results.Length);
        foreach (string password in results)
        {
            Assert.InRange(password.Length, 15, 20);
            Assert.InRange(password.Count(char.IsAsciiDigit), 1, 4);
            Assert.InRange(password.Count(char.IsAsciiLetterUpper), 2, 3);
            Assert.InRange(password.Count("#!".Contains), 1, 3);
            Assert.Empty(PasswordValidator.Validate(password, options));
        }
    }

    [Theory]
    [InlineData(WordStyles.PopularWords)]
    [InlineData(WordStyles.ReadableNonsense)]
    public void WordsAreCapitalizedAndMatchDictionaryPolicy(WordStyles style)
    {
        var options = new PasswordOptions
        {
            Style = style,
            NumberPosition = Positions.Left,
            SpecialPosition = Positions.Right,
            Symbols = "!",
            Words = new Limits(2, 2)
        };

        foreach (string password in PasswordGenerator.Generate(options))
        {
            Assert.Matches(@"^[0-9]{2}([A-Z][a-z]+){2}!$", password);
            foreach (Match match in Regex.Matches(password, "[A-Z][a-z]+"))
            {
                Assert.Equal(style == WordStyles.PopularWords,
                    EnglishDictionary.Contains(match.Value));
            }
        }
    }

    [Fact]
    public void ExactCountsFitEvenWhenRangesAreWide()
    {
        var options = new PasswordOptions
        {
            Style = WordStyles.Unreadable,
            NumberPosition = Positions.Center,
            SpecialPosition = Positions.Center,
            Length = new Limits(9, 9),
            Numbers = new Limits(2, 100),
            Specials = new Limits(1, 100),
            Symbols = "!",
            Uppercase = new Limits(2, 2),
            MinimumLowercase = 4
        };

        foreach (string password in PasswordGenerator.Generate(options))
        {
            Assert.Matches("^[a-zA-Z]{3}[0-9]{2}![a-zA-Z]{3}$", password);
            Assert.Equal(4, password.Count(char.IsAsciiLetterLower));
        }
    }

    [Fact]
    public void SmallestNonsenseWordIsPossible()
    {
        var options = new PasswordOptions
        {
            Length = new Limits(3, 3),
            Words = new Limits(1, 1),
            Numbers = default,
            Specials = default,
            Symbols = string.Empty
        };

        foreach (string password in PasswordGenerator.Generate(options))
        {
            Assert.Matches("^[A-Z][a-z]{2}$", password);
            Assert.False(EnglishDictionary.Contains(password));
        }
    }
}
