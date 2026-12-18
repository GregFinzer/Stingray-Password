using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Stingray.Password.Core;

namespace Stingray.Password.Desktop;

internal sealed partial class SettingsViewModel(PasswordOptions options) : ObservableObject
{
    public SettingsViewModel() : this(new PasswordOptions()) { }

    public string[] Styles { get; } = ["All Words", "Popular Words", "Readable Nonsense", "Unreadable"];
    public Positions[] PositionsList { get; } = Enum.GetValues<Positions>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesWords))]
    private int _styleIndex = (int)options.Style;

    public bool UsesWords => StyleIndex != (int)WordStyles.Unreadable;
    public Positions NumberPosition { get; set; } = options.NumberPosition;
    public Positions SpecialPosition { get; set; } = options.SpecialPosition;
    public string Symbols { get; set; } =
        options.Symbols;
    public string MinimumLength { get; set; } =
        options.Length.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumLength { get; set; } =
        options.Length.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumNumbers { get; set; } =
        options.Numbers.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumNumbers { get; set; } =
        options.Numbers.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumSpecials { get; set; } =
        options.Specials.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumSpecials { get; set; } =
        options.Specials.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumUppercase { get; set; } =
        options.Uppercase.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumUppercase { get; set; } =
        options.Uppercase.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumLowercase { get; set; } =
        options.MinimumLowercase.ToString(CultureInfo.InvariantCulture);
    public string MinimumWords { get; set; } =
        options.Words.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumWords { get; set; } =
        options.Words.Maximum.ToString(CultureInfo.InvariantCulture);
    public string Count { get; set; } =
        options.Count.ToString(CultureInfo.InvariantCulture);

    internal PasswordOptions Read() => new()
    {
        Style = (WordStyles)StyleIndex,
        NumberPosition = NumberPosition,
        SpecialPosition = SpecialPosition,
        Symbols = Symbols,
        Length = Range(MinimumLength, MaximumLength),
        Numbers = Range(MinimumNumbers, MaximumNumbers),
        Specials = Range(MinimumSpecials, MaximumSpecials),
        Uppercase = Range(MinimumUppercase, MaximumUppercase),
        MinimumLowercase = Parse(MinimumLowercase),
        Words = ReadWords(),
        Count = Parse(Count)
    };

    private Limits ReadWords()
    {
        Limits words = Range(MinimumWords, MaximumWords);
        if (!UsesWords && (words.Minimum < 1 || words.Maximum < words.Minimum
            || words.Maximum > PasswordOptions.LengthLimit))
        {
            return new PasswordOptions().Words;
        }

        return words;
    }

    private static Limits Range(string minimum, string maximum) =>
        new(Parse(minimum), Parse(maximum));

    private static int Parse(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture,
            out int number) ? number : -1;
}
