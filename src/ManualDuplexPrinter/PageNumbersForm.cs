using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>Choosing how pages are numbered, with a preview of any page.</summary>
public sealed class PageNumbersForm : Form
{
    private const int PreviewDpi = 80;
    private static readonly float[] Margins = { 7, 12, 22 };   // millimetres: small, medium, large

    private readonly PdfPageRenderer _renderer;

    private readonly ComboBox _position = Choice();
    private readonly CheckBox _mirror = new() { Text = Strings.MirrorEven, AutoSize = true };
    private readonly ComboBox _margin = Choice();
    private readonly ComboBox _language = Choice();
    private readonly ComboBox _format = Choice();
    private readonly NumericUpDown _firstNumber = Number(0, 100000, 1);
    private readonly NumericUpDown _fromPage;
    private readonly NumericUpDown _toPage;
    private readonly NumericUpDown _fontSize = Number(6, 48, 12);
    private readonly CheckBox _bold = new() { Text = Strings.BoldText, AutoSize = true };

    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Gainsboro };
    private readonly Button _previous = new() { Text = Strings.PreviousPage, AutoSize = true };
    private readonly Button _next = new() { Text = Strings.NextPage, AutoSize = true };
    private readonly Label _pageLabel = new() { AutoSize = true, Anchor = AnchorStyles.None };

    private int _page = 1;
    private Bitmap _rendered;      // the shown page without its number
    private int _renderedPage;
    private bool _filling;         // while the format list is being rewritten

    public PageNumberOptions Options => new()
    {
        Position = (NumberPosition)_position.SelectedIndex,
        MirrorEvenPages = _mirror.Checked,
        Margin = Margins[_margin.SelectedIndex],
        FirstNumber = (int)_firstNumber.Value,
        FromPage = (int)_fromPage.Value,
        ToPage = (int)_toPage.Value,
        Format = (NumberFormat)_format.SelectedIndex,
        Arabic = _language.SelectedIndex == 1,
        FontSize = (float)_fontSize.Value,
        Bold = _bold.Checked,
    };

    public PageNumbersForm(PdfPageRenderer renderer)
    {
        _renderer = renderer;
        int count = renderer.PageCount;
        _fromPage = Number(1, count, 1);
        _toPage = Number(1, count, count);

        Text = Strings.AddPageNumbers.TrimEnd('.');
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Size = new Size(Px(900), Px(640));
        MinimumSize = new Size(Px(760), Px(560));
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        // In the order of NumberPosition.
        _position.Items.AddRange(new object[] { Strings.BottomLeft, Strings.BottomCenter, Strings.BottomRight,
            Strings.TopLeft, Strings.TopCenter, Strings.TopRight });
        _position.SelectedIndex = (int)NumberPosition.BottomCenter;
        _margin.Items.AddRange(new object[] { Strings.MarginSmall, Strings.MarginMedium, Strings.MarginLarge });
        _margin.SelectedIndex = 1;
        _language.Items.AddRange(new object[] { Strings.NumbersEnglish, Strings.NumbersArabic });
        _language.SelectedIndex = 0;
        FillFormats();

        var options = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true };
        options.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(options, Strings.PositionLabel, _position);
        AddRow(options, null, _mirror);
        AddRow(options, Strings.MarginLabel, _margin);
        AddRow(options, Strings.NumberLanguageLabel, _language);
        AddRow(options, Strings.FormatLabel, _format);
        AddRow(options, Strings.FirstNumberLabel, _firstNumber);
        AddRow(options, Strings.FromPageLabel, _fromPage);
        AddRow(options, Strings.ToPageLabel, _toPage);
        AddRow(options, Strings.FontSizeLabel, _fontSize);
        AddRow(options, null, _bold);
        options.RowCount++;
        options.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var ok = new Button { Text = Strings.AddAndSave, AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = Strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
        Theme.Primary(ok);
        Theme.Secondary(cancel);
        Theme.Secondary(_previous);
        Theme.Secondary(_next);
        foreach (var button in new[] { ok, cancel, _previous, _next }) button.MinimumSize = new Size(Px(96), Px(36));
        AcceptButton = ok;
        CancelButton = cancel;

        var navigation = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, WrapContents = false };
        navigation.Controls.AddRange(new Control[] { _previous, _pageLabel, _next });
        _pageLabel.Margin = new Padding(Px(10), Px(10), Px(10), 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left, WrapContents = false };
        buttons.Controls.AddRange(new Control[] { ok, cancel });

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(Px(12)) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(400)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(options, 0, 0);
        root.Controls.Add(_picture, 1, 0);
        root.Controls.Add(buttons, 0, 1);
        root.Controls.Add(navigation, 1, 1);
        Controls.Add(root);

        foreach (var combo in new[] { _position, _margin, _format }) combo.SelectedIndexChanged += (_, _) => Redraw();
        _language.SelectedIndexChanged += (_, _) => { FillFormats(); Redraw(); };
        foreach (var box in new[] { _firstNumber, _fontSize }) box.ValueChanged += (_, _) => Redraw();
        _mirror.CheckedChanged += (_, _) => Redraw();
        _bold.CheckedChanged += (_, _) => Redraw();
        // The range cannot end before it starts. The preview jumps to what was changed.
        _fromPage.ValueChanged += (_, _) =>
        {
            if (_toPage.Value < _fromPage.Value) _toPage.Value = _fromPage.Value;
            _page = (int)_fromPage.Value;
            Redraw();
        };
        _toPage.ValueChanged += (_, _) =>
        {
            if (_fromPage.Value > _toPage.Value) _fromPage.Value = _toPage.Value;
            _page = (int)_toPage.Value;
            Redraw();
        };
        _previous.Click += (_, _) => { _page--; Redraw(); };
        _next.Click += (_, _) => { _page++; Redraw(); };
        Redraw();
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    private static ComboBox Choice() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right };

    private static NumericUpDown Number(int minimum, int maximum, int value) =>
        new() { Minimum = minimum, Maximum = maximum, Value = value, Width = 90, Anchor = AnchorStyles.Left };

    private void AddRow(TableLayoutPanel table, string text, Control content)
    {
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.Margin = new Padding(Px(3), Px(5), Px(3), Px(5));
        if (text == null)
        {
            table.Controls.Add(content, 0, table.RowCount - 1);
            table.SetColumnSpan(content, 2);
            return;
        }
        table.Controls.Add(new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Theme.Muted }, 0, table.RowCount - 1);
        table.Controls.Add(content, 1, table.RowCount - 1);
    }

    /// <summary>Shows each text format as an example in the chosen numbering language.</summary>
    private void FillFormats()
    {
        _filling = true;
        int selected = Math.Max(0, _format.SelectedIndex);
        _format.Items.Clear();
        foreach (NumberFormat format in Enum.GetValues<NumberFormat>())
        {
            var example = new PageNumberOptions { Format = format, ToPage = _renderer.PageCount, Arabic = _language.SelectedIndex == 1 };
            _format.Items.Add(example.TextFor(1));
        }
        _format.SelectedIndex = selected;
        _filling = false;
    }

    private void Redraw()
    {
        if (_filling) return;

        _previous.Enabled = _page > 1;
        _next.Enabled = _page < _renderer.PageCount;
        _pageLabel.Text = Strings.PageOf(_page, _renderer.PageCount);

        try
        {
            if (_renderedPage != _page)
            {
                _rendered?.Dispose();
                _rendered = _renderer.RenderPage(_page, PreviewDpi);
                _renderedPage = _page;
            }

            var shown = new Bitmap(_rendered);
            SizeF size = _renderer.PageSize(_page);
            using (var graphics = Graphics.FromImage(shown))
            using (GraphicsPath number = PdfEditor.NumberOutline(Options, _page, size))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform(shown.Width / size.Width, shown.Height / size.Height);
                graphics.FillPath(Brushes.Black, number);
            }
            var old = _picture.Image;
            _picture.Image = shown;
            old?.Dispose();
        }
        catch (Exception ex)
        {
            _pageLabel.Text = Strings.CouldNotPreview(ex.Message);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _picture.Image?.Dispose();
            _rendered?.Dispose();
        }
        base.Dispose(disposing);
    }
}
