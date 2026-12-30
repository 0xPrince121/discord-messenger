namespace DiscordMessenger;

public partial class MainForm : Form
{
    private const int SectionCount = 4;
    private const int MaxImagesPerSection = 40;
    private const int MaxMessageLength = 2000;

    private readonly Services.DiscordApiService _api = new Services.DiscordApiService();

    private TextBox _tokenBox = null!;
    private Button _saveTokenButton = null!;
    private Button _deleteTokenButton = null!;
    private Label _tokenStatusLabel = null!;

    private TextBox _channelIdBox = null!;
    private TextBox _messageBox = null!;
    private Label _messageCountLabel = null!;
    private Button _sendButton = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;

    private ListBox[] _imageLists = new ListBox[SectionCount];
    private Label[] _imageCountLabels = new Label[SectionCount];

    private TextBox _editChannelIdBox = null!;
    private TextBox _editMessageIdBox = null!;
    private Button _loadMessageButton = null!;
    private Button _updateMessageButton = null!;
    private TextBox _editMessageBox = null!;
    private Label _editCountLabel = null!;

    private ListBox _historyList = null!;
    private System.Collections.Generic.List<Models.HistoryEntry> _historyEntries = new System.Collections.Generic.List<Models.HistoryEntry>();

    public MainForm()
    {
        BuildUi();
        LoadTokenStatus();
        LoadHistory();
    }

    private void BuildUi()
    {
        Text = "Discord Messenger";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1160, 820);
        BackColor = Color.White;
        ForeColor = Color.Black;
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

        var root = new TableLayoutPanel();
        root.Dock = DockStyle.Fill;
        root.ColumnCount = 1;
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.BackColor = Color.White;
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildMainArea(), 0, 1);
        root.Controls.Add(BuildStatusBar(), 0, 2);
    }

    private Control BuildHeader()
    {
        var panel = new Panel();
        panel.Dock = DockStyle.Fill;
        panel.BackColor = Color.White;
        panel.Padding = new Padding(14, 8, 14, 6);

        var title = new Label();
        title.Text = "Discord Messenger";
        title.Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold, GraphicsUnit.Point);
        title.ForeColor = Color.Black;
        title.AutoSize = true;
        title.Location = new Point(14, 8);

        var subtitle = new Label();
        subtitle.Text = "Send messages and images to Discord  •  by 0xPrince121";
        subtitle.Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        subtitle.ForeColor = Color.FromArgb(80, 80, 80);
        subtitle.AutoSize = true;
        subtitle.Location = new Point(16, 40);

        var line = new Panel();
        line.Dock = DockStyle.Bottom;
        line.Height = 1;
        line.BackColor = Color.FromArgb(210, 210, 210);

        panel.Controls.Add(title);
        panel.Controls.Add(subtitle);
        panel.Controls.Add(line);
        return panel;
    }

    private Control BuildMainArea()
    {
        var main = new TableLayoutPanel();
        main.Dock = DockStyle.Fill;
        main.ColumnCount = 2;
        main.RowCount = 1;
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.Padding = new Padding(10, 8, 10, 4);
        main.BackColor = Color.White;

        var leftWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 6, 0), BackColor = Color.White };
        var rightWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0), BackColor = Color.White };

        leftWrap.Controls.Add(BuildSendColumn());
        rightWrap.Controls.Add(BuildRightColumn());

        main.Controls.Add(leftWrap, 0, 0);
        main.Controls.Add(rightWrap, 1, 0);
        return main;
    }

    private Control BuildSendColumn()
    {
        var layout = new TableLayoutPanel();
        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 4;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));   // channel
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 155));  // message
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // images
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));   // send
        layout.BackColor = Color.White;

        _tokenBox = new TextBox() { Visible = false };
        _saveTokenButton = new Button() { Visible = false };
        _deleteTokenButton = new Button() { Visible = false };
        _tokenStatusLabel = new Label() { Visible = false };

        layout.Controls.Add(BuildChannelGroup(), 0, 0);
        layout.Controls.Add(BuildMessageGroup(), 0, 1);
        layout.Controls.Add(BuildImagesGroup(), 0, 2);
        layout.Controls.Add(BuildSendBar(), 0, 3);
        return layout;
    }

    private Control BuildChannelGroup()
    {
        var group = MakeGroup("Channel");
        group.Dock = DockStyle.Fill;
        group.AutoSize = false;
        group.Margin = new Padding(0, 0, 0, 8);
        group.Padding = new Padding(12, 10, 12, 10);

        var inner = new TableLayoutPanel();
        inner.Dock = DockStyle.Fill;
        inner.ColumnCount = 2;
        inner.RowCount = 1;
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lbl = new Label();
        lbl.Text = "Channel ID";
        lbl.AutoSize = true;
        lbl.Anchor = AnchorStyles.Left;
        lbl.Margin = new Padding(0, 8, 8, 0);

        _channelIdBox = new TextBox();
        _channelIdBox.Dock = DockStyle.Top;
        _channelIdBox.PlaceholderText = "Example: 123456789012345678";
        _channelIdBox.Margin = new Padding(0, 6, 0, 2);
        _channelIdBox.BorderStyle = BorderStyle.FixedSingle;
        _channelIdBox.Font = new Font("Segoe UI", 9.5f);

        inner.Controls.Add(lbl, 0, 0);
        inner.Controls.Add(_channelIdBox, 1, 0);
        group.Controls.Add(inner);
        return group;
    }

    private Control BuildMessageGroup()
    {
        var group = MakeGroup("Message (optional)");
        group.Dock = DockStyle.Fill;
        group.AutoSize = false;
        group.Margin = new Padding(0, 0, 0, 8);

        var inner = new TableLayoutPanel();
        inner.Dock = DockStyle.Fill;
        inner.ColumnCount = 1;
        inner.RowCount = 2;
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

        _messageBox = new TextBox();
        _messageBox.Dock = DockStyle.Fill;
        _messageBox.Multiline = true;
        _messageBox.ScrollBars = ScrollBars.Vertical;
        _messageBox.MaxLength = MaxMessageLength;
        _messageBox.Margin = new Padding(0, 4, 0, 0);
        _messageBox.BorderStyle = BorderStyle.FixedSingle;
        _messageBox.Font = new Font("Segoe UI", 9.5f);
        _messageBox.TextChanged += (s, e) => UpdateCharCount(_messageBox, _messageCountLabel);

        _messageCountLabel = new Label();
        _messageCountLabel.Text = $"0 / {MaxMessageLength}";
        _messageCountLabel.AutoSize = true;
        _messageCountLabel.ForeColor = Color.FromArgb(90, 90, 90);
        _messageCountLabel.Dock = DockStyle.Right;
        _messageCountLabel.TextAlign = ContentAlignment.MiddleRight;

        var countRow = new Panel();
        countRow.Dock = DockStyle.Fill;
        countRow.Controls.Add(_messageCountLabel);

        inner.Controls.Add(_messageBox, 0, 0);
        inner.Controls.Add(countRow, 0, 1);
        group.Controls.Add(inner);
        return group;
    }
}







