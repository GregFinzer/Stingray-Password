using System.Text.Json;

namespace Stingray.Password.Data;

public sealed class SettingsFile<T>(string path, Action<Exception>? onError = null) where T : class, new()
{
    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true
    };

    public (T Settings, bool Failed) Load()
    {
        if (!File.Exists(path))
        {
            return (new T(), false);
        }

        try
        {
            using FileStream file = File.OpenRead(path);
            T settings = JsonSerializer.Deserialize<T>(file, Format)
                ?? throw new JsonException("Expected a settings object.");
            return (settings, false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Report(error);
            return (new T(), true);
        }
    }

    public void Save(T settings)
    {
        try
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, Path.GetRandomFileName());
            WriteFile(settings, temporary);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Report(error);
        }
    }

    private void Report(Exception error)
    {
        if (onError != null) onError(error);
        else Console.Error.WriteLine(error);
    }

    private void WriteFile(T settings, string temporary)
    {
        try
        {
            using (FileStream file = File.Create(temporary))
            {
                JsonSerializer.Serialize(file, settings, Format);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
