using DiscordMessenger.Models;

namespace DiscordMessenger.Services;

// Saves and loads history in a simple text file in AppData.
// Each line is one entry. This keeps the app simple and easy to understand.
public static class HistoryStore
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordMessenger");

    private static readonly string HistoryPath = Path.Combine(Folder, "history.txt");
    private const int MaxEntries = 300;

    public static List<HistoryEntry> Load()
    {
        var list = new List<HistoryEntry>();
        if (!File.Exists(HistoryPath))
        {
            return list;
        }

        try
        {
            string[] lines = File.ReadAllLines(HistoryPath);
            foreach (string line in lines)
            {
                HistoryEntry? entry = HistoryEntry.FromLine(line);
                if (entry != null)
                {
                    list.Add(entry);
                }
            }
        }
        catch
        {
            // Keep app usable if the history file is temporarily locked or corrupted.
        }

        return list;
    }

    public static void Append(HistoryEntry entry)
    {
        List<HistoryEntry> entries = Load();
        entries.Add(entry);
        if (entries.Count > MaxEntries)
        {
            entries = entries.Skip(entries.Count - MaxEntries).ToList();
        }

        SaveAll(entries);
    }

    public static void RemoveAt(int index)
    {
        List<HistoryEntry> entries = Load();
        if (index < 0 || index >= entries.Count)
        {
            return;
        }

        entries.RemoveAt(index);
        SaveAll(entries);
    }

    public static void Clear()
    {
        try
        {
            if (File.Exists(HistoryPath))
            {
                File.Delete(HistoryPath);
            }
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }

    private static void SaveAll(List<HistoryEntry> entries)
    {
        Directory.CreateDirectory(Folder);

        var lines = new List<string>(entries.Count);
        foreach (HistoryEntry e in entries)
        {
            lines.Add(e.ToLine());
        }

        string tempPath = HistoryPath + ".tmp";
        File.WriteAllLines(tempPath, lines);
        File.Move(tempPath, HistoryPath, overwrite: true);
    }

    public static string GetFolderPath() => Folder;

    public static string GetHistoryFilePath() => HistoryPath;
}

