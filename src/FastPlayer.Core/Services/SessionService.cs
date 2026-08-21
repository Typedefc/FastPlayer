using System.IO;
using System.Text.Json;

namespace FastPlayer.Core.Services;

public sealed class SessionService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
    };
    private readonly string _filePath;

    public SessionService(string directory)
    {
        Directory.CreateDirectory(directory);
        _filePath = Path.Combine(directory, "session.json");
    }

    public string FilePath => _filePath;

    public bool Exists => File.Exists(_filePath);

    public void Save(SessionSnapshot snapshot)
    {
        try
        {
            snapshot.SavedAt = DateTime.Now;
            File.WriteAllText(_filePath, JsonSerializer.Serialize(snapshot, JsonOptions));
        }
        catch
        {
        }
    }

    public SessionSnapshot? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return null;
            return JsonSerializer.Deserialize<SessionSnapshot>(File.ReadAllText(_filePath));
        }
        catch
        {
            return null;
        }
    }

    public void Clear()
    {
        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
        catch
        {
        }
    }
}