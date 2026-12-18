using System.IO.Compression;

namespace Stingray.Password.Data;

public static class EnglishDictionary
{
    public const int ShortestWord = 3;
    public const int LongestWord = 9;
    private const string PopularResource = "Popular.txt";
    private const string EnglishResource = "English.gz";

    private static readonly Dictionary<int, string[]> PopularWords =
        LoadPopularWords();

    private static readonly HashSet<string> KnownWords = LoadKnownWords();
    private static readonly Dictionary<int, string[]> AllWords = KnownWords
        .Where(word => word.Length > 0 && word.All(char.IsAsciiLetterLower))
        .GroupBy(word => word.Length)
        .ToDictionary(group => group.Key, group => group.ToArray());

    public static bool Contains(string word) => KnownWords.Contains(word);

    public static IReadOnlyList<string> OfLength(int length) =>
        PopularWords.GetValueOrDefault(length) ?? [];

    public static IReadOnlyList<string> AllOfLength(int length) =>
        AllWords.GetValueOrDefault(length) ?? [];

    public static int LongestEnglishWord => AllWords.Keys.Max();

    private static Dictionary<int, string[]> LoadPopularWords()
    {
        using Stream stream = Open(PopularResource);
        using var reader = new StreamReader(stream);
        string[] words = reader.ReadToEnd().Split('\n',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.GroupBy(word => word.Length)
            .ToDictionary(group => group.Key, group => group.ToArray());
    }

    private static HashSet<string> LoadKnownWords()
    {
        using Stream stream = Open(EnglishResource);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is string word)
        {
            words.Add(word);
        }

        words.UnionWith(PopularWords.Values.SelectMany(group => group));
        return words;
    }

    /// <exception cref="InvalidDataException">Missing word list.</exception>
    private static Stream Open(string name)
    {
        Type owner = typeof(EnglishDictionary);
        return owner.Assembly.GetManifestResourceStream(owner, name)
            ?? throw new InvalidDataException($"Missing dictionary {name}.");
    }
}
