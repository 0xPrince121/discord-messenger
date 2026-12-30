namespace DiscordMessenger;

public partial class MainForm
{
    private Control BuildImagesGroup()
    {
        var group = MakeGroup("Images (4 sections, up to 40 images each)");
        group.Dock = DockStyle.Fill;
        group.AutoSize = false;

        var grid = new TableLayoutPanel();
        grid.Dock = DockStyle.Fill;
        grid.ColumnCount = 2;
        grid.RowCount = 2;
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.Margin = new Padding(0, 4, 0, 0);

        for (int i = 0; i < SectionCount; i++)
        {
            grid.Controls.Add(BuildImageSection(i), i % 2, i / 2);
        }

        group.Controls.Add(grid);
        return group;
    }

    private Control BuildImageSection(int index)
    {
        var panel = new Panel();
        panel.Dock = DockStyle.Fill;
        panel.Padding = new Padding(3);
        panel.Margin = new Padding(2);

        var inner = new TableLayoutPanel();
        inner.Dock = DockStyle.Fill;
        inner.ColumnCount = 1;
        inner.RowCount = 3;
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        inner.BackColor = Color.White;
        inner.Padding = new Padding(6, 6, 6, 4);
        inner.BorderStyle = BorderStyle.FixedSingle;

        var titleRow = new Panel();
        titleRow.Dock = DockStyle.Fill;
        titleRow.Height = 22;

        var title = new Label();
        title.Text = $"Section {index + 1}";
        title.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        title.AutoSize = true;
        title.ForeColor = Color.Black;
        title.Dock = DockStyle.Left;

        _imageCountLabels[index] = new Label();
        _imageCountLabels[index].Text = "0 / 40";
        _imageCountLabels[index].AutoSize = true;
        _imageCountLabels[index].ForeColor = Color.FromArgb(60, 60, 60);
        _imageCountLabels[index].Dock = DockStyle.Right;

        titleRow.Controls.Add(_imageCountLabels[index]);
        titleRow.Controls.Add(title);

        _imageLists[index] = new ListBox();
        _imageLists[index].Dock = DockStyle.Fill;
        _imageLists[index].SelectionMode = SelectionMode.One;
        _imageLists[index].IntegralHeight = false;
        _imageLists[index].HorizontalScrollbar = true;
        _imageLists[index].Margin = new Padding(0, 2, 0, 2);
        _imageLists[index].BorderStyle = BorderStyle.FixedSingle;
        _imageLists[index].Font = new Font("Segoe UI", 8.5f);

        var buttons = new FlowLayoutPanel();
        buttons.Dock = DockStyle.Fill;
        buttons.AutoSize = false;
        buttons.FlowDirection = FlowDirection.LeftToRight;
        buttons.WrapContents = false;
        buttons.Margin = new Padding(0);
        buttons.Padding = new Padding(0, 0, 0, 0);

        int idx = index;
        var browseBtn = MakeSmallButton("Browse...");
        browseBtn.Click += (s, e) => BrowseImages(idx);
        var clearBtn = MakeSmallButton("Clear");
        clearBtn.Click += (s, e) => ClearSection(idx);

        buttons.Controls.Add(browseBtn);
        buttons.Controls.Add(clearBtn);

        inner.Controls.Add(titleRow, 0, 0);
        inner.Controls.Add(_imageLists[index], 0, 1);
        inner.Controls.Add(buttons, 0, 2);
        panel.Controls.Add(inner);
        return panel;
    }

    private Control BuildSendBar()
    {
        var panel = new TableLayoutPanel();
        panel.Dock = DockStyle.Fill;
        panel.ColumnCount = 2;
        panel.RowCount = 1;
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.Margin = new Padding(0, 6, 0, 0);

        _sendButton = MakeButton("Send", true);
        _sendButton.Dock = DockStyle.Fill;
        _sendButton.Margin = new Padding(0, 4, 8, 4);
        _sendButton.Click += Send_Click;

        var note = new Label();
        note.Text = "Sends section 1→2→3→4. Text goes with the first section.";
        note.Dock = DockStyle.Fill;
        note.TextAlign = ContentAlignment.MiddleLeft;
        note.ForeColor = Color.FromArgb(80, 80, 80);
        note.AutoEllipsis = true;

        panel.Controls.Add(_sendButton, 0, 0);
        panel.Controls.Add(note, 1, 0);
        return panel;
    }

    private Control BuildRightColumn()
    {
        var layout = new TableLayoutPanel();
        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        layout.Controls.Add(BuildEditGroup());
        layout.Controls.Add(BuildHistoryGroup());
        return layout;
    }

    private Control BuildEditGroup()
    {
        var group = MakeGroup("Edit a sent message");
        group.Dock = DockStyle.Fill;
        group.AutoSize = false;

        var inner = new TableLayoutPanel();
        inner.Dock = DockStyle.Fill;
        inner.ColumnCount = 1;
        inner.RowCount = 5;
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var channelRow = new TableLayoutPanel();
        channelRow.Dock = DockStyle.Top;
        channelRow.AutoSize = true;
        channelRow.ColumnCount = 2;
        channelRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        channelRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var chLbl = new Label { Text = "Channel ID", AutoSize = true, Padding = new Padding(0, 8, 10, 0) };
        _editChannelIdBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Channel ID", Margin = new Padding(0, 4, 0, 0), BorderStyle = BorderStyle.FixedSingle };
        channelRow.Controls.Add(chLbl, 0, 0);
        channelRow.Controls.Add(_editChannelIdBox, 1, 0);

        var msgRow = new TableLayoutPanel();
        msgRow.Dock = DockStyle.Top;
        msgRow.AutoSize = true;
        msgRow.ColumnCount = 2;
        msgRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        msgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var msgLbl = new Label { Text = "Message ID", AutoSize = true, Padding = new Padding(0, 8, 10, 0) };
        _editMessageIdBox = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Message ID", Margin = new Padding(0, 4, 0, 0), BorderStyle = BorderStyle.FixedSingle };
        msgRow.Controls.Add(msgLbl, 0, 0);
        msgRow.Controls.Add(_editMessageIdBox, 1, 0);

        var btnRow = new FlowLayoutPanel();
        btnRow.Dock = DockStyle.Fill;
        btnRow.AutoSize = true;
        btnRow.FlowDirection = FlowDirection.LeftToRight;
        btnRow.Margin = new Padding(0, 6, 0, 6);

        _loadMessageButton = MakeButton("Load message", false);
        _loadMessageButton.Click += LoadMessage_Click;
        _updateMessageButton = MakeButton("Update message", true);
        _updateMessageButton.Click += UpdateMessage_Click;
        btnRow.Controls.Add(_loadMessageButton);
        btnRow.Controls.Add(_updateMessageButton);

        _editMessageBox = new TextBox();
        _editMessageBox.Dock = DockStyle.Fill;
        _editMessageBox.Multiline = true;
        _editMessageBox.ScrollBars = ScrollBars.Vertical;
        _editMessageBox.MaxLength = MaxMessageLength;
        _editMessageBox.Margin = new Padding(0, 4, 0, 0);
        _editMessageBox.BorderStyle = BorderStyle.FixedSingle;
        _editMessageBox.TextChanged += (s, e) => UpdateCharCount(_editMessageBox, _editCountLabel);

        _editCountLabel = new Label();
        _editCountLabel.Text = $"0 / {MaxMessageLength}";
        _editCountLabel.AutoSize = true;
        _editCountLabel.ForeColor = Color.FromArgb(90, 90, 90);
        _editCountLabel.Dock = DockStyle.Right;

        var countRow = new Panel();
        countRow.Dock = DockStyle.Fill;
        countRow.Height = 22;
        countRow.Controls.Add(_editCountLabel);

        inner.Controls.Add(channelRow, 0, 0);
        inner.Controls.Add(msgRow, 0, 1);
        inner.Controls.Add(btnRow, 0, 2);
        inner.Controls.Add(_editMessageBox, 0, 3);
        inner.Controls.Add(countRow, 0, 4);
        group.Controls.Add(inner);
        return group;
    }

    private Control BuildHistoryGroup()
    {
        var group = MakeGroup("History (saved locally)");
        group.Dock = DockStyle.Fill;
        group.AutoSize = false;

        var inner = new TableLayoutPanel();
        inner.Dock = DockStyle.Fill;
        inner.ColumnCount = 1;
        inner.RowCount = 2;
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _historyList = new ListBox();
        _historyList.Dock = DockStyle.Fill;
        _historyList.IntegralHeight = false;
        _historyList.HorizontalScrollbar = true;
        _historyList.Font = new Font("Consolas", 8.5f);
        _historyList.Margin = new Padding(0, 4, 0, 2);
        _historyList.BorderStyle = BorderStyle.FixedSingle;
        _historyList.DoubleClick += HistoryList_DoubleClick;

        var hint = new Label();
        hint.Text = "Double-click an entry to copy IDs into edit fields.";
        hint.Dock = DockStyle.Fill;
        hint.AutoSize = false;
        hint.Height = 20;
        hint.ForeColor = Color.FromArgb(90, 90, 90);
        hint.Margin = new Padding(0, 2, 0, 0);

        inner.Controls.Add(_historyList, 0, 0);
        inner.Controls.Add(hint, 0, 1);
        group.Controls.Add(inner);
        return group;
    }

    private Control BuildStatusBar()
    {
        var panel = new Panel();
        panel.Dock = DockStyle.Fill;
        panel.BackColor = Color.White;
        panel.Padding = new Padding(12, 4, 12, 4);

        var topLine = new Panel();
        topLine.Dock = DockStyle.Top;
        topLine.Height = 1;
        topLine.BackColor = Color.FromArgb(210, 210, 210);

        var layout = new TableLayoutPanel();
        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 2;
        layout.RowCount = 1;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _statusLabel = new Label();
        _statusLabel.Text = "Ready.";
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.ForeColor = Color.FromArgb(30, 30, 30);
        _statusLabel.AutoEllipsis = true;

        _progressBar = new ProgressBar();
        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        _progressBar.Value = 0;
        _progressBar.Style = ProgressBarStyle.Continuous;
        _progressBar.Margin = new Padding(8, 8, 0, 6);

        layout.Controls.Add(_statusLabel, 0, 0);
        layout.Controls.Add(_progressBar, 1, 0);

        panel.Controls.Add(layout);
        panel.Controls.Add(topLine);
        return panel;
    }
}












