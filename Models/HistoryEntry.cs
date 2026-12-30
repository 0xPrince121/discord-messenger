using System.Globalization;

namespace DiscordMessenger.Models;

// One record in the local history list.
public class HistoryEntry
{
    public DateTime Time { get; set; } = DateTime.Now;
    public string Action { get; set; } = "";
    public string ChannelId { get; set; } = "";
    public string MessageId { get; set; } = "";
    public string Note { get; set; } = "";

    // Saved as a single line in history.txt so it is easy to read.
    public string ToLine()
    {
        string safeAction = (Action ?? "").Replace("|", "/").Replace("\r", " ").Replace("\n", " ");
        string safeChannel = (ChannelId ?? "").Replace("|", "").Replace("\r", "").Replace("\n", "").Trim();
        string safeMessage = (MessageId ?? "").Replace("|", "").Replace("\r", "").Replace("\n", "").Trim();
        string safeNote = (Note ?? "").Replace("|", "/").Replace("\r", " ").Replace("\n", " ");
        string stamp = Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        return $"{stamp}|{safeAction}|{safeChannel}|{safeMessage}|{safeNote}";
    }

    public static HistoryEntry? FromLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        string[] parts = line.Split('|', 5);
        if (parts.Length < 4) return null;

        if (!DateTime.TryParseExact(parts[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time))
        {
            DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        return new HistoryEntry
        {
            Time = time,
            Action = parts.Length > 1 ? parts[1] : "",
            ChannelId = parts.Length > 2 ? parts[2] : "",
            MessageId = parts.Length > 3 ? parts[3] : "",
            Note = parts.Length > 4 ? parts[4] : ""
        };
    }

    public string ToDisplayString()
    {
        string idPart = string.IsNullOrWhiteSpace(MessageId) ? "" : $"  (msg {MessageId})";
        string notePart = string.IsNullOrWhiteSpace(Note) ? "" : $"  - {Note}";
        return $"[{Time:dd MMM HH:mm}] {Action}  ch {ChannelId}{idPart}{notePart}";
    }
}
