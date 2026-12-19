using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Choosing the pages to delete, by clicking their pictures or typing their numbers.
/// The page under the pointer (or the keyboard focus) is shown large beside the list.
/// </summary>
public sealed class DeletePagesForm : Form
{
    private const int ThumbnailDpi = 24;
    private const int SharpPagesKept = 6;   // large pictures kept, so going back to a page is instant

    private readonly PdfPageRenderer _renderer;
    private readonly ImageList _images = new() { ColorDepth = ColorDepth.Depth32Bit };
    private readonly ListView _list = new() { Dock = DockStyle.Fill, View = View.LargeIcon, MultiSelect = false, HideSelection = true };
    private readonly TextBox _pagesBox = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right, RightToLeft = RightToLeft.No };
    private readonly Label _countLabel = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button _deleteButton = new() { Text = Strings.DeleteAndSave, AutoSize = true, DialogResult = DialogResult.OK };
    private readonly Bitmap[] _thumbnails;
    private readonly RectangleF[] _places;            // where the page sits in its thumbnail
    private readonly HashSet<int> _marked = new();   // 1-based page numbers
    private readonly PagePreview _preview = new() { Dock = DockStyle.Fill, Cursor = Cursors.Hand };
    private readonly System.Windows.Forms.Timer _sharpen = new() { Interval = 120 };
    private readonly Dictionary<int, (Bitmap Picture, int Dpi)> _sharp = new();   // by 0-based index
    private readonly List<int> _sharpOrder = new();   // 0-based indexes, least recently shown first
    private bool _loading;
    private bool _fromClick;                          // the box is being filled from the marks

    /// <summary>The pages to delete, 1-based.</summary>
    public IReadOnlySet<int> Pages => new HashSet<int>(_marked);

    public DeletePagesForm(PdfPageRenderer renderer)
    {
        _renderer = renderer;
        _thumbnails = new Bitmap[renderer.PageCount];
        _places = new RectangleF[renderer.PageCount];

        Text = Strings.DeletePages.TrimEnd('.');
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Rectangle screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min(Px(1080), screen.Width), Math.Min(Px(760), screen.Height));
        MinimumSize = new Size(Px(680), Px(460));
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

        // The list and the large page side by side; the table mirrors them in Arabic.
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _list.Margin = new Padding(3, 3, Px(6), 3);
        _preview.Margin = new Padding(Px(6), 3, 3, 3);
        body.Controls.Add(_list, 0, 0);
        body.Controls.Add(_preview, 1, 0);
        root.Controls.Add(body, 0, 2);
        root.SetColumnSpan(body, 2);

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
        _list.MouseMove += (_, e) =>
        {
            if (_list.GetItemAt(e.X, e.Y) is { } item) PreviewPage(item.Index);
        };
        _list.KeyUp += (_, _) =>
        {
            if (_list.FocusedItem != null) PreviewPage(_list.FocusedItem.Index);
        };
        _preview.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _preview.Page > 0) Toggle(_preview.Page - 1);
        };
        _preview.Resize += (_, _) => RestartSharpen();
        _sharpen.Tick += (_, _) => Sharpen();
        _pagesBox.TextChanged += (_, _) => PagesTyped();
        UpdateState(valid: true);
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    protected override async void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) return;
        if (_preview.Page == 0 && _thumbnails.Length > 0) PreviewPage(0);
        await LoadThumbnailsAsync();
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

                _thumbnails[i] = Thumbnail(i);
                ShowThumbnail(i);
                // A page shown large before its small picture existed gets that picture now.
                if (_preview.Page == i + 1 && !_sharp.ContainsKey(i)) PreviewPage(i, force: true);
            }
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>The page, with an edge, fitted into the picture size of the list.</summary>
    private Bitmap Thumbnail(int index)
    {
        var picture = new Bitmap(_images.ImageSize.Width, _images.ImageSize.Height);
        using var graphics = Graphics.FromImage(picture);
        try
        {
            using Bitmap rendered = _renderer.RenderPage(index + 1, ThumbnailDpi);
            float ratio = Math.Min((picture.Width - 2f) / rendered.Width, (picture.Height - 2f) / rendered.Height);
            var size = new SizeF(rendered.Width * ratio, rendered.Height * ratio);
            var place = new RectangleF((picture.Width - size.Width) / 2, (picture.Height - size.Height) / 2, size.Width, size.Height);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(rendered, place);
            using var edge = new Pen(Theme.Muted);
            graphics.DrawRectangle(edge, place.X, place.Y, place.Width, place.Height);
            _places[index] = RectangleF.Inflate(place, -1, -1);   // inside the edge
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
        bool marked = _marked.Contains(index + 1);
        if (_preview.Page == index + 1) _preview.SetMarked(marked, Strings.PreviewCaption(index + 1, marked));
        if (_thumbnails[index] == null) return;

        using var picture = new Bitmap(_thumbnails[index]);
        if (marked)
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

    /// <summary>
    /// Shows a page large: at once from its small picture, then, once the pointer rests on it,
    /// drawn sharp at the size of the preview.
    /// </summary>
    private void PreviewPage(int index, bool force = false)
    {
        if (index < 0 || index >= _thumbnails.Length || (_preview.Page == index + 1 && !force)) return;

        bool marked = _marked.Contains(index + 1);
        string caption = Strings.PreviewCaption(index + 1, marked);
        if (_sharp.TryGetValue(index, out var sharp))
        {
            _sharpOrder.Remove(index);
            _sharpOrder.Add(index);
            _preview.Display(index + 1, sharp.Picture, new RectangleF(PointF.Empty, sharp.Picture.Size), marked, caption);
        }
        else if (_thumbnails[index] != null && !_places[index].IsEmpty)
        {
            _preview.Display(index + 1, _thumbnails[index], _places[index], marked, caption);
        }
        else
        {
            _preview.Display(index + 1, null, RectangleF.Empty, marked, caption);
        }
        RestartSharpen();
    }

    private void RestartSharpen()
    {
        _sharpen.Stop();
        if (_preview.Page > 0) _sharpen.Start();
    }

    /// <summary>Draws the previewed page at the resolution the preview needs, unless that is already kept.</summary>
    private void Sharpen()
    {
        _sharpen.Stop();
        int index = _preview.Page - 1;
        if (index < 0 || IsDisposed) return;

        Rectangle area = _preview.PageArea;
        if (area.Width < 20 || area.Height < 20) return;
        int dpi;
        try
        {
            SizeF size = _renderer.PageSize(index + 1);   // points
            dpi = (int)Math.Ceiling(Math.Min(area.Width / (size.Width / 72f), area.Height / (size.Height / 72f)));
        }
        catch (Exception)
        {
            return;
        }
        dpi = Math.Clamp((dpi + 11) / 12 * 12, ThumbnailDpi, 300);
        if (_sharp.TryGetValue(index, out var kept) && kept.Dpi >= dpi * 0.85) return;

        Bitmap picture;
        try
        {
            picture = _renderer.RenderPage(index + 1, dpi);
        }
        catch (Exception)
        {
            return;   // the small picture stays
        }

        if (_sharp.Remove(index, out kept) && !_preview.Uses(kept.Picture)) kept.Picture.Dispose();
        _sharpOrder.Remove(index);
        _sharp[index] = (picture, dpi);
        _sharpOrder.Add(index);
        if (_preview.Page == index + 1) _preview.Sharpen(picture, new RectangleF(PointF.Empty, picture.Size));
        ForgetOldSharp();
    }

    /// <summary>Drops the least recently shown large pictures, except those on screen.</summary>
    private void ForgetOldSharp()
    {
        for (int i = 0; i < _sharpOrder.Count && _sharp.Count > SharpPagesKept;)
        {
            int index = _sharpOrder[i];
            Bitmap picture = _sharp[index].Picture;
            if (_preview.Uses(picture))
            {
                i++;
                continue;
            }
            _sharp.Remove(index);
            _sharpOrder.RemoveAt(i);
            picture.Dispose();
        }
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
            _sharpen.Dispose();
            _preview.Dispose();
            foreach (var thumbnail in _thumbnails) thumbnail?.Dispose();
            foreach (var kept in _sharp.Values) kept.Picture.Dispose();
            _images.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>
    /// One page shown large. A new page fades and grows in over the last one. The pictures belong
    /// to the form, which keeps them alive while <see cref="Uses"/> says they are on screen.
    /// </summary>
    private sealed class PagePreview : Control
    {
        private const double FadeMs = 180;

        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
        private readonly System.Diagnostics.Stopwatch _clock = new();
        private Image _image, _previous;
        private RectangleF _source, _previousSource;
        private bool _marked, _previousMarked;
        private float _progress = 1f;

        /// <summary>The 1-based page shown, or 0.</summary>
        public int Page { get; private set; }

        public PagePreview()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            _timer.Tick += (_, _) =>
            {
                _progress = (float)Math.Min(1, _clock.Elapsed.TotalMilliseconds / FadeMs);
                if (_progress >= 1f)
                {
                    _timer.Stop();
                    _previous = null;
                }
                Invalidate();
            };
        }

        private int CaptionHeight => Font.Height + LogicalToDeviceUnits(12);

        /// <summary>The space a page is fitted into, in pixels.</summary>
        public Rectangle PageArea
        {
            get
            {
                int pad = LogicalToDeviceUnits(14);
                return new Rectangle(pad, pad, Math.Max(0, Width - 2 * pad), Math.Max(0, Height - 2 * pad - CaptionHeight));
            }
        }

        public bool Uses(Image image) => image != null && (image == _image || image == _previous);

        /// <summary>Shows a page, fading from the one shown before.</summary>
        public void Display(int page, Image image, RectangleF source, bool marked, string caption)
        {
            if (page != Page)
            {
                _previous = _image;
                _previousSource = _source;
                _previousMarked = _marked;
                if (_previous == null)
                {
                    _timer.Stop();
                    _progress = 1f;
                }
                else
                {
                    _progress = 0f;
                    _clock.Restart();
                    _timer.Start();
                }
            }
            Page = page;
            _image = image;
            _source = source;
            _marked = marked;
            Text = caption;
            Invalidate();
        }

        /// <summary>Puts a sharper picture of the same page in place, without fading.</summary>
        public void Sharpen(Image image, RectangleF source)
        {
            _image = image;
            _source = source;
            Invalidate();
        }

        public void SetMarked(bool marked, string caption)
        {
            _marked = marked;
            Text = caption;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            using (var frame = new Pen(Theme.Border))
                graphics.DrawRectangle(frame, 0, 0, Width - 1, Height - 1);
            if (Page == 0) return;

            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle area = PageArea;
            float eased = 1f - (float)Math.Pow(1f - _progress, 3);   // quick, then settling
            if (_previous != null && _progress < 1f)
                DrawPage(graphics, _previous, _previousSource, _previousMarked, area, 1f - eased, 1f);
            DrawPage(graphics, _image, _source, _marked, area, eased, 0.94f + 0.06f * eased);

            var caption = new Rectangle(0, Height - CaptionHeight - LogicalToDeviceUnits(6), Width, CaptionHeight);
            TextRenderer.DrawText(graphics, Text, Font, caption, _marked ? Theme.Danger : Theme.Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void DrawPage(Graphics graphics, Image image, RectangleF source, bool marked, Rectangle area, float alpha, float scale)
        {
            if (image == null || alpha <= 0.01f || source.Width <= 0 || source.Height <= 0) return;

            float ratio = Math.Min(area.Width / source.Width, area.Height / source.Height) * scale;
            var size = new SizeF(source.Width * ratio, source.Height * ratio);
            var place = Rectangle.Round(new RectangleF(area.X + (area.Width - size.Width) / 2,
                area.Y + (area.Height - size.Height) / 2, size.Width, size.Height));

            int offset = LogicalToDeviceUnits(3);
            using (var shadow = new SolidBrush(Color.FromArgb((int)(45 * alpha), 0, 0, 0)))
                graphics.FillRectangle(shadow, place.X + offset, place.Y + offset, place.Width, place.Height);

            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
                graphics.DrawImage(image, place, source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
            }
            using (var edge = new Pen(Color.FromArgb((int)(255 * alpha), Theme.Border)))
                graphics.DrawRectangle(edge, place);

            if (!marked) return;
            using var shade = new SolidBrush(Color.FromArgb((int)(70 * alpha), Theme.Danger));
            graphics.FillRectangle(shade, place);
            using var cross = new Pen(Color.FromArgb((int)(200 * alpha), Theme.Danger), LogicalToDeviceUnits(4));
            graphics.DrawLine(cross, place.Left, place.Top, place.Right, place.Bottom);
            graphics.DrawLine(cross, place.Right, place.Top, place.Left, place.Bottom);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
