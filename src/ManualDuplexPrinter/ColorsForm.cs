using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>Choosing how the colours of the document change, with a preview of any page.</summary>
public sealed class ColorsForm : Form
{
    private const int PreviewDpi = 80;

    private readonly PdfPageRenderer _renderer;

    private readonly RadioButton _grayscale = new() { Text = Strings.ModeGrayscale, AutoSize = true, Checked = true };
    private readonly RadioButton _blackWhite = new() { Text = Strings.ModeBlackWhite, AutoSize = true };
    private readonly RadioButton _tint = new() { Text = Strings.ModeTint, AutoSize = true };
    private readonly NumericUpDown _threshold = new() { Minimum = 1, Maximum = 99, Value = 60, Width = 90, Anchor = AnchorStyles.Left };
    private readonly Panel _swatch = new() { Width = 48, Height = 24, BorderStyle = BorderStyle.FixedSingle, BackColor = new ColorOptions().Tint };
    private readonly Button _chooseColor = new() { Text = Strings.ChooseColor, AutoSize = true };

    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Gainsboro };
    private readonly Button _previous = new() { Text = Strings.PreviousPage, AutoSize = true };
    private readonly Button _next = new() { Text = Strings.NextPage, AutoSize = true };
    private readonly Label _pageLabel = new() { AutoSize = true, Anchor = AnchorStyles.None };

    private int _page = 1;
    private Bitmap _rendered;      // the shown page as it is
    private int _renderedPage;

    public ColorOptions Options => new()
    {
        Mode = _blackWhite.Checked ? ColorMode.BlackAndWhite : _tint.Checked ? ColorMode.Tint : ColorMode.Grayscale,
        Threshold = (int)_threshold.Value,
        Tint = _swatch.BackColor,
    };

    public ColorsForm(PdfPageRenderer renderer)
    {
        _renderer = renderer;

        Text = Strings.ChangeColors.TrimEnd('.');
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Size = new Size(Px(900), Px(640));
        MinimumSize = new Size(Px(760), Px(520));
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        var options = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true };
        options.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(options, null, new Label { Text = Strings.ColorModeLabel, AutoSize = true, ForeColor = Theme.Muted });
        AddRow(options, null, _grayscale);
        AddRow(options, null, _blackWhite);
        AddRow(options, Strings.ThresholdLabel, _threshold);
        AddRow(options, null, _tint);
        var tintRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Left };
        tintRow.Controls.AddRange(new Control[] { _swatch, _chooseColor });
        AddRow(options, Strings.TintLabel, tintRow);
        AddRow(options, null, new Label { Text = Strings.ColorsNote, AutoSize = true, MaximumSize = new Size(Px(360), 0), ForeColor = Theme.Muted });
        options.RowCount++;
        options.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var ok = new Button { Text = Strings.ConvertAndSave, AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = Strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
        Theme.Primary(ok);
        Theme.Secondary(cancel);
        Theme.Secondary(_previous);
        Theme.Secondary(_next);
        Theme.Secondary(_chooseColor);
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

        foreach (var radio in new[] { _grayscale, _blackWhite, _tint }) radio.CheckedChanged += (_, _) => Redraw();
        _threshold.ValueChanged += (_, _) => Redraw();
        _chooseColor.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = _swatch.BackColor, FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _swatch.BackColor = dialog.Color;
            _tint.Checked = true;
            Redraw();
        };
        _previous.Click += (_, _) => { _page--; Redraw(); };
        _next.Click += (_, _) => { _page++; Redraw(); };
        Redraw();
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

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

    private void Redraw()
    {
        _threshold.Enabled = _blackWhite.Checked;
        _chooseColor.Enabled = _tint.Checked;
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
            var old = _picture.Image;
            _picture.Image = PdfEditor.Recolor(_rendered, Options);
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
