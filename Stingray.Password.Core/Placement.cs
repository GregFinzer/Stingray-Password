using System.Security.Cryptography;
using System.Text;

namespace Stingray.Password.Core;

internal sealed class Placement(string letters, WordStyles style)
{
    private readonly int[] _gaps = FindGaps(letters, style);
    private readonly StringBuilder?[] _insertions = new StringBuilder?[letters.Length + 1];

    private static int[] FindGaps(string text, WordStyles wordStyle)
    {
        if (wordStyle == WordStyles.Unreadable || text.Length == 0)
        {
            return Enumerable.Range(0, text.Length + 1).ToArray();
        }

        return Enumerable.Range(1, text.Length - 1)
            .Where(index => char.IsAsciiLetterUpper(text[index]))
            .Prepend(0).Append(text.Length).ToArray();
    }

    private int Center => _gaps.Length == 2
        ? letters.Length / 2 : _gaps[_gaps.Length / 2];

    internal bool Allows(Positions position, int gap) => position switch
    {
        Positions.Left => gap == 0,
        Positions.Right => gap == letters.Length,
        Positions.Center => gap == Center,
        _ => true
    };

    internal void Insert(Positions position, string values, int count)
    {
        for (int index = 0; index < count; index++)
        {
            int gap = position switch
            {
                Positions.Left => 0,
                Positions.Right => letters.Length,
                Positions.Center => Center,
                _ => _gaps[RandomNumberGenerator.GetInt32(_gaps.Length)]
            };
            _insertions[gap] ??= new StringBuilder();
            _insertions[gap]!.Append(LetterGenerator.RandomCharacter(values));
        }
    }

    public override string ToString()
    {
        var result = new StringBuilder();
        for (int index = 0; index < letters.Length; index++)
        {
            result.Append(_insertions[index]).Append(letters[index]);
        }

        return result.Append(_insertions[^1]).ToString();
    }
}
