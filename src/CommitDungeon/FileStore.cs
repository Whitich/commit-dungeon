using CommitDungeon.UI;

namespace CommitDungeon;

/// <summary>Keeps values in one small text file. The game works without it, so all file errors are ignored.</summary>
public sealed class FileStore : IStore
{
    private readonly string _path;
    private readonly Dictionary<string, string> _values = [];

    public FileStore(string path)
    {
        _path = path;
        try
        {
            foreach (var line in File.ReadAllLines(path))
                if (line.Split('=', 2) is [var key, var value]) _values[key] = value;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // First start, or no access: begin with nothing.
        }
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        "commit-dungeon", "saved.txt");

    public string? Load(string key) => _values.GetValueOrDefault(key);

    public void Save(string key, string value)
    {
        _values[key] = value;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllLines(_path, _values.Select(v => v.Key + "=" + v.Value));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember something is no reason to stop the game.
        }
    }
}
