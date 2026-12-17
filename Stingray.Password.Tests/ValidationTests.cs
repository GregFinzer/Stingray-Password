using Stingray.Password.Core;
using Xunit;

namespace Stingray.Password.Tests;

public class ValidationTests
{
    public static TheoryData<PasswordOptions> InvalidSettings()
    {
        var valid = new PasswordOptions();
        var backwards = new Limits(3, 2);
        return new TheoryData<PasswordOptions>
        {
            valid with { Length = new Limits(0, 20) },
            valid with { Length = backwards },
            valid with { Numbers = backwards },
            valid with { Specials = backwards },
            valid with { Uppercase = backwards },
            valid with { Words = backwards },
            valid with { MinimumLowercase = -1 },
            valid with { Numbers = new Limits(-1, 0) },
            valid with { Symbols = "" },
            valid with { Symbols = " " },
            valid with { Symbols = "A" },
            valid with { Symbols = "!4" },
            valid with { Count = 0 },
            valid with { Count = int.MaxValue },
            valid with { Style = (WordStyles)99 },
            valid with { SpecialPosition = (Positions)99 },
            valid with { NumberPosition = (Positions)99 },
            valid with { Uppercase = new Limits(1, 1) },
            valid with { MinimumLowercase = 20 },
            valid with { Words = new Limits(0, 1) },
            valid with { Length = new Limits(500, 600) },
            valid with { Length = new Limits(1, int.MaxValue) },
            valid with { Style = WordStyles.PopularWords, Length = new Limits(31, 40) }
        };
    }

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public void InvalidOrImpossibleSettingsFailBeforeGeneration(PasswordOptions options)
    {
        Assert.NotEmpty(OptionsValidator.Validate(options));
        Assert.Throws<ArgumentException>(() => PasswordGenerator.Generate(options));
    }

    [Fact]
    public void EmptySymbolListWorksWhenSymbolsAreOptional()
    {
        var options = new PasswordOptions
        {
            Specials = new Limits(0, 3),
            Symbols = string.Empty
        };

        foreach (string password in PasswordGenerator.Generate(options))
        {
            Assert.All(password, character => Assert.True(char.IsAsciiLetterOrDigit(character)));
        }
    }

    [Theory]
    [InlineData("12AppleTiger!", true)]
    [InlineData("12AppleTiger@", false)]
    [InlineData("Apple12Tiger!", false)]
    [InlineData("12Apple!Tiger", false)]
    [InlineData("12appleTiger!", false)]
    [InlineData("12AppleQqqqq!", false)]
    [InlineData("12AppleTiger", false)]
    [InlineData("12AppleTiger!!", false)]
    [InlineData("1AppleTiger!", false)]
    [InlineData("", false)]
    public void ChecksExistingPasswords(string password, bool expected)
    {
        var options = new PasswordOptions
        {
            Style = WordStyles.PopularWords,
            Length = new Limits(10, 20),
            NumberPosition = Positions.Left,
            SpecialPosition = Positions.Right,
            Symbols = "!"
        };

        string error = PasswordValidator.Validate(password, options);
        Assert.Equal(expected, error.Length == 0);
    }
}
