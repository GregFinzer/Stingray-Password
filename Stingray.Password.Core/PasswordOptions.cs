namespace Stingray.Password.Core;

public enum WordStyles { AllWords, PopularWords, ReadableNonsense, Unreadable }
public enum Positions { Center, Left, Random, Right }

public readonly record struct Limits(int Minimum, int Maximum)
{
    public bool Contains(int value) => value >= Minimum && value <= Maximum;

    internal Limits Intersect(int minimum, int maximum) =>
        new(Math.Max(Minimum, minimum), Math.Min(Maximum, maximum));

    internal bool IsEmpty => Minimum > Maximum;
}

public sealed record PasswordOptions
{
    public const int LengthLimit = 1024;
    public const int BatchLimit = 10000;

    public Limits Length { get; init; } = new(15, 20);
    public Limits Numbers { get; init; } = new(2, 2);
    public Limits Specials { get; init; } = new(1, 1);
    public Limits Uppercase { get; init; } = new(1, LengthLimit);
    public int MinimumLowercase { get; init; } = 1;
    public Limits Words { get; init; } = new(2, 3);
    public string Symbols { get; init; } = "@!$%+/=~";
    internal Limits AvailableSpecials =>
        string.IsNullOrEmpty(Symbols) ? default : Specials;

    public int Count { get; init; } = 100;
    public WordStyles Style { get; init; } = WordStyles.ReadableNonsense;
    public Positions NumberPosition { get; init; } = Positions.Random;
    public Positions SpecialPosition { get; init; } = Positions.Random;
}
