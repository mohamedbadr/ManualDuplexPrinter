using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Main window. Walks through: choose PDF -> confirm page count and settings -> preview ->
/// print odd pages -> you flip the stack -> print even pages in reverse.
/// Pause, Stop and resume are available at any time.
/// </summary>
public sealed class MainForm : Form
{
    private const int PrintDpi = 200;

    // ---- Controls -------------------------------------------------------
    private readonly TextBox _fileBox = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly Button _browseButton = new() { Text = "Browse...", AutoSize = true };

    private readonly RadioButton _englishRadio = new() { Text = "English", Checked = true, AutoSize = true };
    private readonly RadioButton _arabicRadio = new() { Text = "Arabic (right-to-left)", AutoSize = true };
    private readonly CheckBox _reverseCheck = new() { Text = "Reverse page order (Arabic default; check with Preview)", AutoSize = true };

    private readonly ComboBox _printerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _paperCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DisplayMember = "PaperName" };
    private readonly NumericUpDown _copiesUpDown = new() { Minimum = 1, Maximum = 99, Value = 1, Width = 80 };

    private readonly NumericUpDown _pagesUpDown = new() { Minimum = 1, Maximum = 1, Value = 1, Width = 90 };
    private readonly Label _pageCountLabel = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0), Text = "(open a PDF first)" };

    private readonly Label _summaryLabel = new() { AutoSize = true, MaximumSize = new Size(700, 0) };

    private readonly Button _startButton = new() { Text = "Start job", AutoSize = true };
    private readonly Button _previewButton = new() { Text = "Preview", AutoSize = true };
    private readonly Button _pauseButton = new() { Text = "Pause", AutoSize = true, Enabled = false };
    private readonly Button _continueButton = new() { Text = "Continue (stack flipped)", AutoSize = true, Enabled = false };
    private readonly Button _stopButton = new() { Text = "Stop", AutoSize = true, Enabled = false };

    private readonly Label _stepLabel = new() { AutoSize = true, Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold), Text = "Idle" };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Height = 22 };

    private readonly TextBox _log = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 9f),
    };

    // ---- State ----------------------------------------------------------
    private PdfPageRenderer _renderer;
    private string _pdfPath = "";
    private CancellationTokenSource _cts;
    private volatile bool _paused;
    private TaskCompletionSource<bool> _flipGate;

    public MainForm()
    {
        Text = "Manual Duplex Printer";
        MinimumSize = new Size(760, 640);
        Size = new Size(860, 760);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();
        LoadPrinters();
        UpdateSummary();
        Log("Ready. Choose a PDF to begin. The printer's own duplex option is not used; pages are split by this app.");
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
        var actionsPanel = Flow(_previewButton, _startButton, _pauseButton, _continueButton, _stopButton);

        AddRow(root, "PDF file:", filePanel);
        AddRow(root, "Language:", languagePanel);
        AddRow(root, "Page order:", _reverseCheck);
        AddRow(root, "Printer:", _printerCombo);
        AddRow(root, "Paper size:", _paperCombo);
        AddRow(root, "Copies per side:", _copiesUpDown);
        AddRow(root, "Pages to print:", pagesPanel);
        AddRow(root, "Current settings:", _summaryLabel);
        AddRow(root, "Actions:", actionsPanel);
        AddRow(root, "Status:", _stepLabel);
        AddRow(root, "Progress:", _progress);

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

    private static void AddRow(TableLayoutPanel table, string label, Control content)
    {
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) }, 0, table.RowCount - 1);
        table.Controls.Add(content, 1, table.RowCount - 1);
    }

    private void WireEvents()
    {
        _browseButton.Click += BrowseButton_Click;
        _englishRadio.CheckedChanged += (_, _) => { if (_englishRadio.Checked) _reverseCheck.Checked = false; UpdateSummary(); };
        _arabicRadio.CheckedChanged += (_, _) => { if (_arabicRadio.Checked) _reverseCheck.Checked = true; UpdateSummary(); };
        _reverseCheck.CheckedChanged += (_, _) => UpdateSummary();
        _printerCombo.SelectedIndexChanged += (_, _) => { LoadPaperSizes(); UpdateSummary(); };
        _paperCombo.SelectedIndexChanged += (_, _) => UpdateSummary();
        _copiesUpDown.ValueChanged += (_, _) => UpdateSummary();
        _pagesUpDown.ValueChanged += (_, _) => UpdateSummary();

        _startButton.Click += StartButton_Click;
        _previewButton.Click += (_, _) => ShowPreview();
        _pauseButton.Click += (_, _) => TogglePause();
        _continueButton.Click += (_, _) => _flipGate?.TrySetResult(true);
        _stopButton.Click += (_, _) => StopJob();

        FormClosing += (_, e) =>
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                var answer = MessageBox.Show(this, "A job is running. Stop it and close? Progress is saved.", "Close",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) { e.Cancel = true; return; }
                StopJob();
            }
        };
    }

    // ---- Printers and paper ---------------------------------------------
    private void LoadPrinters()
    {
        foreach (string name in PrinterSettings.InstalledPrinters)
            _printerCombo.Items.Add(name);

        string defaultName = new PrinterSettings().PrinterName;
        int index = _printerCombo.Items.IndexOf(defaultName);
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

    // ---- Opening a PDF --------------------------------------------------
    private async void BrowseButton_Click(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "PDF files (*.pdf)|*.pdf", Title = "Choose a PDF to print" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            SetStep("Reading PDF...");
            var renderer = await PdfPageRenderer.OpenAsync(dialog.FileName);
            _renderer?.Dispose();
            _renderer = renderer;
            _pdfPath = dialog.FileName;

            _fileBox.Text = _pdfPath;
            _pagesUpDown.Maximum = Math.Max(1, _renderer.PageCount);
            _pagesUpDown.Value = _renderer.PageCount;
            _pageCountLabel.Text = $"detected {_renderer.PageCount} page(s). Lower this if you want fewer.";

            Log($"Detected {_renderer.PageCount} page(s) in {Path.GetFileName(_pdfPath)}. Confirm the page count before starting.");
            SetStep("Ready. Confirm settings, check Preview, then Start job.");
            UpdateSummary();
        }
        catch (Exception ex)
        {
            Log("Could not open the PDF: " + ex.Message);
            SetStep("Could not open the PDF.");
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
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            Log("Could not show the preview: " + ex.Message);
        }
    }

    private async void StartButton_Click(object sender, EventArgs e)
    {
        if (!ValidateReady()) return;

        int total = (int)_pagesUpDown.Value;
        bool reverse = _reverseCheck.Checked;
        var plan = DuplexPlan.Build(total, reverse);

        string message =
            $"Print {total} page(s) of {Path.GetFileName(_pdfPath)} on '{_printerCombo.SelectedItem}'?\n\n" +
            $"Pass 1 (front sides): {Describe(plan.FrontPass)}\n" +
            $"Pass 2 (back sides, after you flip the stack): {Describe(plan.BackPass)}";
        if (MessageBox.Show(this, message, "Confirm job", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        JobState state = JobState.Load();
        bool resumable = state != null && !state.IsComplete &&
                         state.FilePath == _pdfPath && state.TotalPages == total && state.ArabicOrder == reverse;

        if (resumable)
        {
            var answer = MessageBox.Show(this,
                $"An unfinished job for this file was found.\n\nFront sides done: {(state.FrontPassDone ? "yes" : "no")}\n" +
                $"Back sides done: {(state.BackPassDone ? "yes" : "no")}\n\nResume it? (No starts over.)",
                "Resume previous job", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) return;
            resumable = answer == DialogResult.Yes;
        }

        if (!resumable)
        {
            state = new JobState { FilePath = _pdfPath, TotalPages = total, ArabicOrder = reverse };
        }

        await RunJobAsync(state, plan);
    }

    private bool ValidateReady()
    {
        if (_renderer == null)
        {
            MessageBox.Show(this, "Choose a PDF first.", "Nothing to print", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        if (_printerCombo.SelectedItem == null || _paperCombo.SelectedItem == null)
        {
            MessageBox.Show(this, "Select a printer and paper size.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        return true;
    }

    // ---- The job --------------------------------------------------------
    private async Task RunJobAsync(JobState state, DuplexPlan plan)
    {
        _cts = new CancellationTokenSource();
        _paused = false;
        _pauseButton.Text = "Pause";
        SetRunning(true);

        string printer = (string)_printerCombo.SelectedItem;
        var paper = (PaperSize)_paperCombo.SelectedItem;
        int copies = (int)_copiesUpDown.Value;

        try
        {
            Log($"Job started: {state.TotalPages} page(s), printer '{printer}', paper {paper.PaperName}, " +
                $"{copies} copy(ies) per side, order {(state.ArabicOrder ? "reversed (Arabic)" : "standard (English)")}.");

            if (!state.FrontPassDone)
            {
                Log($"Pass 1 of 2: front sides. Pages: {Describe(plan.FrontPass)}");
                PrintPass(plan.FrontPass, "Pass 1 (front)", copies, printer, paper);
                state.FrontPassDone = true;
                state.Save();
                Log("Pass 1 finished.");
            }

            if (!state.BackPassDone)
            {
                if (plan.BackPass.Count > 0)
                {
                    await WaitForFlipAsync(
                        "Turn the printed stack over along the long edge and reload it. Then click Continue.");
                }

                Log($"Pass 2 of 2: back sides. Pages: {Describe(plan.BackPass)}");
                PrintPass(plan.BackPass, "Pass 2 (back)", copies, printer, paper);
                state.BackPassDone = true;
                state.Save();
                Log("Pass 2 finished.");
            }

            JobState.Clear();
            SetStep("Finished. All pages printed.");
            Log("Job complete.");
        }
        catch (OperationCanceledException)
        {
            SetStep("Stopped. Progress is saved; you can resume later.");
            Log("Stopped by you. Progress saved; a stopped pass is printed again on resume.");
        }
        catch (Exception ex)
        {
            SetStep("Error: " + ex.Message);
            Log("ERROR: " + ex.Message);
        }
        finally
        {
            SetRunning(false);
            _cts.Dispose();
            _cts = null;
            _flipGate = null;
        }
    }

    /// <summary>Prints one pass. Pages are rendered one at a time as the printer accepts them.</summary>
    private void PrintPass(IReadOnlyList<int> pages, string passName, int copies, string printer, PaperSize paper)
    {
        if (pages.Count == 0)
        {
            Log($"{passName}: no pages to print.");
            return;
        }

        var token = _cts.Token;
        int index = 0;
        _progress.Maximum = pages.Count;
        _progress.Value = 0;

        using var doc = new PrintDocument();
        doc.DocumentName = $"Manual duplex - {passName}";
        doc.PrinterSettings.PrinterName = printer;
        doc.PrinterSettings.Copies = (short)copies;
        doc.PrinterSettings.Duplex = Duplex.Simplex; // this app handles the two sides itself
        doc.DefaultPageSettings.PaperSize = paper;

        doc.PrintPage += (_, e) =>
        {
            if (token.IsCancellationRequested) { e.Cancel = true; return; }
            WaitWhilePaused(token);
            if (token.IsCancellationRequested) { e.Cancel = true; return; }

            int pageNumber = pages[index];
            string what = pageNumber == DuplexPlan.Blank ? "a blank side" : $"page {pageNumber}";
            SetStep($"{passName}: printing {what} ({index + 1} of {pages.Count})");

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

        token.ThrowIfCancellationRequested();
        Log($"{passName}: sent {pages.Count} page(s) to the printer.");
    }

    private void WaitWhilePaused(CancellationToken token)
    {
        if (!_paused) return;
        SetStep("Paused. Click Unpause to continue.");
        while (_paused && !token.IsCancellationRequested)
        {
            Application.DoEvents();
            Thread.Sleep(100);
        }
    }

    private async Task WaitForFlipAsync(string message)
    {
        SetStep(message);
        Log("Waiting for you to flip the stack.");
        _flipGate = new TaskCompletionSource<bool>();
        _continueButton.Enabled = true;
        using var registration = _cts.Token.Register(() => _flipGate.TrySetCanceled());
        try
        {
            await _flipGate.Task;
            Log("Flip confirmed. Starting pass 2.");
        }
        finally
        {
            _continueButton.Enabled = false;
        }
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _pauseButton.Text = _paused ? "Unpause" : "Pause";
        Log(_paused ? "Paused by you." : "Resumed by you.");
        if (!_paused) SetStep("Printing...");
    }

    private void StopJob()
    {
        if (_cts == null) return;
        _paused = false;
        _cts.Cancel();
        _flipGate?.TrySetCanceled();
    }

    // ---- UI helpers -----------------------------------------------------
    private void SetRunning(bool running)
    {
        _startButton.Enabled = !running;
        _previewButton.Enabled = !running;
        _browseButton.Enabled = !running;
        _printerCombo.Enabled = !running;
        _paperCombo.Enabled = !running;
        _copiesUpDown.Enabled = !running;
        _pagesUpDown.Enabled = !running;
        _englishRadio.Enabled = !running;
        _arabicRadio.Enabled = !running;
        _reverseCheck.Enabled = !running;
        _pauseButton.Enabled = running;
        _stopButton.Enabled = running;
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
        string printer = _printerCombo.SelectedItem as string ?? "(none)";
        string paper = (_paperCombo.SelectedItem as PaperSize)?.PaperName ?? "(none)";
        string order = _reverseCheck.Checked ? "reversed (Arabic)" : "standard (English)";
        int total = (int)_pagesUpDown.Value;
        var plan = DuplexPlan.Build(total, _reverseCheck.Checked);

        _summaryLabel.Text =
            $"Printer: {printer}   |   Paper: {paper}   |   Copies per side: {_copiesUpDown.Value}   |   Order: {order}\n" +
            $"Flip: long edge (manual)   |   Pages: {total}\n" +
            $"Pass 1 (front): {Describe(plan.FrontPass)}\n" +
            $"Pass 2 (back):  {Describe(plan.BackPass)}";
    }

    private static string Describe(IReadOnlyList<int> pages)
    {
        if (pages.Count == 0) return "(none)";
        const int max = 12;
        string head = string.Join(", ", pages.Take(max).Select(p => p == DuplexPlan.Blank ? "blank" : p.ToString()));
        return pages.Count > max ? $"{head}, ... ({pages.Count} pages)" : $"{head} ({pages.Count} pages)";
    }
}
