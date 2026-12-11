using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>Shows how each sheet will look after both passes. Nothing is sent to the printer.</summary>
public sealed class PreviewForm : Form
{
    private const int Dpi = 80;

    private readonly PdfPageRenderer _renderer;
    private readonly PaperSize _paper;
    private readonly IReadOnlyList<(int Front, int Back)> _sheets;

    private readonly Label _frontLabel = new() { AutoSize = true, Anchor = AnchorStyles.None };
    private readonly Label _backLabel = new() { AutoSize = true, Anchor = AnchorStyles.None };
    private readonly PictureBox _frontBox = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
    private readonly PictureBox _backBox = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
    private readonly Button _previousButton = new() { Text = Strings.PreviousSheet, AutoSize = true };
    private readonly Button _nextButton = new() { Text = Strings.NextSheet, AutoSize = true };
    private readonly Label _sheetLabel = new() { AutoSize = true, Padding = new Padding(12, 8, 12, 0) };

    private int _index;

    public PreviewForm(PdfPageRenderer renderer, DuplexPlan plan, PaperSize paper)
    {
        _renderer = renderer;
        _paper = paper;
        _sheets = plan.Sheets();

        Text = Strings.Preview;
        // In Arabic the front is on the right and "next" is on the left.
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Size = new Size(920, 760);
        MinimumSize = new Size(600, 480);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        BackColor = Color.Gainsboro;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(_frontLabel, 0, 0);
        root.Controls.Add(_backLabel, 1, 0);
        root.Controls.Add(_frontBox, 0, 1);
        root.Controls.Add(_backBox, 1, 1);

        var note = new Label
        {
            Text = Strings.PreviewNote,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            MaximumSize = new Size(800, 0),
        };
        root.Controls.Add(note, 0, 2);
        root.SetColumnSpan(note, 2);

        var navigation = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, WrapContents = false };
        navigation.Controls.AddRange(new Control[] { _previousButton, _sheetLabel, _nextButton });
        root.Controls.Add(navigation, 0, 3);
        root.SetColumnSpan(navigation, 2);

        Controls.Add(root);

        _previousButton.Click += (_, _) => ShowSheet(_index - 1);
        _nextButton.Click += (_, _) => ShowSheet(_index + 1);
        ShowSheet(0);
    }

    private void ShowSheet(int index)
    {
        _index = index;
        var (front, back) = _sheets[index];

        _frontLabel.Text = Strings.FrontPage(front);
        _backLabel.Text = Strings.BackPage(back);
        Replace(_frontBox, RenderSide(front));
        Replace(_backBox, RenderSide(back));

        _sheetLabel.Text = Strings.SheetNumber(index + 1, _sheets.Count);
        _previousButton.Enabled = index > 0;
        _nextButton.Enabled = index < _sheets.Count - 1;
    }

    /// <summary>One side of a sheet: white paper with the page placed as it will be printed.</summary>
    private Bitmap RenderSide(int pageNumber)
    {
        // PaperSize is in hundredths of an inch.
        const float scale = Dpi / 100f;
        var sheet = new Bitmap((int)(_paper.Width * scale), (int)(_paper.Height * scale));
        using var graphics = Graphics.FromImage(sheet);
        graphics.Clear(Color.White);
        if (pageNumber == DuplexPlan.Blank) return sheet;

        using Bitmap page = _renderer.RenderPage(pageNumber, Dpi);
        var size = new SizeF(page.Width / scale, page.Height / scale);
        RectangleF place = PageLayout.Place(size, new SizeF(_paper.Width, _paper.Height));
        graphics.ScaleTransform(scale, scale);
        graphics.DrawImage(page, place);
        return sheet;
    }

    private static void Replace(PictureBox box, Image image)
    {
        var old = box.Image;
        box.Image = image;
        old?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _frontBox.Image?.Dispose();
            _backBox.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
