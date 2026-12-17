using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Stingray.Password.Core;

namespace Stingray.Password.Desktop;

internal sealed partial class SettingsViewModel : ObservableObject
{
    private static readonly PasswordOptions Defaults = new();

    public string[] Styles { get; } = ["Popular Words", "Readable Nonsense", "Unreadable"];
    public Positions[] PositionsList { get; } = Enum.GetValues<Positions>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesWords))]
    private int _styleIndex = (int)Defaults.Style;

    public bool UsesWords => StyleIndex != (int)WordStyles.Unreadable;
    public Positions NumberPosition { get; set; } = Defaults.NumberPosition;
    public Positions SpecialPosition { get; set; } = Defaults.SpecialPosition;
    public string Symbols { get; set; } =
        Defaults.Symbols;
    public string MinimumLength { get; set; } =
        Defaults.Length.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumLength { get; set; } =
        Defaults.Length.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumNumbers { get; set; } =
        Defaults.Numbers.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumNumbers { get; set; } =
        Defaults.Numbers.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumSpecials { get; set; } =
        Defaults.Specials.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumSpecials { get; set; } =
        Defaults.Specials.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumUppercase { get; set; } =
        Defaults.Uppercase.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumUppercase { get; set; } =
        Defaults.Uppercase.Maximum.ToString(CultureInfo.InvariantCulture);
    public string MinimumLowercase { get; set; } =
        Defaults.MinimumLowercase.ToString(CultureInfo.InvariantCulture);
    public string MinimumWords { get; set; } =
        Defaults.Words.Minimum.ToString(CultureInfo.InvariantCulture);
    public string MaximumWords { get; set; } =
        Defaults.Words.Maximum.ToString(CultureInfo.InvariantCulture);
    public string Count { get; set; } =
        Defaults.Count.ToString(CultureInfo.InvariantCulture);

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
        Words = UsesWords ? Range(MinimumWords, MaximumWords) : default,
        Count = Parse(Count)
    };

    private static Limits Range(string minimum, string maximum) =>
        new(Parse(minimum), Parse(maximum));

    private static int Parse(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture,
            out int number) ? number : -1;
}
