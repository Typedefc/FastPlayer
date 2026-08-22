using System.Text;

namespace FastPlayer.Core.Services;

public static class PlaylistService
{
    public static void ExportM3u8(IEnumerable<string> paths, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("#EXTM3U");
        foreach (var path in paths)
        {
            sb.AppendLine("#EXTINF:-1," + Path.GetFileName(path));
            sb.AppendLine(path);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
    }

    public static List<string> ImportM3u8(string filePath)
    {
        var result = new List<string>();
        if (!File.Exists(filePath))
            return result;

        var lines = File.ReadAllLines(filePath);
        var baseDir = Path.GetDirectoryName(Path.GetFullPath(filePath)) ?? "";
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#"))
                continue;
            var path = line;
            if (!Path.IsPathRooted(path))
                path = Path.Combine(baseDir, path);
            result.Add(path);
        }
        return result;
    }
}