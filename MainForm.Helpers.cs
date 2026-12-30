using DiscordMessenger.Models;
using DiscordMessenger.Services;

namespace DiscordMessenger;

public partial class MainForm
{
    private static GroupBox MakeGroup(string title)
    {
        var g = new GroupBox();
        g.Text = title;
        g.Dock = DockStyle.Top;
        g.AutoSize = true;
        g.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        g.Padding = new Padding(12, 10, 12, 12);
        g.Margin = new Padding(0, 0, 0, 10);
        g.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        g.ForeColor = Color.Black;
        g.BackColor = Color.White;
        return g;
    }

    private static Button MakeButton(string text, bool primary)
    {
        var b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.Padding = new Padding(12, 6, 12, 6);
        b.Margin = new Padding(0, 0, 8, 0);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 1;
        b.Cursor = Cursors.Hand;
        b.Font = new Font("Segoe UI", 9f, primary ? FontStyle.Bold : FontStyle.Regular);
        if (primary)
        {
            b.BackColor = Color.Black;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderColor = Color.Black;
        }
        else
        {
            b.BackColor = Color.White;
            b.ForeColor = Color.Black;
            b.FlatAppearance.BorderColor = Color.FromArgb(160, 160, 160);
        }
        return b;
    }

    private static Button MakeSmallButton(string text)
    {
        var b = new Button();
        b.Text = text;
        b.AutoSize = false;
        b.Size = new Size(72, 24);
        b.Margin = new Padding(0, 0, 20, 0);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(170, 170, 170);
        b.BackColor = Color.White;
        b.ForeColor = Color.Black;
        b.Cursor = Cursors.Hand;
        b.Font = new Font("Segoe UI", 8f);
        b.TextAlign = ContentAlignment.MiddleCenter;
        b.UseCompatibleTextRendering = true;
        return b;
    }

    private static void UpdateCharCount(TextBox box, Label label)
    {
        label.Text = $"{box.Text.Length} / {box.MaxLength}";
        label.ForeColor = box.Text.Length >= box.MaxLength - 20 ? Color.Black : Color.FromArgb(90, 90, 90);
    }

    private void SetStatus(string text) { _statusLabel.Text = text; }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _sendButton.Enabled = !busy;
        _loadMessageButton.Enabled = !busy;
        _updateMessageButton.Enabled = !busy;
        _saveTokenButton.Enabled = !busy;
        _deleteTokenButton.Enabled = !busy;
        _progressBar.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        _progressBar.MarqueeAnimationSpeed = busy ? 25 : 0;
        if (!busy) _progressBar.Value = 0;
    }

    private void ShowError(string message) => MessageBox.Show(this, message, "Discord Messenger", MessageBoxButtons.OK, MessageBoxIcon.Error);
    private void ShowInfo(string message) => MessageBox.Show(this, message, "Discord Messenger", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void LoadTokenStatus()
    {
        if (TokenStore.HasBuiltInToken())
        {
            _tokenStatusLabel.Text = "Token is built into this EXE.";
            _tokenStatusLabel.ForeColor = Color.Black;
            _tokenBox.Text = string.Empty;
            _tokenBox.Enabled = false;
            _saveTokenButton.Enabled = false;
            _deleteTokenButton.Enabled = false;
            _tokenBox.PlaceholderText = "Built-in token is active";
            return;
        }

        if (TokenStore.TokenExists())
        {
            _tokenStatusLabel.Text = "Token is saved (encrypted).";
            _tokenStatusLabel.ForeColor = Color.Black;
        }
        else
        {
            _tokenStatusLabel.Text = "No token saved.";
            _tokenStatusLabel.ForeColor = Color.FromArgb(90, 90, 90);
        }
    }

    private void SaveToken_Click(object? sender, EventArgs e)
    {
        if (TokenStore.HasBuiltInToken()) { ShowInfo("This EXE already has a built-in token."); return; }
        string token = _tokenBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(token)) { ShowError("Paste a bot token first."); return; }
        if (token.Length < 30) { ShowError("That does not look like a valid bot token."); return; }
        try
        {
            TokenStore.SaveToken(token);
            _tokenBox.Text = string.Empty;
            LoadTokenStatus();
            SetStatus("Token saved (encrypted with DPAPI).");
        }
        catch (Exception ex) { ShowError("Could not save the token. " + SafeMessage(ex)); }
    }

    private void DeleteToken_Click(object? sender, EventArgs e)
    {
        if (TokenStore.HasBuiltInToken()) { ShowInfo("This EXE has a built-in token. It cannot be deleted from the app."); return; }
        try { TokenStore.DeleteToken(); LoadTokenStatus(); SetStatus("Token deleted."); }
        catch (Exception ex) { ShowError("Could not delete the token. " + SafeMessage(ex)); }
    }

    private string? TryGetTokenOrShowError()
    {
        string? token = TokenStore.LoadToken();
        if (string.IsNullOrWhiteSpace(token)) { ShowError("No bot token found. Save your bot token first."); return null; }
        return token;
    }

    private void BrowseImages(int sectionIndex)
    {
        using var dlg = new OpenFileDialog();
        dlg.Title = $"Select images for section {sectionIndex + 1}";
        dlg.Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.webp|All files|*.*";
        dlg.Multiselect = true;
        dlg.CheckFileExists = true;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        List<string> picked = new List<string>(dlg.FileNames);
        picked.Sort((a, b) => NaturalFileNameComparer.Instance.Compare(Path.GetFileName(a), Path.GetFileName(b)));

        ListBox list = _imageLists[sectionIndex];
        int spaceLeft = MaxImagesPerSection - list.Items.Count;
        if (spaceLeft <= 0) { ShowError($"Section {sectionIndex + 1} is already full (40 images)."); return; }

        int added = 0; int skipped = 0;
        foreach (string path in picked)
        {
            if (added >= spaceLeft) { skipped++; continue; }
            bool exists = false;
            foreach (object item in list.Items) { if (string.Equals(item?.ToString(), path, StringComparison.OrdinalIgnoreCase)) { exists = true; break; } }
            if (!exists) { list.Items.Add(path); added++; }
        }
        UpdateImageCount(sectionIndex);
        if (skipped > 0) ShowInfo($"Added {added} image(s). {skipped} not added (limit {MaxImagesPerSection}).");
        else SetStatus($"Added {added} image(s) to section {sectionIndex + 1}.");
    }

    private void ClearSection(int sectionIndex) { _imageLists[sectionIndex].Items.Clear(); UpdateImageCount(sectionIndex); SetStatus($"Cleared section {sectionIndex + 1}."); }

    private void MoveImage(int sectionIndex, int direction)
    {
        ListBox list = _imageLists[sectionIndex];
        int index = list.SelectedIndex;
        if (index < 0) return;
        int newIndex = index + direction;
        if (newIndex < 0 || newIndex >= list.Items.Count) return;
        object item = list.Items[index];
        list.Items.RemoveAt(index);
        list.Items.Insert(newIndex, item);
        list.SelectedIndex = newIndex;
    }

    private void UpdateImageCount(int sectionIndex) { _imageCountLabels[sectionIndex].Text = $"{_imageLists[sectionIndex].Items.Count} / {MaxImagesPerSection}"; }

    private List<List<string>> GetSectionPaths()
    {
        var result = new List<List<string>>();
        for (int i = 0; i < SectionCount; i++)
        {
            var list = new List<string>();
            foreach (object item in _imageLists[i].Items)
            {
                string? p = item?.ToString();
                if (!string.IsNullOrWhiteSpace(p)) list.Add(p);
            }
            result.Add(list);
        }
        return result;
    }

    private void LoadHistory() { _historyEntries = HistoryStore.Load(); RefreshHistoryList(); }

    private void RefreshHistoryList()
    {
        _historyList.BeginUpdate();
        _historyList.Items.Clear();
        for (int i = _historyEntries.Count - 1; i >= 0; i--) _historyList.Items.Add(_historyEntries[i].ToDisplayString());
        _historyList.EndUpdate();
    }

    private void AddHistoryEntry(string action, string channelId, string messageId, string note)
    {
        var entry = new HistoryEntry { Time = DateTime.Now, Action = action, ChannelId = channelId, MessageId = messageId, Note = note };
        HistoryStore.Append(entry);
        _historyEntries = HistoryStore.Load();
        RefreshHistoryList();
    }

    private void HistoryList_DoubleClick(object? sender, EventArgs e)
    {
        int index = _historyList.SelectedIndex;
        if (index < 0) return;
        int realIndex = _historyEntries.Count - 1 - index;
        if (realIndex < 0 || realIndex >= _historyEntries.Count) return;
        HistoryEntry entry = _historyEntries[realIndex];
        if (!string.IsNullOrWhiteSpace(entry.ChannelId)) { _editChannelIdBox.Text = entry.ChannelId; _channelIdBox.Text = entry.ChannelId; }
        if (!string.IsNullOrWhiteSpace(entry.MessageId)) _editMessageIdBox.Text = entry.MessageId;
        SetStatus("Copied IDs from history into the edit fields.");
    }

    private static string SafeMessage(Exception ex)
    {
        string msg = ex.Message ?? "Unknown error.";
        if (msg.Length > 500) msg = msg.Substring(0, 500) + "...";
        return msg;
    }

    private static string TrimTo(string text, int max) => text.Length <= max ? text : text.Substring(0, max) + "...";
}






