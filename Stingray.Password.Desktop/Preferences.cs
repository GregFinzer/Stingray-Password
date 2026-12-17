using Stingray.Password.Core;

namespace Stingray.Password.Desktop;

internal sealed record Preferences
{
    public PasswordOptions Options { get; init; } = new();
    public bool IsDarkMode { get; init; }
}
