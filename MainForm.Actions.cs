using DiscordMessenger.Services;

namespace DiscordMessenger;

public partial class MainForm
{
    private async void Send_Click(object? sender, EventArgs e)
    {
        string? token = TryGetTokenOrShowError();
        if (token == null) return;

        string channelId = _channelIdBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(channelId)) { ShowError("Enter a Channel ID first."); return; }
        if (!IsDigitsOnly(channelId)) { ShowError("Channel ID should contain only numbers."); return; }

        string messageText = _messageBox.Text;
        if (messageText.Length > MaxMessageLength) { ShowError($"Message is too long ({messageText.Length}). Limit is {MaxMessageLength}."); return; }

        List<List<string>> sections = GetSectionPaths();
        bool anyImages = false;
        for (int i = 0; i < sections.Count; i++) { if (sections[i].Count > 0) { anyImages = true; break; } }
        if (!anyImages && string.IsNullOrWhiteSpace(messageText)) { ShowError("Nothing to send. Write a message or add images."); return; }

        for (int i = 0; i < sections.Count; i++)
        {
            foreach (string path in sections[i])
            {
                if (!File.Exists(path)) { ShowError($"File not found in section {i + 1}:\n{path}"); return; }
            }
        }

        SetBusy(true);
        SetStatus("Sending...");

        bool textSent = false;
        int messagesSent = 0;

        try
        {
            // Build send plan: each section can be split into chunks of 10 (Discord limit per message).
            var plan = new List<(int sectionIndex, List<string> files)>();
            if (anyImages)
            {
                for (int i = 0; i < sections.Count; i++)
                {
                    List<string> files = sections[i];
                    for (int offset = 0; offset < files.Count; offset += 10)
                    {
                        int count = Math.Min(10, files.Count - offset);
                        plan.Add((i, files.GetRange(offset, count)));
                    }
                }
            }
            else
            {
                // text only
                plan.Add((-1, new List<string>()));
            }

            int total = plan.Count;
            int done = 0;

            foreach (var item in plan)
            {
                done++;
                int sectionIndex = item.sectionIndex;
                List<string> files = item.files;

                string contentForThisMessage = "";
                if (!textSent && !string.IsNullOrWhiteSpace(messageText))
                {
                    contentForThisMessage = messageText;
                }

                if (sectionIndex >= 0)
                {
                    SetStatus($"Uploading section {sectionIndex + 1} ({files.Count} image(s))... ({done}/{total})");
                }
                else
                {
                    SetStatus("Sending message...");
                }

                string messageId = await _api.SendMessageAsync(token, channelId, contentForThisMessage, files, p => SetStatus(p));

                messagesSent++;

                if (!textSent && !string.IsNullOrWhiteSpace(messageText))
                {
                    _messageBox.Clear();
                    textSent = true;
                    AddHistoryEntry(sectionIndex >= 0 ? "Sent (text+images)" : "Sent (text)", channelId, messageId,
                        sectionIndex >= 0 ? $"Section {sectionIndex + 1}, {files.Count} image(s)" : TrimTo(messageText.Replace("\r", " ").Replace("\n", " "), 60));
                }
                else
                {
                    if (sectionIndex >= 0)
                        AddHistoryEntry("Sent (images)", channelId, messageId, $"Section {sectionIndex + 1}, {files.Count} image(s)");
                    else
                        AddHistoryEntry("Sent (text)", channelId, messageId, TrimTo(messageText.Replace("\r", " ").Replace("\n", " "), 60));
                }

                // Clear section only when all its chunks are done.
                if (sectionIndex >= 0)
                {
                    // If this was the last chunk for this section, clear it.
                    bool moreChunksForSection = false;
                    for (int k = done; k < plan.Count; k++)
                    {
                        if (plan[k].sectionIndex == sectionIndex) { moreChunksForSection = true; break; }
                    }
                    if (!moreChunksForSection)
                    {
                        _imageLists[sectionIndex].Items.Clear();
                        UpdateImageCount(sectionIndex);
                    }
                }
            }

            if (!anyImages && !string.IsNullOrWhiteSpace(messageText))
            {
                // handled in plan
            }

            SetStatus($"Done. Sent {messagesSent} message(s).");
        }
        catch (Exception ex)
        {
            string msg = SafeMessage(ex);
            SetStatus("Send stopped. " + TrimTo(msg, 120));
            ShowError("Send stopped.\n\n" + msg + "\n\nSections already sent were cleared. Remaining sections are still there — fix the issue and press Send again.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LoadMessage_Click(object? sender, EventArgs e)
    {
        string? token = TryGetTokenOrShowError();
        if (token == null) return;
        string channelId = _editChannelIdBox.Text.Trim();
        string messageId = _editMessageIdBox.Text.Trim();
        if (!IsDigitsOnly(channelId)) { ShowError("Enter a valid Channel ID (numbers only)."); return; }
        if (!IsDigitsOnly(messageId)) { ShowError("Enter a valid Message ID (numbers only)."); return; }

        SetBusy(true);
        SetStatus("Loading message...");
        try
        {
            string content = await _api.GetMessageContentAsync(token, channelId, messageId, p => SetStatus(p));
            _editMessageBox.Text = content;
            SetStatus("Message loaded. You can edit it and click Update message.");
        }
        catch (Exception ex) { SetStatus("Could not load the message."); ShowError("Could not load the message.\n\n" + SafeMessage(ex)); }
        finally { SetBusy(false); }
    }

    private async void UpdateMessage_Click(object? sender, EventArgs e)
    {
        string? token = TryGetTokenOrShowError();
        if (token == null) return;
        string channelId = _editChannelIdBox.Text.Trim();
        string messageId = _editMessageIdBox.Text.Trim();
        string newContent = _editMessageBox.Text;

        if (!IsDigitsOnly(channelId)) { ShowError("Enter a valid Channel ID (numbers only)."); return; }
        if (!IsDigitsOnly(messageId)) { ShowError("Enter a valid Message ID (numbers only)."); return; }
        if (string.IsNullOrWhiteSpace(newContent)) { ShowError("Message text cannot be empty."); return; }
        if (newContent.Length > MaxMessageLength) { ShowError($"Message is too long ({newContent.Length}). Limit is {MaxMessageLength}."); return; }

        SetBusy(true);
        SetStatus("Updating message...");
        try
        {
            string updatedId = await _api.EditMessageAsync(token, channelId, messageId, newContent, p => SetStatus(p));
            AddHistoryEntry("Edited", channelId, string.IsNullOrWhiteSpace(updatedId) ? messageId : updatedId, TrimTo(newContent.Replace("\r", " ").Replace("\n", " "), 60));
            SetStatus("Message updated.");
        }
        catch (Exception ex) { SetStatus("Could not update the message."); ShowError("Could not update the message.\n\n" + SafeMessage(ex)); }
        finally { SetBusy(false); }
    }

    private static bool IsDigitsOnly(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        for (int i = 0; i < value.Length; i++) { if (!char.IsDigit(value[i])) return false; }
        return true;
    }
}
