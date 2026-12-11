using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Main window. Walks through: choose PDF -> confirm page count and settings -> preview ->
/// print odd pages -> you flip the stack -> print even pages.
/// Reset returns the window to how it was at startup.
/// </summary>
public sealed class MainForm : Form
{
    private const int PrintDpi = 200;

    // ---- Controls -------------------------------------------------------
    // A path reads left to right in either interface language.
    private readonly TextBox _fileBox = new() { ReadOnly = true, Dock = DockStyle.Fill, RightToLeft = RightToLeft.No };
    // Each language is listed under its own name, so it can be found from the other one.
    private readonly ComboBox _interfaceCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Items = { "English", "العربية" } };
    private readonly List<(Label Label, Func<string> Text)> _rowLabels = new();
    private readonly Button _browseButton = new() { AutoSize = true };
    private readonly Label _dropZone = new() { Dock = DockStyle.Fill, Height = 56, TextAlign = ContentAlignment.MiddleCenter };

    private readonly RadioButton _englishRadio = new() { AutoSize = true };
    private readonly RadioButton _arabicRadio = new() { AutoSize = true };
    private readonly CheckBox _reverseCheck = new() { AutoSize = true };

    private readonly ComboBox _printerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _paperCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DisplayMember = "PaperName" };
    private readonly NumericUpDown _copiesUpDown = new() { Minimum = 1, Maximum = 99, Value = 1, Width = 80 };

    private readonly NumericUpDown _pagesUpDown = new() { Minimum = 1, Maximum = 1, Value = 1, Width = 90 };
    private readonly Label _pageCountLabel = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };

    private readonly Label _summaryLabel = new() { AutoSize = true, MaximumSize = new Size(700, 0) };

    private readonly Button _startButton = new() { AutoSize = true };
    private readonly Button _previewButton = new() { AutoSize = true };
    private readonly Button _continueButton = new() { AutoSize = true, Enabled = false };
    private readonly Button _resetButton = new() { AutoSize = true };

    private readonly Label _stepLabel = new() { AutoSize = true, MaximumSize = new Size(700, 0), Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold) };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Height = 22 };

    private readonly TextBox _log = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
    };

    private readonly Font _englishLogFont = new("Consolas", 9f);
    private readonly Font _arabicLogFont = new("Segoe UI", 9f);   // Consolas has no Arabic letters

    // ---- State ----------------------------------------------------------
    private PdfPageRenderer _renderer;
    private string _pdfPath = "";
    private TaskCompletionSource<bool> _flipGate;   // set only while waiting for the flip
    private CancellationTokenSource _queueWait;     // set only while following a pass in the print queue
    private Task _job = Task.CompletedTask;
    private bool _starting;                          // true while startup values are being applied

    public MainForm()
    {
        using (var iconStream = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
            Icon = new Icon(iconStream);
        MinimumSize = new Size(760, 640);
        Size = new Size(860, 760);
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
        var settings = AppSettings.Load();
        Strings.Arabic = settings.ArabicInterface;
        _interfaceCombo.SelectedIndex = settings.ArabicInterface ? 1 : 0;

        _renderer?.Dispose();
        _renderer = null;
        _pdfPath = "";
        _fileBox.Clear();

        _arabicRadio.Checked = settings.Arabic;
        _englishRadio.Checked = !settings.Arabic;
        _reverseCheck.Checked = settings.Arabic;
        LoadPrinters(settings.Printer);

        _copiesUpDown.Value = 1;
        _pagesUpDown.Value = 1;
        _pagesUpDown.Maximum = 1;
        _progress.Value = 0;
        _log.Clear();
        ApplyInterfaceLanguage();
        Log(Strings.Welcome);

        _starting = false;
    }

    /// <summary>Puts every text and the window direction in the interface language.</summary>
    private void ApplyInterfaceLanguage()
    {
        bool arabic = Strings.Arabic;
        var paper = _paperCombo.SelectedItem;

        SuspendLayout();
        RightToLeft = arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = arabic;
        _progress.RightToLeftLayout = arabic;
        _log.Font = arabic ? _arabicLogFont : _englishLogFont;

        Text = Strings.AppTitle;
        foreach (var (label, text) in _rowLabels) label.Text = text();
        _browseButton.Text = Strings.Browse;
        _englishRadio.Text = Strings.English;
        _arabicRadio.Text = Strings.ArabicDocument;
        _reverseCheck.Text = Strings.ReverseOrder;
        _previewButton.Text = Strings.Preview;
        _startButton.Text = Strings.StartJob;
        _continueButton.Text = Strings.Continue;
        _resetButton.Text = Strings.Reset;
        _pageCountLabel.Text = _renderer == null ? Strings.OpenPdfFirst : Strings.PagesDetected(_renderer.PageCount);
        SetStep(_renderer == null ? Strings.Idle : Strings.ReadyToStart);
        UpdateDropZone();
        ResumeLayout(true);

        if (paper != null) _paperCombo.SelectedItem = paper;
        UpdateSummary();
    }

    // ---- Layout ---------------------------------------------------------
    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12),
            AutoSize = false,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var filePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filePanel.Controls.Add(_fileBox, 0, 0);
        filePanel.Controls.Add(_browseButton, 1, 0);

        var languagePanel = Flow(_englishRadio, _arabicRadio);
        var pagesPanel = Flow(_pagesUpDown, _pageCountLabel);
        var actionsPanel = Flow(_previewButton, _startButton, _continueButton, _resetButton);

        AddRow(root, () => Strings.InterfaceLabel, _interfaceCombo);
        AddRow(root, () => Strings.PdfFileLabel, filePanel);
        AddRow(root, () => "", _dropZone);
        AddRow(root, () => Strings.DocumentLanguageLabel, languagePanel);
        AddRow(root, () => Strings.PageOrderLabel, _reverseCheck);
        AddRow(root, () => Strings.PrinterLabel, _printerCombo);
        AddRow(root, () => Strings.PaperSizeLabel, _paperCombo);
        AddRow(root, () => Strings.CopiesLabel, _copiesUpDown);
        AddRow(root, () => Strings.PagesLabel, pagesPanel);
        AddRow(root, () => Strings.SettingsLabel, _summaryLabel);
        AddRow(root, () => Strings.ActionsLabel, actionsPanel);
        AddRow(root, () => Strings.StatusLabel, _stepLabel);
        AddRow(root, () => Strings.ProgressLabel, _progress);

        // Log fills the remaining height on the last row.
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowCount++;
        root.Controls.Add(_log, 0, root.RowCount - 1);
        root.SetColumnSpan(_log, 2);

        Controls.Add(root);
    }

    private static FlowLayoutPanel Flow(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        panel.Controls.AddRange(controls);
        return panel;
    }

    private void AddRow(TableLayoutPanel table, Func<string> text, Control content)
    {
        var label = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) };
        _rowLabels.Add((label, text));
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(label, 0, table.RowCount - 1);
        table.Controls.Add(content, 1, table.RowCount - 1);
    }

    private void WireEvents()
    {
        _interfaceCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_starting) return;
            Strings.Arabic = _interfaceCombo.SelectedIndex == 1;
            ApplyInterfaceLanguage();
            RememberChoices();
        };
        _browseButton.Click += BrowseButton_Click;
        DragEnter += (_, e) =>
        {
            e.Effect = CanDrop(e) ? DragDropEffects.Copy : DragDropEffects.None;
            UpdateDropZone(dragging: e.Effect == DragDropEffects.Copy);
        };
        DragLeave += (_, _) => UpdateDropZone();
        DragDrop += OnFileDropped;
        _dropZone.Paint += DrawDropZoneBorder;
        _dropZone.SizeChanged += (_, _) => _dropZone.Invalidate();
        _englishRadio.CheckedChanged += (_, _) => { if (_englishRadio.Checked) _reverseCheck.Checked = false; UpdateSummary(); };
        _arabicRadio.CheckedChanged += (_, _) => { if (_arabicRadio.Checked) _reverseCheck.Checked = true; UpdateSummary(); RememberChoices(); };
        _reverseCheck.CheckedChanged += (_, _) => UpdateSummary();
        _printerCombo.SelectedIndexChanged += (_, _) => { LoadPaperSizes(); UpdateSummary(); RememberChoices(); };
        _paperCombo.SelectedIndexChanged += (_, _) => UpdateSummary();
        _copiesUpDown.ValueChanged += (_, _) => UpdateSummary();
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

    private void RememberChoices()
    {
        if (_starting) return;
        new AppSettings
        {
            Arabic = _arabicRadio.Checked,
            Printer = _printerCombo.SelectedItem as string,
            ArabicInterface = Strings.Arabic,
        }.Save();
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

    // ---- Opening a PDF --------------------------------------------------
    private async void BrowseButton_Click(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = Strings.FileFilter, Title = Strings.ChooseFileTitle };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await OpenPdfAsync(dialog.FileName);
    }

    /// <summary>A file can be dropped whenever Browse can be used.</summary>
    private bool CanDrop(DragEventArgs e) =>
        _browseButton.Enabled && e.Data.GetDataPresent(DataFormats.FileDrop);

    private void UpdateDropZone(bool dragging = false)
    {
        _dropZone.Text = dragging ? Strings.DropRelease
            : _renderer == null ? Strings.DropHint
            : Strings.DropReplace;
        _dropZone.BackColor = dragging ? Color.FromArgb(214, 232, 255) : SystemColors.ControlLightLight;
        _dropZone.Invalidate();
    }

    private void DrawDropZoneBorder(object sender, PaintEventArgs e)
    {
        using var pen = new Pen(_dropZone.Enabled ? SystemColors.Highlight : SystemColors.ControlDark, 2)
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
            if (files.Length == 1) await OpenPdfAsync(files[0]);
            else RejectFile(Strings.OneAtATime);
        });
    }

    private void RejectFile(string reason)
    {
        Log(reason);
        Dialogs.Warn(this, Strings.CannotOpenTitle, reason);
    }

    /// <summary>Checks and opens a file. The current file stays loaded if this one is refused.</summary>
    private async Task OpenPdfAsync(string path)
    {
        string problem = PdfPageRenderer.CheckIsPdf(path);
        if (problem != null)
        {
            RejectFile(problem);
            return;
        }

        try
        {
            SetStep(Strings.ReadingPdf);
            var renderer = await PdfPageRenderer.OpenAsync(path);
            _renderer?.Dispose();
            _renderer = renderer;
            _pdfPath = path;

            _fileBox.Text = _pdfPath;
            _pagesUpDown.Maximum = Math.Max(1, _renderer.PageCount);
            _pagesUpDown.Value = _renderer.PageCount;
            UpdateDropZone();
            _pageCountLabel.Text = Strings.PagesDetected(_renderer.PageCount);

            Log(Strings.DetectedLog(_renderer.PageCount, Path.GetFileName(_pdfPath)));
            SetStep(Strings.ReadyToStart);
            UpdateSummary();
        }
        catch (Exception ex)
        {
            Log(Strings.CouldNotOpenBecause(ex.Message));
            SetStep(Strings.CouldNotOpen);
        }
    }

    // ---- Preview and start ----------------------------------------------
    private void ShowPreview()
    {
        if (!ValidateReady()) return;

        var plan = DuplexPlan.Build((int)_pagesUpDown.Value, _reverseCheck.Checked);
        try
        {
            using var preview = new PreviewForm(_renderer, plan, (PaperSize)_paperCombo.SelectedItem);
            preview.Icon = Icon;
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Log(Strings.CouldNotPreview(ex.Message));
        }
    }

    private async void StartButton_Click(object sender, EventArgs e)
    {
        if (!ValidateReady()) return;

        int total = (int)_pagesUpDown.Value;
        bool reverse = _reverseCheck.Checked;
        var plan = DuplexPlan.Build(total, reverse);

        string message = Strings.ConfirmJob(total, Path.GetFileName(_pdfPath), (string)_printerCombo.SelectedItem,
            Describe(plan.FrontPass), Describe(plan.BackPass));
        if (!Dialogs.Ask(this, Strings.ConfirmTitle, message, defaultYes: true))
            return;

        JobState state = JobState.Load();
        bool resumable = state != null && !state.IsComplete &&
                         state.FilePath == _pdfPath && state.TotalPages == total && state.ArabicOrder == reverse;

        if (resumable)
        {
            bool? answer = Dialogs.AskOrCancel(this, Strings.ResumeTitle,
                Strings.ResumeQuestion(state.FrontPassDone, state.BackPassDone));
            if (answer == null) return;
            resumable = answer.Value;
        }

        if (!resumable)
        {
            state = new JobState { FilePath = _pdfPath, TotalPages = total, ArabicOrder = reverse };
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
        SetRunning(true);

        string printer = (string)_printerCombo.SelectedItem;
        var paper = (PaperSize)_paperCombo.SelectedItem;
        int copies = (int)_copiesUpDown.Value;

        try
        {
            Log(Strings.JobStarted(state.TotalPages, printer, paper.PaperName, copies, state.ArabicOrder));

            if (!state.FrontPassDone)
            {
                Log(Strings.FrontPassStart(Describe(plan.FrontPass)));
                string document = PrintPass(plan.FrontPass, Strings.FrontPass, copies, printer, paper);
                state.FrontPassDone = true;
                state.Save();
                if (!await FollowQueueAsync(printer, document, Strings.FrontPass))
                {
                    state.FrontPassDone = false;
                    JobState.Clear();
                    throw new OperationCanceledException();
                }
                Log(Strings.FrontPassFinished);
            }

            if (!state.BackPassDone)
            {
                if (plan.BackPass.Count > 0)
                {
                    await WaitForFlipAsync(Strings.FlipInstruction(plan.FrontPass.Count * copies));
                }

                Log(Strings.BackPassStart(Describe(plan.BackPass)));
                string document = PrintPass(plan.BackPass, Strings.BackPass, copies, printer, paper);
                state.BackPassDone = true;
                state.Save();
                if (!await FollowQueueAsync(printer, document, Strings.BackPass))
                {
                    state.BackPassDone = false;
                    state.Save();
                    throw new OperationCanceledException();
                }
                Log(Strings.BackPassFinished);
            }

            JobState.Clear();
            SetStep(Strings.Finished);
            Log(Strings.JobComplete);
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
    private string PrintPass(IReadOnlyList<int> pages, string passName, int copies, string printer, PaperSize paper)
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
        doc.PrinterSettings.Copies = (short)copies;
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
        _interfaceCombo.Enabled = !running;
        _startButton.Enabled = !running;
        _previewButton.Enabled = !running;
        _browseButton.Enabled = !running;
        _dropZone.Enabled = !running;
        _printerCombo.Enabled = !running;
        _paperCombo.Enabled = !running;
        _copiesUpDown.Enabled = !running;
        _pagesUpDown.Enabled = !running;
        _englishRadio.Enabled = !running;
        _arabicRadio.Enabled = !running;
        _reverseCheck.Enabled = !running;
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
        var plan = DuplexPlan.Build(total, _reverseCheck.Checked);

        _summaryLabel.Text = Strings.Summary(printer, paper, (int)_copiesUpDown.Value, _reverseCheck.Checked, total,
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
