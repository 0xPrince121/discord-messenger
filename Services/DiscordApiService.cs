using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DiscordMessenger.Services;

public sealed class DiscordMessageInfo
{
    public string Id { get; init; } = "";
    public string Content { get; init; } = "";
    public int AttachmentCount { get; init; }
    public int EmbedCount { get; init; }
    public string AuthorUsername { get; init; } = "";
    public bool AuthorIsBot { get; init; }
}

public sealed class BotInfo
{
    public string Id { get; init; } = "";
    public string Username { get; init; } = "";
    public string Discriminator { get; init; } = "";

    public string DisplayName =>
        string.IsNullOrEmpty(Discriminator) || Discriminator == "0"
            ? Username
            : $"{Username}#{Discriminator}";
}

// Talks to the Discord REST API (v10).
// Sends messages, uploads images, tests bot tokens, and loads/edits/deletes messages.
public sealed class DiscordApiService : IDisposable
{
    private const string BaseUrl = "https://discord.com/api/v10";
    private const string UserAgent = "DiscordBot (https://github.com/invix/DiscordMessenger, 1.0)";
    private readonly HttpClient _http;
    private bool _disposed;

    public DiscordApiService()
    {
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
    }

    // Verifies the bot token by fetching the bot user profile.
    public async Task<BotInfo> GetBotInfoAsync(
        string token,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        string url = $"{BaseUrl}/users/@me";

        HttpRequestMessage BuildRequest() => CreateAuthorizedRequest(HttpMethod.Get, url, token);

        using JsonDocument doc = await SendWithRetryAsync(BuildRequest, reportProgress, cancellationToken);
        JsonElement root = doc.RootElement;

        return new BotInfo
        {
            Id = TryGetString(root, "id"),
            Username = TryGetString(root, "username"),
            Discriminator = TryGetString(root, "discriminator")
        };
    }

    // Sends one message to a channel. Files are optional.
    // "content" is the message text. It can be empty if there are files.
    public async Task<string> SendMessageAsync(
        string token,
        string channelId,
        string? content,
        List<string> filePaths,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        string url = $"{BaseUrl}/channels/{channelId}/messages";

        // Pre-read files asynchronously once so the UI stays responsive and 429 retries
        // do not repeatedly hit disk.
        var filePayloads = new List<(string FileName, string MimeType, byte[] Data)>(filePaths.Count);
        if (filePaths.Count > 0)
        {
            for (int i = 0; i < filePaths.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string path = filePaths[i];
                string fileName = Path.GetFileName(path);
                byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken);
                filePayloads.Add((fileName, GetMimeType(path), bytes));
            }
        }

        HttpRequestMessage BuildRequest()
        {
            HttpRequestMessage request = CreateAuthorizedRequest(HttpMethod.Post, url, token);

            if (filePayloads.Count == 0)
            {
                var body = new JsonObject
                {
                    ["content"] = content ?? ""
                };
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            }
            else
            {
                var form = new MultipartFormDataContent();
                var payload = new JsonObject();
                if (!string.IsNullOrEmpty(content))
                {
                    payload["content"] = content;
                }
                form.Add(new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"), "payload_json");

                for (int i = 0; i < filePayloads.Count; i++)
                {
                    var (fileName, mimeType, data) = filePayloads[i];
                    var fileContent = new ByteArrayContent(data);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
                    form.Add(fileContent, $"files[{i}]", fileName);
                }

                request.Content = form;
            }

            return request;
        }

        using JsonDocument doc = await SendWithRetryAsync(BuildRequest, reportProgress, cancellationToken);
        return TryGetString(doc.RootElement, "id");
    }

    // Loads a message so the user can inspect and edit it.
    public async Task<DiscordMessageInfo> GetMessageAsync(
        string token,
        string channelId,
        string messageId,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        string url = $"{BaseUrl}/channels/{channelId}/messages/{messageId}";

        HttpRequestMessage BuildRequest() => CreateAuthorizedRequest(HttpMethod.Get, url, token);

        using JsonDocument doc = await SendWithRetryAsync(BuildRequest, reportProgress, cancellationToken);
        JsonElement root = doc.RootElement;

        int attachmentCount = 0;
        if (root.TryGetProperty("attachments", out JsonElement attachmentsEl) && attachmentsEl.ValueKind == JsonValueKind.Array)
        {
            attachmentCount = attachmentsEl.GetArrayLength();
        }

        int embedCount = 0;
        if (root.TryGetProperty("embeds", out JsonElement embedsEl) && embedsEl.ValueKind == JsonValueKind.Array)
        {
            embedCount = embedsEl.GetArrayLength();
        }

        string authorUsername = "";
        bool authorIsBot = false;
        if (root.TryGetProperty("author", out JsonElement authorEl) && authorEl.ValueKind == JsonValueKind.Object)
        {
            authorUsername = TryGetString(authorEl, "username");
            if (authorEl.TryGetProperty("bot", out JsonElement botEl) &&
                (botEl.ValueKind == JsonValueKind.True || botEl.ValueKind == JsonValueKind.False))
            {
                authorIsBot = botEl.GetBoolean();
            }
        }

        return new DiscordMessageInfo
        {
            Id = TryGetString(root, "id"),
            Content = TryGetString(root, "content"),
            AttachmentCount = attachmentCount,
            EmbedCount = embedCount,
            AuthorUsername = authorUsername,
            AuthorIsBot = authorIsBot
        };
    }

    // Kept for backwards compatibility with any callers expecting just the text.
    public async Task<string> GetMessageContentAsync(
        string token,
        string channelId,
        string messageId,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        DiscordMessageInfo info = await GetMessageAsync(token, channelId, messageId, reportProgress, cancellationToken);
        return info.Content;
    }

    // Edits the text of an existing message sent by the bot.
    public async Task<string> EditMessageAsync(
        string token,
        string channelId,
        string messageId,
        string newContent,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        string url = $"{BaseUrl}/channels/{channelId}/messages/{messageId}";

        HttpRequestMessage BuildRequest()
        {
            HttpRequestMessage request = CreateAuthorizedRequest(HttpMethod.Patch, url, token);
            var body = new JsonObject
            {
                ["content"] = newContent ?? ""
            };
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            return request;
        }

        using JsonDocument doc = await SendWithRetryAsync(BuildRequest, reportProgress, cancellationToken);
        return TryGetString(doc.RootElement, "id");
    }

    // Deletes a message sent by the bot (or any message if the bot has Manage Messages permission).
    public async Task DeleteMessageAsync(
        string token,
        string channelId,
        string messageId,
        Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        string url = $"{BaseUrl}/channels/{channelId}/messages/{messageId}";

        HttpRequestMessage BuildRequest() => CreateAuthorizedRequest(HttpMethod.Delete, url, token);

        await SendNoContentWithRetryAsync(BuildRequest, reportProgress, cancellationToken);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", token);
        request.Headers.UserAgent.ParseAdd(UserAgent);
        return request;
    }

    private async Task<JsonDocument> SendWithRetryAsync(
        Func<HttpRequestMessage> buildRequest,
        Action<string> reportProgress,
        CancellationToken cancellationToken)
    {
        string responseText = await SendRawWithRetryAsync(buildRequest, reportProgress, cancellationToken);

        try
        {
            return JsonDocument.Parse(responseText);
        }
        catch
        {
            throw new Exception("Discord returned a response that could not be read.");
        }
    }

    private async Task SendNoContentWithRetryAsync(
        Func<HttpRequestMessage> buildRequest,
        Action<string> reportProgress,
        CancellationToken cancellationToken)
    {
        _ = await SendRawWithRetryAsync(buildRequest, reportProgress, cancellationToken);
    }

    // Sends the request. If Discord says "slow down" (429), waits and retries.
    private async Task<string> SendRawWithRetryAsync(
        Func<HttpRequestMessage> buildRequest,
        Action<string> reportProgress,
        CancellationToken cancellationToken)
    {
        const int maxAttempts = 6;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using HttpRequestMessage request = buildRequest();
            using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken);
            string responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.StatusCode == (HttpStatusCode)429)
            {
                double waitSeconds = GetRetryAfterSeconds(responseText, response);
                double waitWithMargin = Math.Max(0.5, waitSeconds + 0.5);
                reportProgress($"Rate limited by Discord. Waiting {waitWithMargin:0.0}s... (attempt {attempt}/{maxAttempts})");
                await Task.Delay(TimeSpan.FromSeconds(waitWithMargin), cancellationToken);
                continue;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(BuildFriendlyError(response.StatusCode, responseText));
            }

            return responseText;
        }

        throw new Exception("Discord kept rate limiting the request. Please wait a minute and try again.");
    }

    private static double GetRetryAfterSeconds(string responseText, HttpResponseMessage response)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(responseText);
            if (doc.RootElement.TryGetProperty("retry_after", out JsonElement retryEl) &&
                retryEl.ValueKind == JsonValueKind.Number)
            {
                return retryEl.GetDouble();
            }
        }
        catch
        {
            // Ignore parse errors and fall back to header.
        }

        if (response.Headers.TryGetValues("Retry-After", out IEnumerable<string>? values))
        {
            string? first = values.FirstOrDefault();
            if (first != null &&
                double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds))
            {
                return seconds;
            }
        }

        return 5;
    }

    private static string BuildFriendlyError(HttpStatusCode status, string responseText)
    {
        string detail = TryGetDiscordErrorDetail(responseText);
        int code = (int)status;

        string baseMessage = code switch
        {
            400 => "Discord rejected the request (400). Check the channel ID, message ID, or message content.",
            401 => "Unauthorized (401). The bot token is invalid. Save a correct token.",
            403 => "Forbidden (403). The bot does not have permission in that channel.",
            404 => "Not found (404). The channel ID or message ID is wrong, or the bot cannot see that channel.",
            413 => "File too large (413). One of the images is too big for Discord.",
            _ when code >= 500 => $"Discord server error ({code}). Try again in a moment.",
            _ => $"Discord returned an error ({code})."
        };

        return string.IsNullOrWhiteSpace(detail) ? baseMessage : $"{baseMessage} {detail}";
    }

    private static string TryGetDiscordErrorDetail(string responseText)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(responseText);
            JsonElement root = doc.RootElement;
            string message = TryGetString(root, "message");
            var fieldErrors = new List<string>();

            if (root.TryGetProperty("errors", out JsonElement errorsEl))
            {
                CollectFieldErrors(errorsEl, "", fieldErrors, 3);
            }

            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(message))
            {
                parts.Add(message);
            }
            if (fieldErrors.Count > 0)
            {
                parts.Add(string.Join("; ", fieldErrors));
            }

            if (parts.Count == 0) return "";
            string combined = string.Join(" — ", parts);
            if (combined.Length > 300) combined = combined.Substring(0, 300) + "...";
            return "Details: " + combined;
        }
        catch
        {
            return "";
        }
    }

    private static void CollectFieldErrors(JsonElement element, string path, List<string> results, int max)
    {
        if (results.Count >= max) return;

        if (element.ValueKind != JsonValueKind.Object) return;

        if (element.TryGetProperty("_errors", out JsonElement listEl) && listEl.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement err in listEl.EnumerateArray())
            {
                if (results.Count >= max) return;
                string msg = TryGetString(err, "message");
                if (!string.IsNullOrWhiteSpace(msg))
                {
                    results.Add(string.IsNullOrEmpty(path) ? msg : $"{path}: {msg}");
                }
            }
        }

        foreach (JsonProperty prop in element.EnumerateObject())
        {
            if (prop.Name == "_errors") continue;
            string childPath = string.IsNullOrEmpty(path) ? prop.Name : $"{path}.{prop.Name}";
            CollectFieldErrors(prop.Value, childPath, results, max);
            if (results.Count >= max) return;
        }
    }

    private static string TryGetString(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString() ?? "";
        }
        return "";
    }

    private static string GetMimeType(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            _ => "application/octet-stream"
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _http.Dispose();
    }
}

