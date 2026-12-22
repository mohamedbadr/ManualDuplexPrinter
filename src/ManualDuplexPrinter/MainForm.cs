using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Main window. Walks through: choose a PDF or Word file -> confirm page count and settings -> preview ->
/// print odd pages -> you flip the stack -> print even pages.
/// Reset returns the window to how it was at startup.
/// </summary>
public sealed class MainForm : Form
{
    private const int PrintDpi = 200;

    // ---- Controls -------------------------------------------------------
    // A path reads left to right in either interface language.
    private readonly TextBox _fileBox = new()
    {
        ReadOnly = true,
        TabStop = false,   // otherwise it takes the first focus and shows the path highlighted
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        RightToLeft = RightToLeft.No,
        BackColor = Theme.Surface,
        BorderStyle = BorderStyle.FixedSingle,
    };
    private readonly ToolStripMenuItem _pdfMenu = new();
    private readonly ToolStripMenuItem _deletePagesItem = new();
    private readonly ToolStripMenuItem _numberPagesItem = new();
    private readonly ToolStripMenuItem _colorsItem = new();
    private readonly ToolStripMenuItem _imagesItem = new();
    private readonly ToolStripMenuItem _settingsMenu = new();
    private readonly ToolStripMenuItem _interfaceMenu = new();
    private readonly ToolStripMenuItem _helpItem = new() { ShortcutKeys = Keys.F1 };
    private readonly ToolStripMenuItem _whatsNewItem = new();
    private readonly ToolStripMenuItem _aboutItem = new();
    private readonly ToolTip _tips = new() { AutoPopDelay = 15000 };
    private readonly ToolStripMenuItem _showLogItem = new();
    private readonly ToolStripMenuItem _updateItem = new();
    // Each language is listed under its own name, so it can be found from the other one.
    private readonly ToolStripMenuItem _englishInterfaceItem = new("English");
    private readonly ToolStripMenuItem _arabicInterfaceItem = new("العربية");
    private readonly List<(Label Label, Func<string> Text)> _rowLabels = new();
    private readonly Button _browseButton = new();
    private readonly Label _dropZone = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };

    private readonly RadioButton _englishRadio = new() { AutoSize = true };
    private readonly RadioButton _arabicRadio = new() { AutoSize = true };
    private readonly RadioButton _faceDownRadio = new() { AutoSize = true, Checked = true };
    private readonly RadioButton _faceUpRadio = new() { AutoSize = true };
    // A question-mark icon beside "Pages come out:" that asks the face down / face up question again.
    private readonly IconButton _facingAskButton = new("\uE9CE");   // a question mark in a circle

    private readonly ComboBox _printerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _paperCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DisplayMember = "PaperName" };

    private readonly NumericUpDown _pagesUpDown = new() { Minimum = 1, Maximum = 1, Value = 1, Width = 90 };
    private readonly Label _pageCountLabel = new() { AutoSize = true, ForeColor = Theme.Muted, Anchor = AnchorStyles.Left };

    private readonly Label _summaryLabel = new() { AutoSize = true };

    private readonly Button _startButton = new();
    private readonly Button _previewButton = new();
    private readonly Button _continueButton = new() { Enabled = false };
    private readonly Button _resetButton = new();

    private readonly Label _stepLabel = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 11f) };
    private readonly ProgressLine _progress = new() { Dock = DockStyle.Fill };
    private readonly Label _titleLabel = new() { AutoSize = true, ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI Semibold", 17f) };
    private readonly Label _versionLabel = new() { AutoSize = true, ForeColor = Theme.AccentSoft, BackColor = Color.Transparent };

    private readonly TextBox _log = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None,
        BackColor = Theme.Surface,
        ForeColor = Theme.Muted,
    };

    private readonly Panel _logFrame = new() { Dock = DockStyle.Fill, BackColor = Theme.Disabled, Padding = new Padding(1) };

    private readonly Font _englishLogFont = new("Consolas", 9f);
    private readonly Font _arabicLogFont = new("Segoe UI", 9f);   // Consolas has no Arabic letters

    // ---- State ----------------------------------------------------------
    private PdfPageRenderer _renderer;
    private string _filePath = "";
    private byte[] _wordPdf;                         // what a Word file was converted to; null for a PDF
    private DateTime _fileModified;                  // of the file as it was when opened
    private TaskCompletionSource<bool> _flipGate;   // set only while waiting for the flip
    private CancellationTokenSource _queueWait;     // set only while following a pass in the print queue
    private Task _job = Task.CompletedTask;
    private bool _starting;                          // true while startup values are being applied
    private bool _showingFacing;                     // true while the face up/down choice is set from settings
    private bool _helpShown;                         // "How to use" has opened by itself before
    private string _lastSeenVersion;                 // the version whose "What's new" was last shown
    private CancellationTokenSource _watch;          // set while the printer's own status is being read
    private TableLayoutPanel _body;                  // everything below the header
    private int _contentHeight;                      // what the body needs without the log
    private int _logHeight;                          // height the log gets when it is shown
    private Update _update;                          // a newer release, once one has been found

    public MainForm()
    {
        using (var iconStream = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
            Icon = new Icon(iconStream);
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        MinimumSize = new Size(Px(760), Px(520));
        Width = Px(880);                // the height follows the content, see FitHeight
        _logHeight = Px(240);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;   // child controls pass drops up to the window

        BuildLayout();
        WireEvents();
        ResetToStartup();
    }

    /// <summary>Puts the window in its startup state. Used at launch and by Reset.</summary>
    private void ResetToStartup()
    {
        _starting = true;
        StopWatching();
        var settings = AppSettings.Load();
        Strings.Arabic = settings.ArabicInterface;
        _helpShown = settings.HelpShown;
        _lastSeenVersion = settings.LastSeenVersion;

        _renderer?.Dispose();
        _renderer = null;
        _filePath = "";
        _wordPdf = null;
        _fileBox.Clear();

        _arabicRadio.Checked = settings.Arabic;
        _englishRadio.Checked = !settings.Arabic;
        LoadPrinters(settings.Printer);
        ShowFacing(ask: false);

        _pagesUpDown.Value = 1;
        _pagesUpDown.Maximum = 1;
        _progress.Value = 0;
        _log.Clear();
        ShowLog(settings.ShowLog);
        ApplyInterfaceLanguage();
        Log(Strings.Welcome);

        _starting = false;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _body.PerformLayout();
        FitHeight();
        CenterToScreen();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // A first install gets "How to use"; an update gets what is new since the version last seen.
        var notes = WhatsNew.ForStartup(_lastSeenVersion, firstRun: !_helpShown);
        if (!_helpShown) ShowHelp();
        else if (notes.Length > 0) ShowWhatsNew(notes);
        _helpShown = true;
        _lastSeenVersion = WhatsNew.Current.ToString(3);
        RememberChoices();
        ShowFacing(ask: true);   // a printer never asked about, such as on a first install
        CheckForUpdate(asked: false);
    }

    /// <summary>
    /// Makes the window as tall as its content, plus the log when that is shown, within the screen.
    /// A maximized window is left alone.
    /// </summary>
    private void FitHeight()
    {
        if (!IsHandleCreated || WindowState != FormWindowState.Normal) return;

        var screen = Screen.FromControl(this).WorkingArea;
        int log = _showLogItem.Checked ? _logHeight + _logFrame.Margin.Vertical : 0;
        int wanted = Height - _body.Height + _contentHeight + log;
        Height = Math.Min(wanted, screen.Height);
        if (Bottom > screen.Bottom) Top = Math.Max(screen.Top, screen.Bottom - Height);
    }

    /// <summary>Puts every text and the window direction in the interface language.</summary>
    private void ApplyInterfaceLanguage()
    {
        bool arabic = Strings.Arabic;
        var paper = _paperCombo.SelectedItem;

        SuspendLayout();
        RightToLeft = arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = arabic;
        _log.Font = arabic ? _arabicLogFont : _englishLogFont;

        Text = Strings.AppTitle;
        _titleLabel.Text = Strings.AppTitle;
        _versionLabel.Text = Strings.Version(typeof(MainForm).Assembly.GetName().Version.ToString(3));
        _pdfMenu.Text = Strings.PdfToolsMenu;
        _deletePagesItem.Text = Strings.DeletePages;
        _deletePagesItem.ToolTipText = Strings.DeletePagesTip;
        _numberPagesItem.Text = Strings.AddPageNumbers;
        _numberPagesItem.ToolTipText = Strings.AddPageNumbersTip;
        _colorsItem.Text = Strings.ChangeColors;
        _colorsItem.ToolTipText = Strings.ChangeColorsTip;
        _imagesItem.Text = Strings.ImagesToPdf;
        _imagesItem.ToolTipText = Strings.ImagesToPdfTip;
        _settingsMenu.Text = Strings.SettingsMenu;
        _interfaceMenu.Text = Strings.InterfaceMenu;
        _helpItem.Text = Strings.HelpMenu;
        _whatsNewItem.Text = Strings.WhatsNewMenu;
        _aboutItem.Text = Strings.AboutMenu;
        _showLogItem.Text = Strings.ShowLogMenu;
        _updateItem.Text = UpdateMenuText();
        _englishInterfaceItem.Checked = !arabic;
        _arabicInterfaceItem.Checked = arabic;
        foreach (var (label, text) in _rowLabels) label.Text = text();
        _browseButton.Text = Strings.Browse;
        _englishRadio.Text = Strings.English;
        _arabicRadio.Text = Strings.ArabicDocument;
        _faceDownRadio.Text = Strings.FaceDown;
        _faceUpRadio.Text = Strings.FaceUp;
        _facingAskButton.AccessibleName = Strings.FacingTitle;   // read out instead of the icon character
        _previewButton.Text = Strings.Preview;
        _startButton.Text = Strings.StartJob;
        _continueButton.Text = Strings.Continue;
        _resetButton.Text = Strings.Reset;
        ApplyTips();
        _pageCountLabel.Text = _renderer == null ? Strings.OpenFileFirst : Strings.PagesDetected(_renderer.PageCount);
        SetStep(_renderer == null ? Strings.Idle : Strings.ReadyToStart);
        UpdateDropZone();
        ResumeLayout(true);

        if (paper != null) _paperCombo.SelectedItem = paper;
        UpdateSummary();
    }

    private void ApplyTips()
    {
        _tips.SetToolTip(_englishRadio, Strings.DocumentLanguageTip);
        _tips.SetToolTip(_arabicRadio, Strings.DocumentLanguageTip);
        _tips.SetToolTip(_faceDownRadio, Strings.FacingTip);
        _tips.SetToolTip(_faceUpRadio, Strings.FacingTip);
        _tips.SetToolTip(_facingAskButton, Strings.FacingAskTip);
        _tips.SetToolTip(_printerCombo, Strings.PrinterTip);
        _tips.SetToolTip(_paperCombo, Strings.PaperTip);
        // The number box is covered by its own parts, which each need the tip.
        foreach (Control part in _pagesUpDown.Controls) _tips.SetToolTip(part, Strings.PagesTip);
        _tips.SetToolTip(_previewButton, Strings.PreviewTip);
        _tips.SetToolTip(_startButton, Strings.StartTip);
        _tips.SetToolTip(_continueButton, Strings.ContinueTip);
        _tips.SetToolTip(_resetButton, Strings.ResetTip);
    }

    // ---- Layout ---------------------------------------------------------
    private int Px(int value) => LogicalToDeviceUnits(value);

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(Px(24), Px(12), Px(24), Px(12)),
            AutoScroll = true,   // for windows too short to show everything
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _body = root;

        Theme.Secondary(_browseButton);
        Theme.Secondary(_previewButton);
        Theme.Primary(_startButton);
        Theme.Primary(_continueButton);
        Theme.Secondary(_resetButton);
        _facingAskButton.Size = new Size(Px(28), Px(28));
        foreach (var button in new[] { _browseButton, _previewButton, _startButton, _continueButton, _resetButton })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(Px(108), Px(36));
            button.Padding = new Padding(Px(10), 0, Px(10), 0);
        }

        var filePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
        filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filePanel.Controls.Add(_fileBox, 0, 0);
        filePanel.Controls.Add(_browseButton, 1, 0);

        var languagePanel = Flow(_englishRadio, _arabicRadio);
        var pagesPanel = Flow(_pagesUpDown, _pageCountLabel);
        var facingPanel = Flow(_faceDownRadio, _faceUpRadio);

        AddRow(root, () => Strings.FileLabel, filePanel);
        _dropZone.Height = Px(52);
        _dropZone.Margin = new Padding(Px(3), Px(4), Px(3), Px(8));
        AddWide(root, _dropZone);
        AddRow(root, () => Strings.DocumentLanguageLabel, languagePanel);
        AddRow(root, () => Strings.PrinterLabel, _printerCombo);
        AddRow(root, () => Strings.FacingLabel, facingPanel, _facingAskButton);
        AddRow(root, () => Strings.PaperSizeLabel, _paperCombo);
        AddRow(root, () => Strings.PagesLabel, pagesPanel);

        // What is about to happen, set apart from the choices above it.
        var summary = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            BackColor = Theme.Surface,
            Padding = new Padding(Px(14), Px(10), Px(14), Px(10)),
            Margin = new Padding(Px(3), Px(8), Px(3), Px(8)),
        };
        summary.Controls.Add(_summaryLabel);
        _summaryLabel.Location = new Point(summary.Padding.Left, summary.Padding.Top);
        AddWide(root, summary);

        // The job's actions together; Reset apart at the far end.
        var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var jobButtons = Flow(_previewButton, _startButton, _continueButton);
        jobButtons.Margin = Padding.Empty;
        actions.Controls.Add(jobButtons, 0, 0);
        actions.Controls.Add(_resetButton, 1, 0);
        AddWide(root, actions);

        _stepLabel.Margin = new Padding(Px(3), Px(8), Px(3), Px(6));
        AddWide(root, _stepLabel);
        _progress.Height = Px(6);
        _progress.Margin = new Padding(Px(3), 0, Px(3), Px(8));
        AddWide(root, _progress);

        root.Layout += (_, _) =>
        {
            // Long lines wrap at the window's width instead of running off it.
            int width = Math.Max(Px(200), root.ClientSize.Width - root.Padding.Horizontal - Px(34));
            if (_summaryLabel.MaximumSize.Width != width)
            {
                _summaryLabel.MaximumSize = new Size(width, 0);
                _stepLabel.MaximumSize = new Size(width, 0);
            }

            // The stretching log row hides the real height from AutoScroll, so state it.
            int[] rows = root.GetRowHeights();
            int log = _showLogItem.Checked ? Px(100) : 0;
            int content = rows.Take(rows.Length - 1).Sum() + root.Padding.Vertical;
            int needed = content + log;
            if (root.AutoScrollMinSize.Height != needed) root.AutoScrollMinSize = new Size(0, needed);

            // With the log hidden the window follows the content, such as a long flip instruction.
            if (content != _contentHeight)
            {
                _contentHeight = content;
                if (!_showLogItem.Checked && IsHandleCreated) BeginInvoke(FitHeight);
            }
        };

        // Log fills the remaining height on the last row.
        _logFrame.MinimumSize = new Size(0, Px(100));
        var logPad = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = new Padding(Px(8)) };
        logPad.Controls.Add(_log);
        _logFrame.Controls.Add(logPad);
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowCount++;
        root.Controls.Add(_logFrame, 0, root.RowCount - 1);
        root.SetColumnSpan(_logFrame, 2);

        _interfaceMenu.DropDownItems.AddRange(new ToolStripItem[] { _englishInterfaceItem, _arabicInterfaceItem });
        _settingsMenu.DropDownItems.Add(_interfaceMenu);
        _settingsMenu.DropDownItems.Add(_showLogItem);
        _settingsMenu.DropDownItems.Add(_updateItem);
        var menu = new MenuStrip { Renderer = Theme.MenuRenderer(), BackColor = Color.White, ForeColor = Theme.Ink, Padding = new Padding(Px(16), Px(3), Px(16), Px(3)) };
        _pdfMenu.DropDownItems.AddRange(new ToolStripItem[] { _deletePagesItem, _numberPagesItem, _colorsItem, new ToolStripSeparator(), _imagesItem });
        menu.Items.Add(_pdfMenu);
        menu.Items.Add(_settingsMenu);
        menu.Items.Add(_helpItem);
        menu.Items.Add(_whatsNewItem);
        menu.Items.Add(_aboutItem);

        // Docked controls are placed last-added first: menu, then header, then the rest.
        Controls.Add(root);
        Controls.Add(Header());
        Controls.Add(menu);
        MainMenuStrip = menu;
    }

    /// <summary>The coloured band with the icon, name and version, as on the About window.</summary>
    private Control Header()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Px(72),
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(Px(24), Px(8), Px(24), Px(8)),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        header.Paint += (_, e) => Theme.PaintHeader(header, e);
        header.Resize += (_, _) => header.Invalidate(true);

        var picture = new PictureBox
        {
            Size = new Size(Px(54), Px(54)),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, Px(8), 0),
        };
        using (var stream = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
        using (var icon = new Icon(stream, 256, 256))
            picture.Image = icon.ToBitmap();
        header.Controls.Add(picture, 0, 0);
        header.SetRowSpan(picture, 2);

        _titleLabel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        _versionLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        header.Controls.Add(_titleLabel, 1, 0);
        header.Controls.Add(_versionLabel, 1, 1);
        return header;
    }

    private FlowLayoutPanel Flow(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.AddRange(controls);
        return panel;
    }

    /// <summary>A row with a label and its content; besideLabel, if given, goes right after the label's text.</summary>
    private void AddRow(TableLayoutPanel table, Func<string> text, Control content, Control besideLabel = null)
    {
        var label = new Label { AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Theme.Muted, Margin = new Padding(0, Px(6), Px(16), Px(6)) };
        _rowLabels.Add((label, text));
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        if (besideLabel == null)
        {
            table.Controls.Add(label, 0, table.RowCount - 1);
        }
        else
        {
            label.Margin = new Padding(0, Px(6), Px(2), Px(6));
            besideLabel.Anchor = AnchorStyles.Left;
            besideLabel.Margin = new Padding(0, Px(2), Px(10), 0);   // centred on the label's text
            var labelPanel = Flow(label, besideLabel);
            table.Controls.Add(labelPanel, 0, table.RowCount - 1);
        }
        table.Controls.Add(content, 1, table.RowCount - 1);
    }

    /// <summary>A row that spans both columns.</summary>
    private static void AddWide(TableLayoutPanel table, Control content)
    {
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(content, 0, table.RowCount - 1);
        table.SetColumnSpan(content, 2);
    }

    private void WireEvents()
    {
        _englishInterfaceItem.Click += (_, _) => ChooseInterfaceLanguage(arabic: false);
        _arabicInterfaceItem.Click += (_, _) => ChooseInterfaceLanguage(arabic: true);
        _helpItem.Click += (_, _) => ShowHelp();
        _whatsNewItem.Click += (_, _) => ShowWhatsNew(WhatsNew.Releases);
        _aboutItem.Click += (_, _) => ShowAbout();
        _showLogItem.Click += (_, _) => { ShowLog(!_showLogItem.Checked); RememberChoices(); };
        _updateItem.Click += (_, _) =>
        {
            if (_update == null) CheckForUpdate(asked: true);
            else OfferUpdate();
        };
        _browseButton.Click += BrowseButton_Click;
        _deletePagesItem.Click += (_, _) => DeletePages();
        _numberPagesItem.Click += (_, _) => AddPageNumbers();
        _colorsItem.Click += (_, _) => ChangeColors();
        _imagesItem.Click += (_, _) => ImagesToPdf();
        DragEnter += (_, e) =>
        {
            e.Effect = CanDrop(e) ? DragDropEffects.Copy : DragDropEffects.None;
            UpdateDropZone(dragging: e.Effect == DragDropEffects.Copy);
        };
        DragLeave += (_, _) => UpdateDropZone();
        DragDrop += OnFileDropped;
        _dropZone.Paint += DrawDropZoneBorder;
        _dropZone.SizeChanged += (_, _) => _dropZone.Invalidate();
        _englishRadio.CheckedChanged += (_, _) => UpdateSummary();
        _arabicRadio.CheckedChanged += (_, _) => { UpdateSummary(); RememberChoices(); };
        _faceDownRadio.CheckedChanged += FacingChanged;
        _faceUpRadio.CheckedChanged += FacingChanged;
        _facingAskButton.Click += (_, _) => AskFacing();
        _printerCombo.SelectedIndexChanged += (_, _) =>
        {
            LoadPaperSizes();
            ShowFacing(ask: false);
            RememberChoices();
            // Asked after the list has closed, for a printer chosen for the first time.
            if (!_starting) BeginInvoke(() => ShowFacing(ask: true));
        };
        _paperCombo.SelectedIndexChanged += (_, _) => UpdateSummary();
        _pagesUpDown.ValueChanged += (_, _) => UpdateSummary();

        _startButton.Click += StartButton_Click;
        _previewButton.Click += (_, _) => ShowPreview();
        _continueButton.Click += (_, _) => _flipGate?.TrySetResult(true);
        _resetButton.Click += ResetButton_Click;

        FormClosing += (_, e) =>
        {
            string question = _flipGate != null ? Strings.CloseAtFlip
                : _queueWait != null ? Strings.CloseWhilePrinting
                : null;
            if (question != null && !Dialogs.Ask(this, Strings.CloseTitle, question, defaultYes: true))
                e.Cancel = true;
        };
    }

    private void ChooseInterfaceLanguage(bool arabic)
    {
        if (Strings.Arabic == arabic) return;
        Strings.Arabic = arabic;
        ApplyInterfaceLanguage();
        RememberChoices();
    }

    /// <summary>Shows or hides the log. It is still written to while hidden.</summary>
    private void ShowLog(bool show)
    {
        bool changed = show != _showLogItem.Checked;
        // Keep the height the log was resized to, for when it is shown again.
        if (changed && !show && _logFrame.Visible && WindowState == FormWindowState.Normal)
            _logHeight = _logFrame.Height;

        _showLogItem.Checked = show;
        _logFrame.Visible = show;
        _body.PerformLayout();
        if (changed) FitHeight();
        if (show) _log.ScrollToCaret();
    }

    private void ShowHelp()
    {
        using var help = new HelpForm();
        help.Icon = Icon;
        help.ShowDialog(this);
    }

    private void ShowWhatsNew(WhatsNewRelease[] releases)
    {
        if (releases.Length == 0)
        {
            Dialogs.Inform(this, Strings.WhatsNewTitle, Strings.WhatsNewNone);
            return;
        }
        using var whatsNew = new WhatsNewForm(releases);
        whatsNew.Icon = Icon;
        whatsNew.ShowDialog(this);
    }

    private void ShowAbout()
    {
        using var about = new AboutForm();
        about.Icon = Icon;
        about.ShowDialog(this);
    }

    // ---- Updates --------------------------------------------------------
    private string UpdateMenuText() =>
        _update == null ? Strings.CheckForUpdatesMenu : Strings.InstallUpdateMenu(_update.Version.ToString(3));

    /// <summary>
    /// Looks for a newer release. At startup (not <paramref name="asked"/>) a failure only goes to the
    /// log, and nothing is asked while the app is busy; the menu item then offers the update.
    /// </summary>
    private async void CheckForUpdate(bool asked)
    {
        _updateItem.Enabled = false;
        Update found = null;
        string error = null;
        try
        {
            found = await UpdateChecker.FindAsync(typeof(MainForm).Assembly.GetName().Version);
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        if (IsDisposed) return;

        bool idle = _startButton.Enabled;
        _updateItem.Enabled = idle;
        _update = found;
        _updateItem.Text = UpdateMenuText();

        if (error != null)
        {
            Log(Strings.CouldNotCheckUpdates(error));
            if (asked) Dialogs.Warn(this, Strings.UpdateTitle, Strings.CouldNotCheckUpdates(error));
        }
        else if (found == null)
        {
            if (asked) Dialogs.Inform(this, Strings.UpdateTitle, Strings.UpToDate);
        }
        else
        {
            Log(Strings.UpdateAvailable(found.Version.ToString(3)));
            // CanFocus is false while another window of the app is open over this one.
            if (idle && CanFocus) OfferUpdate();
        }
    }

    /// <summary>Asks, then downloads the setup, starts it and closes the app so it can be replaced.</summary>
    private async void OfferUpdate()
    {
        string version = _update.Version.ToString(3);
        if (!Dialogs.Ask(this, Strings.UpdateTitle, Strings.UpdateQuestion(version), defaultYes: true)) return;

        SetRunning(true);
        try
        {
            SetStep(Strings.Downloading(version));
            _progress.Maximum = 100;
            string setup = await UpdateChecker.DownloadAsync(_update, new Progress<int>(percent =>
            {
                // A late report must not move the bar once the download is over.
                if (!_startButton.Enabled) _progress.Value = percent;
            }));
            if (IsDisposed) return;   // closed while downloading

            Process.Start(new ProcessStartInfo(setup) { UseShellExecute = true });
            Close();
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            // 1223: the Windows permission prompt for the setup was refused.
            string reason = Strings.CouldNotUpdate(
                ex is Win32Exception { NativeErrorCode: 1223 } ? Strings.SetupNotAllowed : ex.Message);
            SetRunning(false);
            Log(reason);
            SetStep(reason);
            Dialogs.Warn(this, Strings.UpdateTitle, reason);
        }
    }

    // ---- Printers and paper ---------------------------------------------
    private void LoadPrinters(string remembered)
    {
        _printerCombo.Items.Clear();
        foreach (string name in PrinterSettings.InstalledPrinters)
            _printerCombo.Items.Add(name);

        string defaultName = new PrinterSettings().PrinterName;
        int index = remembered == null ? -1 : _printerCombo.Items.IndexOf(remembered);
        if (index < 0) index = _printerCombo.Items.IndexOf(defaultName);
        _printerCombo.SelectedIndex = index >= 0 ? index : (_printerCombo.Items.Count > 0 ? 0 : -1);
        LoadPaperSizes();
    }

    private void LoadPaperSizes()
    {
        _paperCombo.Items.Clear();
        if (_printerCombo.SelectedItem is not string printer) return;

        var settings = new PrinterSettings { PrinterName = printer };
        PaperSize selected = null;
        foreach (PaperSize size in settings.PaperSizes)
        {
            _paperCombo.Items.Add(size);
            if (size.Kind == PaperKind.A4) selected = size;
        }
        if (selected != null) _paperCombo.SelectedItem = selected;
        else if (_paperCombo.Items.Count > 0) _paperCombo.SelectedIndex = 0;
    }

    /// <summary>
    /// Shows whether the selected printer puts pages out face up, as remembered for it in settings.
    /// For a printer not asked about yet it shows face down, or, with ask, asks and remembers the answer
    /// (closing the question leaves face down, and the question comes again next time).
    /// </summary>
    private void ShowFacing(bool ask)
    {
        if (_printerCombo.SelectedItem is not string printer) return;
        bool known = AppSettings.Load().FaceUpPrinters.TryGetValue(printer, out bool faceUp);
        if (known && ask) return;   // already shown when the printer was selected
        if (!known && ask)
        {
            AskFacing();
            return;
        }
        SetFacing(faceUp);
    }

    /// <summary>
    /// Asks whether the selected printer puts pages out face down or face up, then shows and
    /// remembers the answer. Closing the question changes nothing. Used for a printer chosen for
    /// the first time and by the icon beside "Pages come out:".
    /// </summary>
    private void AskFacing()
    {
        if (_printerCombo.SelectedItem is not string printer) return;
        bool? current = AppSettings.Load().FaceUpPrinters.TryGetValue(printer, out bool saved) ? saved : null;
        using var form = new PrinterFacingForm(printer, current) { Icon = Icon };
        if (form.ShowDialog(this) != DialogResult.OK || form.FaceUp is not bool faceUp) return;
        RememberFacing(printer, faceUp);
        SetFacing(faceUp);
    }

    /// <summary>Selects face down or face up without saving it again.</summary>
    private void SetFacing(bool faceUp)
    {
        _showingFacing = true;
        _faceUpRadio.Checked = faceUp;
        _faceDownRadio.Checked = !faceUp;
        _showingFacing = false;
        UpdateSummary();
    }

    private void FacingChanged(object sender, EventArgs e)
    {
        if (_showingFacing || sender is not RadioButton { Checked: true }) return;
        if (_printerCombo.SelectedItem is string printer) RememberFacing(printer, _faceUpRadio.Checked);
        UpdateSummary();
    }

    private static void RememberFacing(string printer, bool faceUp)
    {
        var settings = AppSettings.Load();
        settings.FaceUpPrinters[printer] = faceUp;
        settings.Save();
    }

    private void RememberChoices()
    {
        if (_starting) return;
        // Loaded first, so that choices saved elsewhere (such as in "JPG to PDF") are kept.
        var settings = AppSettings.Load();
        settings.Arabic = _arabicRadio.Checked;
        settings.Printer = _printerCombo.SelectedItem as string;
        settings.ArabicInterface = Strings.Arabic;
        settings.ShowLog = _showLogItem.Checked;
        settings.HelpShown = _helpShown;
        settings.LastSeenVersion = _lastSeenVersion;
        settings.Save();
    }

    // ---- Reset ----------------------------------------------------------
    private async void ResetButton_Click(object sender, EventArgs e)
    {
        string question = _flipGate != null ? Strings.ResetAtFlip
            : _queueWait != null ? Strings.ResetWhilePrinting
            : Strings.ResetQuestion;
        if (!Dialogs.Ask(this, Strings.Reset, question)) return;

        _flipGate?.TrySetCanceled();
        _queueWait?.Cancel();
        await _job;
        ResetToStartup();
    }

    // ---- Opening a file -------------------------------------------------
    private async void BrowseButton_Click(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = Strings.FileFilter, Title = Strings.ChooseFileTitle };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await OpenFileAsync(dialog.FileName);
    }

    /// <summary>A file can be dropped whenever Browse can be used.</summary>
    private bool CanDrop(DragEventArgs e) =>
        _browseButton.Enabled && e.Data.GetDataPresent(DataFormats.FileDrop);

    private void UpdateDropZone(bool dragging = false)
    {
        _dropZone.Text = dragging ? Strings.DropRelease
            : _renderer == null ? Strings.DropHint
            : Strings.DropReplace;
        _dropZone.BackColor = dragging ? Theme.AccentSoft : Theme.AccentTint;
        _dropZone.ForeColor = Theme.AccentDark;
        _dropZone.Invalidate();
    }

    private void DrawDropZoneBorder(object sender, PaintEventArgs e)
    {
        using var pen = new Pen(_dropZone.Enabled ? Theme.Accent : Theme.Border, Px(2))
        {
            DashStyle = System.Drawing.Drawing2D.DashStyle.Dash,
        };
        e.Graphics.DrawRectangle(pen, 1, 1, _dropZone.Width - 3, _dropZone.Height - 3);
    }

    private void OnFileDropped(object sender, DragEventArgs e)
    {
        UpdateDropZone();
        if (!CanDrop(e) || e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;

        // Finish the drop first, so a message box does not hold up the window the file came from.
        BeginInvoke(async () =>
        {
            Activate();
            if (files.Length == 1) await OpenFileAsync(files[0]);
            else RejectFile(Strings.OneAtATime);
        });
    }

    private void RejectFile(string reason)
    {
        Log(reason);
        Dialogs.Warn(this, Strings.CannotOpenTitle, reason);
    }

    /// <summary>Checks and opens a file. The current file stays loaded if this one is refused.</summary>
    private async Task OpenFileAsync(string path)
    {
        bool word = WordConverter.Handles(path);
        string problem = word ? WordConverter.Check(path) : PdfPageRenderer.CheckIsPdf(path);
        if (problem != null)
        {
            RejectFile(problem);
            return;
        }

        // Word takes a few seconds; nothing else may start on the old file meanwhile.
        SetRunning(true);
        try
        {
            SetStep(word ? Strings.ConvertingWord : Strings.ReadingPdf);
            if (word)
            {
                Log(Strings.ConvertingWord);
                _progress.Style = ProgressBarStyle.Marquee;
            }

            DateTime modified = File.GetLastWriteTimeUtc(path);
            byte[] converted = word ? await WordConverter.ToPdfAsync(path) : null;
            var renderer = word
                ? await PdfPageRenderer.OpenAsync(converted)
                : await PdfPageRenderer.OpenAsync(path);
            _wordPdf = converted;
            _fileModified = modified;
            _renderer?.Dispose();
            _renderer = renderer;
            _filePath = path;

            _fileBox.Text = _filePath;
            _pagesUpDown.Maximum = Math.Max(1, _renderer.PageCount);
            _pagesUpDown.Value = _renderer.PageCount;
            UpdateDropZone();
            _pageCountLabel.Text = Strings.PagesDetected(_renderer.PageCount);

            Log(Strings.DetectedLog(_renderer.PageCount, Path.GetFileName(_filePath)));
            SetStep(Strings.ReadyToStart);
            UpdateSummary();
        }
        catch (Exception ex)
        {
            Log(Strings.CouldNotOpenBecause(ex.Message));
            SetStep(Strings.CouldNotOpenBecause(ex.Message));
        }
        finally
        {
            _progress.Style = ProgressBarStyle.Blocks;
            SetRunning(false);
        }
    }

    // ---- Editing the document -------------------------------------------
    private async void DeletePages()
    {
        if (!HasFile()) return;
        using var form = new DeletePagesForm(_renderer) { Icon = Icon };
        await EditAsync(form, () =>
        {
            var pages = form.Pages;
            return (pdf => PdfEditor.DeletePages(pdf, pages), Strings.DeletedLog(PdfEditor.FormatPages(pages)), Strings.TagDeleted);
        });
    }

    private async void AddPageNumbers()
    {
        if (!HasFile()) return;
        using var form = new PageNumbersForm(_renderer) { Icon = Icon };
        await EditAsync(form, () =>
        {
            var options = form.Options;
            return (pdf => PdfEditor.AddPageNumbers(pdf, options), Strings.NumberedLog(options.FromPage, options.ToPage), Strings.TagNumbered);
        });
    }

    private async void ChangeColors()
    {
        if (!HasFile()) return;
        using var form = new ColorsForm(_renderer) { Icon = Icon };
        await EditAsync(form, () =>
        {
            var options = form.Options;
            return (pdf => PdfEditor.ConvertColors(pdf, options), Strings.ColorsLog(Strings.ColorModeName(options.Mode)), Strings.TagColors(options.Mode));
        });
    }

    private bool HasFile()
    {
        if (_renderer != null) return true;
        Dialogs.Warn(this, Strings.NoFileTitle, Strings.ChooseFirst);
        return false;
    }

    /// <summary>
    /// Shows an editing window, saves the changed copy under a new name and opens it, ready to print.
    /// Cancelling the save returns to the editing window with the choices kept.
    /// </summary>
    private async Task EditAsync(Form form, Func<(Func<byte[], byte[]> Change, string Done, string Tag)> choice)
    {
        string output;
        Func<byte[], byte[]> change;
        string done;
        do
        {
            if (form.ShowDialog(this) != DialogResult.OK) return;
            string tag;
            (change, done, tag) = choice();
            output = ChooseOutput(Path.Combine(Path.GetDirectoryName(_filePath),
                Strings.EditedName(Path.GetFileNameWithoutExtension(_filePath), tag)));
        }
        while (output == null);

        await SaveAndOpenAsync(output, done, async () =>
        {
            // The page numbers chosen belong to the file as it was opened.
            if (_wordPdf == null && File.GetLastWriteTimeUtc(_filePath) != _fileModified)
                throw new IOException(Strings.ChangedSinceOpened);

            byte[] source = _wordPdf ?? await File.ReadAllBytesAsync(_filePath);
            return await Task.Run(() => change(source));
        });
    }

    /// <summary>
    /// "JPG to PDF": pictures are chosen, laid out and saved as a new PDF, which is then opened, ready to
    /// print. No open file is needed. Cancelling the save returns to the window with the pictures kept.
    /// </summary>
    private async void ImagesToPdf()
    {
        using var dialog = new OpenFileDialog { Filter = Strings.ImageFilter, Title = Strings.ChooseImagesTitle, Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        using var form = new ImagesToPdfForm(dialog.FileNames) { Icon = Icon };
        string output;
        do
        {
            if (form.ShowDialog(this) != DialogResult.OK) return;
            output = ChooseOutput(Path.ChangeExtension(form.Paths[0], ".pdf"));
        }
        while (output == null);

        var paths = form.Paths;
        var options = form.Options;
        await SaveAndOpenAsync(output, Strings.ImagesLog(paths.Count), () => Task.Run(() => PdfEditor.ImagesToPdf(paths, options)));
    }

    /// <summary>Makes the new PDF, writes it and opens it. A failure is reported, and the current file stays loaded.</summary>
    private async Task SaveAndOpenAsync(string output, string done, Func<Task<byte[]>> make)
    {
        bool saved = false;
        SetRunning(true);
        try
        {
            SetStep(Strings.SavingPdf);
            byte[] pdf = await make();
            await Task.Run(() => File.WriteAllBytes(output, pdf));
            Log(done);
            Log(Strings.SavedAs(output));
            saved = true;
        }
        catch (Exception ex)
        {
            Log(Strings.CouldNotSave(ex.Message));
            SetStep(Strings.CouldNotSave(ex.Message));
            Dialogs.Warn(this, Strings.CouldNotSaveTitle, Strings.CouldNotSave(ex.Message));
        }
        finally
        {
            SetRunning(false);
        }

        if (saved) await OpenFileAsync(output);
    }

    /// <summary>Where to save the new PDF, or null if cancelled. The opened file is not replaced.</summary>
    private string ChooseOutput(string suggested)
    {
        while (true)
        {
            using var dialog = new SaveFileDialog
            {
                Title = Strings.SaveTitle,
                Filter = Strings.PdfFilter,
                DefaultExt = "pdf",
                InitialDirectory = Path.GetDirectoryName(suggested),
                FileName = Path.GetFileName(suggested),
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return null;
            if (_filePath.Length == 0 ||
                !string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(_filePath), StringComparison.OrdinalIgnoreCase))
                return dialog.FileName;
            Dialogs.Warn(this, Strings.SaveTitle, Strings.KeepOriginal);
        }
    }

    // ---- Preview and start ----------------------------------------------
    private void ShowPreview()
    {
        if (!ValidateReady()) return;

        var plan = DuplexPlan.Build((int)_pagesUpDown.Value, _faceUpRadio.Checked);
        try
        {
            using var preview = new PreviewForm(_renderer, plan, (PaperSize)_paperCombo.SelectedItem);
            preview.Icon = Icon;
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Log(Strings.CouldNotPreview(ex.Message));
            SetStep(Strings.CouldNotPreview(ex.Message));
        }
    }

    private async void StartButton_Click(object sender, EventArgs e)
    {
        if (!ValidateReady()) return;

        int total = (int)_pagesUpDown.Value;
        bool faceUp = _faceUpRadio.Checked;
        var plan = DuplexPlan.Build(total, faceUp);

        string message = Strings.ConfirmJob(total, Path.GetFileName(_filePath), (string)_printerCombo.SelectedItem,
            Describe(plan.FrontPass), Describe(plan.BackPass));
        if (!Dialogs.Ask(this, Strings.ConfirmTitle, message, defaultYes: true))
            return;

        JobState state = JobState.Load();
        bool resumable = state != null && !state.IsComplete &&
                         state.FilePath == _filePath && state.TotalPages == total &&
                         !state.ArabicOrder && state.FaceUp == faceUp;

        // Pages may have moved, so the backs would not belong to the fronts already printed.
        if (resumable && state.FileModified != null && state.FileModified != _fileModified)
        {
            if (!Dialogs.Ask(this, Strings.ResumeTitle, Strings.FileChanged)) return;
            resumable = false;
        }

        if (resumable)
        {
            bool? answer = Dialogs.AskOrCancel(this, Strings.ResumeTitle,
                Strings.ResumeQuestion(state.FrontPassDone, state.BackPassDone));
            if (answer == null) return;
            resumable = answer.Value;
        }

        if (!resumable)
        {
            state = new JobState { FilePath = _filePath, FileModified = _fileModified, TotalPages = total, FaceUp = faceUp };
        }

        _job = RunJobAsync(state, plan);
        await _job;
    }

    private bool ValidateReady()
    {
        if (_renderer == null)
        {
            Dialogs.Warn(this, Strings.NothingTitle, Strings.ChooseFirst);
            return false;
        }
        if (_printerCombo.SelectedItem == null || _paperCombo.SelectedItem == null)
        {
            Dialogs.Warn(this, Strings.SettingsTitle, Strings.SelectPrinter);
            return false;
        }
        return true;
    }

    // ---- The job --------------------------------------------------------
    private async Task RunJobAsync(JobState state, DuplexPlan plan)
    {
        StopWatching();   // of an earlier job
        SetRunning(true);

        string printer = (string)_printerCombo.SelectedItem;
        var paper = (PaperSize)_paperCombo.SelectedItem;
        // The last pass this run sent to the printer, whose end is still to be reported.
        string sent = null;

        try
        {
            Log(Strings.JobStarted(state.TotalPages, printer, paper.PaperName, state.FaceUp));

            if (!state.FrontPassDone)
            {
                Log(Strings.FrontPassStart(Describe(plan.FrontPass)));
                string document = PrintPass(plan.FrontPass, Strings.FrontPass, printer, paper);
                state.FrontPassDone = true;
                state.Save();
                if (!await FollowQueueAsync(printer, document, Strings.FrontPass))
                {
                    state.FrontPassDone = false;
                    JobState.Clear();
                    throw new OperationCanceledException();
                }
                if (document != null) sent = Strings.FrontPass;
            }

            if (!state.BackPassDone)
            {
                if (plan.BackPass.Count > 0)
                {
                    int sheets = plan.FrontPass.Count;
                    if (sent != null) WatchPrinter(printer, sent, () => SetStep(Strings.PrinterDoneFlip(sheets)));
                    try
                    {
                        await WaitForFlipAsync(Strings.FlipInstruction(sheets));
                    }
                    finally
                    {
                        StopWatching();
                    }
                }

                Log(Strings.BackPassStart(Describe(plan.BackPass)));
                string document = PrintPass(plan.BackPass, Strings.BackPass, printer, paper);
                state.BackPassDone = true;
                state.Save();
                if (!await FollowQueueAsync(printer, document, Strings.BackPass))
                {
                    state.BackPassDone = false;
                    state.Save();
                    throw new OperationCanceledException();
                }
                if (document != null) sent = Strings.BackPass;
            }

            JobState.Clear();
            SetStep(plan.FaceUp ? Strings.FinishedFaceUp : Strings.Finished);
            Log(Strings.JobComplete);
            if (sent != null)
            {
                WatchPrinter(printer, sent, () =>
                {
                    // Leave the status alone if something else has been done since.
                    if (_stepLabel.Text == Strings.Finished) SetStep(Strings.PrinterDone);
                });
            }
        }
        catch (OperationCanceledException)
        {
            string message = Strings.Cancelled(state.FrontPassDone);
            SetStep(message);
            Log(message);
        }
        catch (Exception ex)
        {
            SetStep(Strings.Error(ex.Message));
            Log(Strings.Error(ex.Message));
        }
        finally
        {
            SetRunning(false);
        }
    }

    /// <summary>
    /// Prints one pass. Pages are rendered one at a time as the printer accepts them.
    /// Returns the name of the job in the print queue, or null if there was nothing to print.
    /// </summary>
    private string PrintPass(IReadOnlyList<int> pages, string passName, string printer, PaperSize paper)
    {
        if (pages.Count == 0)
        {
            Log(Strings.NoPages(passName));
            return null;
        }

        int index = 0;
        _progress.Maximum = pages.Count;
        _progress.Value = 0;

        using var doc = new PrintDocument();
        // The suffix tells this job apart from earlier ones still in the queue.
        doc.DocumentName = $"Manual duplex - {passName} - {Guid.NewGuid().ToString("N")[..6]}";
        doc.PrinterSettings.PrinterName = printer;
        doc.PrinterSettings.Copies = 1;              // one copy, whatever the printer's default is
        doc.PrinterSettings.Duplex = Duplex.Simplex; // this app handles the two sides itself
        doc.DefaultPageSettings.PaperSize = paper;

        doc.PrintPage += (_, e) =>
        {
            int pageNumber = pages[index];
            SetStep(Strings.PrintingSide(passName, pageNumber, index + 1, pages.Count));

            if (pageNumber == DuplexPlan.Blank)
            {
                // Draw something invisible so the driver still feeds the sheet.
                e.Graphics.FillRectangle(Brushes.White, 0, 0, 1, 1);
            }
            else
            {
                using Bitmap bitmap = _renderer.RenderPage(pageNumber, PrintDpi);
                // Printer units are hundredths of an inch, measured from the printable area.
                var size = new SizeF(bitmap.Width * 100f / PrintDpi, bitmap.Height * 100f / PrintDpi);
                RectangleF place = PageLayout.Place(size, e.PageBounds.Size);
                place.Offset(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
                e.Graphics.DrawImage(bitmap, place);
            }

            index++;
            _progress.Value = index;
            e.HasMorePages = index < pages.Count;
        };

        doc.Print();

        // Cancel on the Windows "Printing" box ends Print() early without an error.
        if (index < pages.Count) throw new OperationCanceledException();
        Log(Strings.SentToQueue(passName, pages.Count));
        return doc.DocumentName;
    }

    /// <summary>
    /// Shows what the print queue reports for a pass until the job leaves it.
    /// Returns false if the job was deleted from the queue. A job deleted while stuck vanishes
    /// at once, just like a finished one, so after a problem you are asked which it was.
    /// If the queue cannot be read, the job is taken as sent.
    /// Reset ends the wait with OperationCanceledException.
    /// </summary>
    private async Task<bool> FollowQueueAsync(string printer, string document, string passName)
    {
        if (document == null) return true;

        using var cancel = new CancellationTokenSource();
        _queueWait = cancel;
        _resetButton.Enabled = true;
        try
        {
            string lastStatus = null;
            bool troubled = false;   // whether the job had a problem when last seen
            int failures = 0;
            while (true)
            {
                QueueJob job;
                try
                {
                    job = await Task.Run(() => PrintQueue.Find(printer, document));
                    failures = 0;
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    if (++failures >= 3)
                    {
                        Log(Strings.CannotReadQueue(passName, ex.Message));
                        return true;
                    }
                    await Task.Delay(1000, cancel.Token);
                    continue;
                }
                cancel.Token.ThrowIfCancellationRequested();

                if (job == null && troubled)
                {
                    bool printed = Dialogs.Ask(this, Strings.CheckPrinterTitle, Strings.DidItPrint(passName, lastStatus));
                    Log(Strings.YouAnswered(passName, printed));
                    return printed;
                }
                if (job == null || job.State == QueueState.Done)
                {
                    Log(Strings.LeftQueue(passName));
                    return true;
                }
                if (job.State == QueueState.Cancelled)
                {
                    Log(Strings.DeletedFromQueue(passName));
                    return false;
                }

                troubled = job.HasProblem;
                ShowQueueProgress(job, passName);
                if (job.Status != lastStatus)
                {
                    lastStatus = job.Status;
                    Log(Strings.QueueReports(passName, job.Status));
                }
                await Task.Delay(500, cancel.Token);
            }
        }
        finally
        {
            _queueWait = null;
            _resetButton.Enabled = false;
            _progress.Style = ProgressBarStyle.Blocks;
        }
    }

    private void ShowQueueProgress(QueueJob job, string passName)
    {
        // Many drivers never report a page count, so only show one that has started moving.
        bool counted = job.PagesPrinted > 0 && job.TotalPages > 0;
        if (counted)
        {
            int printed = Math.Min(job.PagesPrinted, job.TotalPages);
            _progress.Style = ProgressBarStyle.Blocks;
            _progress.Maximum = job.TotalPages;
            _progress.Value = printed;
            SetStep(Strings.PagesReported(passName, job.Status, printed, job.TotalPages));
        }
        else
        {
            _progress.Style = ProgressBarStyle.Marquee;
            SetStep(Strings.WaitingForPrinter(passName, job.Status));
        }
    }

    // ---- The printer's own status ----------------------------------------
    // Only ever extra information: some printers go on saying they are busy long after the last
    // sheet, so nothing waits for it.
    private void WatchPrinter(string printer, string passName, Action whenIdle)
    {
        StopWatching();
        _watch = new CancellationTokenSource();
        _ = WatchPrinterAsync(printer, passName, whenIdle, _watch.Token);
    }

    private void StopWatching()
    {
        _watch?.Cancel();
        _watch = null;
    }

    /// <summary>
    /// Logs what the printer says until it says it is idle, then calls <paramref name="whenIdle"/>.
    /// Gives up after about 15 minutes, or if the printer reports nothing.
    /// </summary>
    private async Task WatchPrinterAsync(string printer, string passName, Action whenIdle, CancellationToken cancel)
    {
        bool reported = false;   // whether the printer has ever answered
        int silent = 0, idle = 0;
        string lastState = null;
        for (int i = 0; i < 450; i++)
        {
            string state = await Task.Run(() => PrintQueue.ReadPrinterState(printer));
            if (cancel.IsCancellationRequested) return;

            if (state == null)
            {
                // It can miss a few answers while busy receiving data.
                idle = 0;
                if (++silent >= (reported ? 30 : 3))
                {
                    Log(Strings.PrinterDoesNotReport(passName));
                    return;
                }
            }
            else
            {
                reported = true;
                silent = 0;
                if (!PrintQueue.IsIdle(state))
                {
                    idle = 0;
                    if (state != lastState) Log(Strings.PrinterReports(passName, state));
                    lastState = state;
                }
                else if (++idle >= 3)   // asked three times, in case it has not started on the pages yet
                {
                    Log(Strings.PassFinished(passName));
                    whenIdle();
                    return;
                }
            }

            // Cancelling ends the delay without an exception.
            await Task.WhenAny(Task.Delay(2000, cancel));
            if (cancel.IsCancellationRequested) return;
        }
    }

    private async Task WaitForFlipAsync(string message)
    {
        SetStep(message);
        Log(Strings.WaitingForFlip);
        _flipGate = new TaskCompletionSource<bool>();
        _continueButton.Enabled = true;
        _resetButton.Enabled = true;
        try
        {
            await _flipGate.Task;
            Log(Strings.FlipConfirmed);
        }
        finally
        {
            _continueButton.Enabled = false;
            _resetButton.Enabled = false;
            _flipGate = null;
        }
    }

    // ---- UI helpers -----------------------------------------------------
    private void SetRunning(bool running)
    {
        _interfaceMenu.Enabled = !running;
        _updateItem.Enabled = !running;
        _startButton.Enabled = !running;
        _previewButton.Enabled = !running;
        _pdfMenu.Enabled = !running;
        _browseButton.Enabled = !running;
        _dropZone.Enabled = !running;
        _printerCombo.Enabled = !running;
        _paperCombo.Enabled = !running;
        _pagesUpDown.Enabled = !running;
        _englishRadio.Enabled = !running;
        _arabicRadio.Enabled = !running;
        _faceDownRadio.Enabled = !running;
        _faceUpRadio.Enabled = !running;
        _facingAskButton.Enabled = !running;
        _resetButton.Enabled = !running;
        _continueButton.Enabled = false;
        if (!running) _progress.Value = 0;
    }

    private void SetStep(string text)
    {
        _stepLabel.Text = text;
    }

    private void Log(string message)
    {
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void UpdateSummary()
    {
        string printer = _printerCombo.SelectedItem as string ?? Strings.None;
        string paper = (_paperCombo.SelectedItem as PaperSize)?.PaperName ?? Strings.None;
        int total = (int)_pagesUpDown.Value;
        var plan = DuplexPlan.Build(total, _faceUpRadio.Checked);

        _summaryLabel.Text = Strings.Summary(printer, paper, _faceUpRadio.Checked, total,
            Describe(plan.FrontPass), Describe(plan.BackPass));
    }

    private static string Describe(IReadOnlyList<int> pages)
    {
        if (pages.Count == 0) return Strings.None;
        const int max = 12;
        string head = string.Join(Strings.ListSeparator, pages.Take(max).Select(p => p == DuplexPlan.Blank ? Strings.Blank : p.ToString()));
        if (pages.Count > max) head += Strings.ListSeparator + "...";
        return $"{head} {Strings.PageTotal(pages.Count)}";
    }
}
