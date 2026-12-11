using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>Choosing the pages to delete, by clicking their pictures or typing their numbers.</summary>
public sealed class DeletePagesForm : Form
{
    private const int ThumbnailDpi = 24;

    private readonly PdfPageRenderer _renderer;
    private readonly ImageList _images = new() { ColorDepth = ColorDepth.Depth32Bit };
    private readonly ListView _list = new() { Dock = DockStyle.Fill, View = View.LargeIcon, MultiSelect = false, HideSelection = true };
    private readonly TextBox _pagesBox = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right, RightToLeft = RightToLeft.No };
    private readonly Label _countLabel = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button _deleteButton = new() { Text = Strings.DeleteAndSave, AutoSize = true, DialogResult = DialogResult.OK };
    private readonly Bitmap[] _thumbnails;
    private readonly HashSet<int> _marked = new();   // 1-based page numbers
    private bool _loading;
    private bool _fromClick;                          // the box is being filled from the marks

    /// <summary>The pages to delete, 1-based.</summary>
    public IReadOnlySet<int> Pages => new HashSet<int>(_marked);

    public DeletePagesForm(PdfPageRenderer renderer)
    {
        _renderer = renderer;
        _thumbnails = new Bitmap[renderer.PageCount];

        Text = Strings.DeletePages.TrimEnd('.');
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Size = new Size(Px(820), Px(640));
        MinimumSize = new Size(Px(560), Px(420));
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        _images.ImageSize = new Size(Math.Min(256, Px(120)), Math.Min(256, Px(160)));
        _ = _images.Handle;   // so that each picture is copied when added, not later
        using (var placeholder = new Bitmap(_images.ImageSize.Width, _images.ImageSize.Height))
        {
            for (int i = 0; i < _thumbnails.Length; i++) _images.Images.Add(placeholder);
        }
        _list.LargeImageList = _images;
        _list.RightToLeftLayout = Strings.Arabic;
        for (int i = 0; i < _thumbnails.Length; i++) _list.Items.Add(Strings.PageCaption(i + 1), i);

        var cancel = new Button { Text = Strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
        Theme.Primary(_deleteButton);
        Theme.Secondary(cancel);
        foreach (var button in new[] { _deleteButton, cancel }) button.MinimumSize = new Size(Px(108), Px(36));
        CancelButton = cancel;
        AcceptButton = _deleteButton;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(Px(12)) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var hint = new Label { Text = Strings.DeleteHint, AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(3, 0, 3, Px(8)) };
        root.Controls.Add(hint, 0, 0);
        root.SetColumnSpan(hint, 2);
        root.Controls.Add(new Label { Text = Strings.PagesToDelete, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        root.Controls.Add(_pagesBox, 1, 1);
        root.Controls.Add(_list, 0, 2);
        root.SetColumnSpan(_list, 2);

        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
        buttons.Controls.AddRange(new Control[] { _deleteButton, cancel });
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.Controls.Add(_countLabel, 0, 0);
        bottom.Controls.Add(buttons, 1, 0);
        root.Controls.Add(bottom, 0, 3);
        root.SetColumnSpan(bottom, 2);
        Controls.Add(root);

        // The press, not the click: it comes for each of two quick clicks as well.
        _list.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _list.GetItemAt(e.X, e.Y) is { } item) Toggle(item.Index);
        };
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space || _list.FocusedItem == null) return;
            Toggle(_list.FocusedItem.Index);
            e.Handled = e.SuppressKeyPress = true;
        };
        _pagesBox.TextChanged += (_, _) => PagesTyped();
        UpdateState(valid: true);
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    protected override async void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) await LoadThumbnailsAsync();
    }

    /// <summary>Draws the pages one at a time, so the window stays usable in a long document.</summary>
    private async Task LoadThumbnailsAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            for (int i = 0; i < _thumbnails.Length; i++)
            {
                if (_thumbnails[i] != null) continue;
                await Task.Delay(1);
                if (IsDisposed || !Visible) return;

                _thumbnails[i] = Thumbnail(i + 1);
                ShowThumbnail(i);
            }
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>The page, with an edge, fitted into the picture size of the list.</summary>
    private Bitmap Thumbnail(int page)
    {
        var picture = new Bitmap(_images.ImageSize.Width, _images.ImageSize.Height);
        using var graphics = Graphics.FromImage(picture);
        try
        {
            using Bitmap rendered = _renderer.RenderPage(page, ThumbnailDpi);
            float ratio = Math.Min((picture.Width - 2f) / rendered.Width, (picture.Height - 2f) / rendered.Height);
            var size = new SizeF(rendered.Width * ratio, rendered.Height * ratio);
            var place = new RectangleF((picture.Width - size.Width) / 2, (picture.Height - size.Height) / 2, size.Width, size.Height);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(rendered, place);
            using var edge = new Pen(Theme.Muted);
            graphics.DrawRectangle(edge, place.X, place.Y, place.Width, place.Height);
        }
        catch (Exception)
        {
            // A page that cannot be drawn can still be chosen by its number.
            graphics.Clear(Theme.Disabled);
        }
        return picture;
    }

    /// <summary>Puts a page's picture in the list, crossed out if it is to be deleted.</summary>
    private void ShowThumbnail(int index)
    {
        if (_thumbnails[index] == null) return;

        using var picture = new Bitmap(_thumbnails[index]);
        if (_marked.Contains(index + 1))
        {
            using var graphics = Graphics.FromImage(picture);
            using var shade = new SolidBrush(Color.FromArgb(120, 220, 38, 38));
            graphics.FillRectangle(shade, 0, 0, picture.Width, picture.Height);
            using var cross = new Pen(Color.FromArgb(185, 28, 28), Px(6));
            graphics.DrawLine(cross, 0, 0, picture.Width, picture.Height);
            graphics.DrawLine(cross, picture.Width, 0, 0, picture.Height);
        }
        _images.Images[index] = picture;
        _list.Invalidate();
    }

    private void Toggle(int index)
    {
        if (!_marked.Remove(index + 1)) _marked.Add(index + 1);
        ShowThumbnail(index);
        _list.SelectedItems.Clear();

        _fromClick = true;
        _pagesBox.Text = PdfEditor.FormatPages(_marked);
        _fromClick = false;
        UpdateState(valid: true);
    }

    private void PagesTyped()
    {
        if (_fromClick) return;

        bool valid = PdfEditor.TryParsePages(_pagesBox.Text, _thumbnails.Length, out var pages);
        if (valid)
        {
            var changed = _marked.ToHashSet();
            changed.SymmetricExceptWith(pages);
            _marked.Clear();
            _marked.UnionWith(pages);
            foreach (int page in changed) ShowThumbnail(page - 1);
        }
        UpdateState(valid);
    }

    private void UpdateState(bool valid)
    {
        bool all = _marked.Count == _thumbnails.Length;
        _countLabel.Text = !valid ? Strings.BadPageList(_thumbnails.Length)
            : all ? Strings.CannotDeleteAll
            : Strings.DeleteCount(_marked.Count, _thumbnails.Length - _marked.Count);
        _countLabel.ForeColor = valid && !all ? Theme.Muted : Color.Firebrick;
        _deleteButton.Enabled = valid && !all && _marked.Count > 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var thumbnail in _thumbnails) thumbnail?.Dispose();
            _images.Dispose();
        }
        base.Dispose(disposing);
    }
}
