using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// "JPG to PDF": the pictures, their order and the page layout, with every page of the result shown as
/// it will be saved. Layout choices are remembered as soon as they change.
/// </summary>
public sealed class ImagesToPdfForm : Form
{
    private const string PageFormat = "ManualDuplexPrinter.ImagePage";   // a page being dragged to a new place

    private readonly ChoiceCard _portrait = new(Strings.Portrait, Icons.Portrait);
    private readonly ChoiceCard _landscape = new(Strings.Landscape, Icons.Landscape);
    private readonly ComboBox _pageSize = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ChoiceCard _noMargin = new(Strings.MarginNone, Icons.NoMargin);
    private readonly ChoiceCard _smallMargin = new(Strings.MarginSmall, Icons.SmallMargin);
    private readonly ChoiceCard _bigMargin = new(Strings.MarginBig, Icons.BigMargin);

    private readonly AddTile _add = new() { Text = Strings.AddImages.TrimEnd('.'), AllowDrop = true };
    private readonly ToolTip _tips = new();
    private readonly Button _ok = new() { Text = Strings.MakePdfAndSave, AutoSize = true, DialogResult = DialogResult.OK };

    private readonly FlowLayoutPanel _pages = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Surface, Padding = new Padding(6) };
    private readonly Label _countLabel = new() { AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Theme.Muted };

    private string[] _firstPaths;   // added when the window first opens
    private PageTile _selected;
    private int _loading;            // pictures still being read
    private bool _starting = true;   // the remembered options are being shown
    private Point? _dragStart;       // where the mouse went down on a page
    private PageTile _dragging;      // the page being moved by dragging

    /// <summary>The pictures in page order.</summary>
    public IReadOnlyList<string> Paths => Tiles.Select(t => t.Picture.FilePath).ToList();

    public ImagePdfOptions Options => new()
    {
        Orientation = _landscape.Checked ? PageOrientation.Landscape : PageOrientation.Portrait,
        PageSize = _pageSize.SelectedIndex switch { 1 => ImagePageSize.Letter, 2 => ImagePageSize.Fit, _ => ImagePageSize.A4 },
        Margin = _smallMargin.Checked ? ImageMargin.Small : _bigMargin.Checked ? ImageMargin.Big : ImageMargin.None,
    };

    /// <summary>The pages in order; the "+" placeholder after them is not one.</summary>
    private List<PageTile> Tiles => _pages.Controls.OfType<PageTile>().ToList();

    public ImagesToPdfForm(IEnumerable<string> paths)
    {
        _firstPaths = paths.ToArray();

        Text = Strings.ImagesToPdf.TrimEnd('.');
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Size = new Size(Px(1000), Px(680));
        MinimumSize = new Size(Px(780), Px(520));
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        AllowDrop = true;
        KeyPreview = true;

        _pageSize.Items.AddRange(new object[] { Strings.SizeA4, Strings.SizeLetter, Strings.SizeFit });
        _pageSize.Margin = new Padding(Px(3), 0, Px(3), Px(3));

        var options = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(options, Heading(Strings.OrientationLabel));
        AddRow(options, Cards(_portrait, _landscape));
        AddRow(options, Heading(Strings.ImagePageSizeLabel));
        AddRow(options, _pageSize);
        AddRow(options, Heading(Strings.MarginLabel));
        AddRow(options, Cards(_noMargin, _smallMargin, _bigMargin));
        AddRow(options, new Label { Text = Strings.ImagesHint, AutoSize = true, MaximumSize = new Size(Px(320), 0), ForeColor = Theme.Muted, Margin = new Padding(Px(3), Px(16), Px(3), 0) });

        _add.Size = new Size(Px(170), Px(236));
        _add.Margin = new Padding(Px(6));
        _tips.SetToolTip(_add, Strings.AddImages);
        _pages.Controls.Add(_add);
        options.RowCount++;
        options.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var cancel = new Button { Text = Strings.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
        Theme.Primary(_ok);
        Theme.Secondary(cancel);
        foreach (var button in new[] { _ok, cancel }) button.MinimumSize = new Size(Px(108), Px(36));
        AcceptButton = _ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left, WrapContents = false };
        buttons.Controls.AddRange(new Control[] { _ok, cancel });

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(Px(12)) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(350)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(options, 0, 0);
        root.Controls.Add(_pages, 1, 0);
        root.Controls.Add(buttons, 0, 1);
        root.Controls.Add(_countLabel, 1, 1);
        Controls.Add(root);

        ShowOptions((AppSettings.Load().ImagesToPdf ?? new ImagePdfOptions()).Valid());
        foreach (var card in new[] { _portrait, _landscape, _noMargin, _smallMargin, _bigMargin })
            card.CheckedChanged += (_, _) => { if (card.Checked) OptionsChanged(); };
        _pageSize.SelectedIndexChanged += (_, _) => OptionsChanged();

        _add.Click += (_, _) => ChooseMore();
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && _selected != null) { RemovePage(_selected); e.Handled = true; }
        };
        // Pictures can be dropped anywhere; pages are moved by dragging them over the other pages.
        _pages.AllowDrop = true;
        foreach (var target in new Control[] { this, _pages, _add })
        {
            target.DragEnter += DragOverPages;
            target.DragOver += DragOverPages;
            target.DragDrop += DropOnPages;
        }

        _starting = false;
        UpdateState();
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Shown again when the Save dialog is cancelled; the pictures are already here then.
        if (_firstPaths == null) return;
        var paths = _firstPaths;
        _firstPaths = null;
        await AddAsync(paths);
    }

    // ---- Layout of the window ---------------------------------------------
    private Label Heading(string text) => new()
    {
        Text = text.TrimEnd(':'),
        AutoSize = true,
        ForeColor = Theme.Ink,
        Font = new Font(Font, FontStyle.Bold),
        Margin = new Padding(Px(3), Px(14), Px(3), Px(6)),
    };

    /// <summary>Cards side by side in equal columns, in their own container so each group has one choice.</summary>
    private TableLayoutPanel Cards(params ChoiceCard[] cards)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, Height = Px(92), ColumnCount = cards.Length, RowCount = 1, Margin = Padding.Empty };
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i = 0; i < cards.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cards.Length));
            cards[i].Dock = DockStyle.Fill;
            cards[i].Margin = new Padding(Px(3));
            row.Controls.Add(cards[i], i, 0);
        }
        return row;
    }

    private static void AddRow(TableLayoutPanel table, Control content)
    {
        table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(content, 0, table.RowCount - 1);
    }

    // ---- Options ----------------------------------------------------------
    private void ShowOptions(ImagePdfOptions options)
    {
        (options.Orientation == PageOrientation.Landscape ? _landscape : _portrait).Checked = true;
        _pageSize.SelectedIndex = options.PageSize switch { ImagePageSize.Letter => 1, ImagePageSize.Fit => 2, _ => 0 };
        (options.Margin switch { ImageMargin.Small => _smallMargin, ImageMargin.Big => _bigMargin, _ => _noMargin }).Checked = true;
    }

    private void OptionsChanged()
    {
        if (_starting) return;
        var settings = AppSettings.Load();
        settings.ImagesToPdf = Options;
        settings.Save();
        UpdateState();
        foreach (var tile in Tiles) tile.Invalidate();
    }

    // ---- Pictures ---------------------------------------------------------
    private void ChooseMore()
    {
        using var dialog = new OpenFileDialog { Filter = Strings.ImageFilter, Title = Strings.ChooseImagesTitle, Multiselect = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) _ = AddAsync(dialog.FileNames);
    }

    /// <summary>Reads the pictures one at a time and adds a page for each. Refused files are listed together at the end.</summary>
    private async Task AddAsync(IEnumerable<string> paths)
    {
        var problems = new List<string>();
        int thumbnailSize = Px(300);
        _loading++;
        UpdateState();
        try
        {
            foreach (string path in paths)
            {
                PictureFile picture;
                try
                {
                    picture = await Task.Run(() => PictureFile.Load(path, thumbnailSize));
                }
                catch (InvalidDataException ex)
                {
                    problems.Add(ex.Message);
                    continue;
                }
                if (IsDisposed)
                {
                    picture.Dispose();
                    return;
                }
                var tile = new PageTile(picture, () => Options, _tips) { Size = new Size(Px(170), Px(236)), Margin = new Padding(Px(6)), AllowDrop = true };
                tile.MouseDown += (_, e) =>
                {
                    if (e.Button == MouseButtons.Left && tile.OnRemoveButton(e.Location))
                    {
                        _dragStart = null;
                        BeginInvoke(() => RemovePage(tile));   // not while the tile is handling its own click
                        return;
                    }
                    SelectTile(tile);
                    _dragStart = e.Button == MouseButtons.Left ? e.Location : null;
                };
                tile.MouseUp += (_, _) => _dragStart = null;
                tile.MouseMove += (_, e) => StartDragIfMoved(tile, e);
                tile.DragEnter += DragOverPages;
                tile.DragOver += DragOverPages;
                tile.DragDrop += DropOnPages;
                _pages.Controls.Add(tile);
                _pages.Controls.SetChildIndex(_add, -1);   // the "+" placeholder stays last
                Renumber();
            }
        }
        finally
        {
            _loading--;
            if (!IsDisposed) UpdateState();
        }
        if (problems.Count > 0 && !IsDisposed)
            Dialogs.Warn(this, Strings.CannotOpenTitle, string.Join(Environment.NewLine, problems));
    }

    private void SelectTile(PageTile tile)
    {
        if (_selected != null) _selected.Selected = false;
        _selected = tile;
        if (tile != null)
        {
            tile.Selected = true;
            _pages.ScrollControlIntoView(tile);
        }
        UpdateState();
    }

    /// <summary>Removes a page. If it was the selected one, the page that takes its place is selected, so Delete can be pressed again.</summary>
    private void RemovePage(PageTile tile)
    {
        if (tile.IsDisposed || tile.Parent != _pages) return;
        bool wasSelected = tile == _selected;
        int index = Tiles.IndexOf(tile);
        if (wasSelected) _selected = null;
        _pages.Controls.Remove(tile);
        tile.Picture.Dispose();
        tile.Dispose();
        Renumber();
        var tiles = Tiles;
        if (wasSelected) SelectTile(tiles.Count == 0 ? null : tiles[Math.Min(index, tiles.Count - 1)]);
        else UpdateState();
    }

    // ---- Dragging --------------------------------------------------------
    /// <summary>Starts moving a page once the mouse has gone far enough with the button held. Escape or a drop outside the pages puts it back.</summary>
    private void StartDragIfMoved(PageTile tile, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _dragStart is not Point start) return;
        var still = SystemInformation.DragSize;
        if (Math.Abs(e.X - start.X) <= still.Width / 2 && Math.Abs(e.Y - start.Y) <= still.Height / 2) return;

        _dragStart = null;
        _dragging = tile;
        int from = _pages.Controls.IndexOf(tile);
        DragDropEffects result;
        try
        {
            result = tile.DoDragDrop(new DataObject(PageFormat, PageFormat), DragDropEffects.Move);
        }
        finally
        {
            _dragging = null;
        }
        if (result == DragDropEffects.None && !tile.IsDisposed) _pages.Controls.SetChildIndex(tile, from);
        Renumber();
        SelectTile(tile);
    }

    /// <summary>
    /// A dragged page takes the place of the page under the mouse straight away, so the order is always shown as it will be.
    /// Pictures from Explorer are accepted anywhere.
    /// </summary>
    private void DragOverPages(object sender, DragEventArgs e)
    {
        if (_dragging != null && e.Data.GetDataPresent(PageFormat))
        {
            var point = _pages.PointToClient(new Point(e.X, e.Y));
            if (_pages.ClientRectangle.Contains(point))
            {
                e.Effect = DragDropEffects.Move;
                ScrollWhileDragging(point);
                if (_pages.GetChildAtPoint(point) is PageTile target && target != _dragging)
                {
                    _pages.Controls.SetChildIndex(_dragging, _pages.Controls.IndexOf(target));
                    Renumber();
                }
            }
            else e.Effect = DragDropEffects.None;
            return;
        }
        e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void DropOnPages(object sender, DragEventArgs e)
    {
        if (_dragging != null) return;   // the page is already in its new place
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            BeginInvoke(async () => { Activate(); await AddAsync(files); });
    }

    /// <summary>Scrolls the pages when a dragged page is held near their top or bottom edge.</summary>
    private void ScrollWhileDragging(Point point)
    {
        int edge = Px(40);
        int step = point.Y < edge ? -Px(24) : point.Y > _pages.ClientSize.Height - edge ? Px(24) : 0;
        if (step == 0) return;
        var position = _pages.AutoScrollPosition;
        _pages.AutoScrollPosition = new Point(-position.X, Math.Max(0, -position.Y + step));
    }

    private void Renumber()
    {
        int number = 1;
        foreach (var tile in Tiles) tile.Number = number++;
    }

    private void UpdateState()
    {
        int count = Tiles.Count;
        _portrait.Enabled = _landscape.Enabled = _pageSize.SelectedIndex != 2;   // a fitted page takes the picture's shape
        _ok.Enabled = count > 0 && _loading == 0;
        _countLabel.Text = _loading > 0 ? Strings.LoadingImages : count == 0 ? Strings.NoImages : Strings.ImageCount(count);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var tile in Tiles) tile.Picture.Dispose();
            _tips.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>
    /// A choice drawn as a card with a picture above its name. It is a radio button underneath, so the cards
    /// in one container are one choice and the arrow keys move between them.
    /// </summary>
    private sealed class ChoiceCard : RadioButton
    {
        private readonly Action<Graphics, RectangleF, Color> _icon;
        private Font _boldFont;
        private bool _hover;

        public ChoiceCard(string text, Action<Graphics, RectangleF, Color> icon)
        {
            Text = text;
            _icon = icon;
            AutoSize = false;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnFontChanged(EventArgs e) { _boldFont?.Dispose(); _boldFont = null; base.OnFontChanged(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool on = Checked && Enabled;
            Color fill = !Enabled ? Theme.Surface : on ? Theme.Surface : _hover ? Theme.AccentTint : Color.White;
            Color edge = !Enabled ? Theme.Disabled : on ? Theme.Ink : _hover ? Theme.AccentSoft : Theme.Border;
            Color ink = !Enabled ? Theme.Border : on ? Theme.Ink : Theme.Muted;
            float width = LogicalToDeviceUnits(on ? 2 : 1);
            float radius = LogicalToDeviceUnits(8);

            var card = new RectangleF(width / 2, width / 2, Width - width - 1, Height - width - 1);
            using (var brush = new SolidBrush(fill)) g.FillRoundedRectangle(brush, card, new SizeF(radius, radius));
            using (var pen = new Pen(edge, width)) g.DrawRoundedRectangle(pen, card, new SizeF(radius, radius));

            int textHeight = LogicalToDeviceUnits(30);
            float iconSize = LogicalToDeviceUnits(30);
            float iconTop = Math.Max(LogicalToDeviceUnits(6), (Height - textHeight - iconSize) / 2);
            _icon(g, new RectangleF((Width - iconSize) / 2, iconTop, iconSize, iconSize), ink);

            _boldFont ??= new Font(Font, FontStyle.Bold);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            int pad = LogicalToDeviceUnits(4);
            var text = new Rectangle(pad, Height - textHeight - pad, Width - 2 * pad, textHeight);
            TextRenderer.DrawText(g, Text, on ? _boldFont : Font, text, !Enabled ? Theme.Muted : Theme.Ink, flags);

            if (Focused && ShowFocusCues)
            {
                int inset = LogicalToDeviceUnits(4);
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -inset, -inset));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _boldFont?.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>The small pictures on the cards, drawn in the given colour inside a square.</summary>
    private static class Icons
    {
        public static void Portrait(Graphics g, RectangleF box, Color ink) =>
            Sheet(g, Centered(box, box.Height * 0.66f, box.Height * 0.9f), ink);

        public static void Landscape(Graphics g, RectangleF box, Color ink) =>
            Sheet(g, Centered(box, box.Width, box.Width * 0.7f), ink);

        public static void NoMargin(Graphics g, RectangleF box, Color ink)
        {
            using var pen = new Pen(ink, box.Width / 12);
            var frame = Inset(box, pen.Width / 2);
            g.DrawRectangle(pen, frame.X, frame.Y, frame.Width, frame.Height);
            Picture(g, Inset(frame, pen.Width * 1.2f), ink);
        }

        public static void SmallMargin(Graphics g, RectangleF box, Color ink) => WithMargin(g, box, ink, 0.18f);

        public static void BigMargin(Graphics g, RectangleF box, Color ink) => WithMargin(g, box, ink, 0.3f);

        /// <summary>A dotted page edge with a framed picture set in from it.</summary>
        private static void WithMargin(Graphics g, RectangleF box, Color ink, float margin)
        {
            using (var dots = new Pen(ink, box.Width / 24) { DashStyle = DashStyle.Dot })
            {
                var page = Inset(box, dots.Width);
                g.DrawRectangle(dots, page.X, page.Y, page.Width, page.Height);
            }
            using var pen = new Pen(ink, box.Width / 16);
            var frame = Inset(box, box.Width * margin);
            g.DrawRectangle(pen, frame.X, frame.Y, frame.Width, frame.Height);
            Picture(g, Inset(frame, pen.Width * 1.5f), ink);
        }

        private static void Sheet(Graphics g, RectangleF sheet, Color ink)
        {
            using var pen = new Pen(ink, sheet.Height / 11);
            var edge = Inset(sheet, pen.Width / 2);
            g.DrawRoundedRectangle(pen, edge, new SizeF(pen.Width, pen.Width));
        }

        /// <summary>Two hills and a sun, the usual sign for a picture.</summary>
        private static void Picture(Graphics g, RectangleF area, Color ink)
        {
            using var brush = new SolidBrush(ink);
            float x = area.X, y = area.Y, w = area.Width, h = area.Height;
            g.FillPolygon(brush, new[]
            {
                new PointF(x, y + h), new PointF(x + w * 0.38f, y + h * 0.35f), new PointF(x + w * 0.6f, y + h * 0.7f),
                new PointF(x + w * 0.75f, y + h * 0.5f), new PointF(x + w, y + h),
            });
            float sun = w * 0.2f;
            g.FillEllipse(brush, x + w * 0.68f, y + h * 0.08f, sun, sun);
        }

        private static RectangleF Centered(RectangleF box, float width, float height) =>
            new(box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2, width, height);

        private static RectangleF Inset(RectangleF r, float by) => RectangleF.Inflate(r, -by, -by);
    }

    /// <summary>One page of the result, drawn with the current layout: the page, the picture on it, its number and file name.</summary>
    private sealed class PageTile : Control
    {
        private readonly Func<ImagePdfOptions> _options;
        private readonly ToolTip _tips;
        private int _number;
        private bool _selected;
        private bool _overRemove;

        public PictureFile Picture { get; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Number
        {
            get => _number;
            set { if (_number != value) { _number = value; Invalidate(); } }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => _selected;
            set { _selected = value; Invalidate(); }
        }

        public PageTile(PictureFile picture, Func<ImagePdfOptions> options, ToolTip tips)
        {
            Picture = picture;
            _options = options;
            _tips = tips;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_selected ? Theme.AccentTint : Theme.Surface);
            int pad = LogicalToDeviceUnits(8);
            int captionHeight = LogicalToDeviceUnits(42);
            var area = new Rectangle(pad, pad, Width - 2 * pad, Height - 2 * pad - captionHeight);

            var (page, place) = _options().Layout(Picture.Size);
            float scale = Math.Min(area.Width / page.Width, area.Height / page.Height);
            var paper = new RectangleF(area.X + (area.Width - page.Width * scale) / 2, area.Y + (area.Height - page.Height * scale) / 2,
                page.Width * scale, page.Height * scale);

            using (var shadow = new SolidBrush(Theme.Border))
                g.FillRectangle(shadow, paper.X + 2, paper.Y + 2, paper.Width, paper.Height);
            g.FillRectangle(Brushes.White, paper);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(Picture.Thumbnail, new RectangleF(paper.X + place.X * scale, paper.Y + place.Y * scale, place.Width * scale, place.Height * scale));
            using (var edge = new Pen(Theme.Border))
                g.DrawRectangle(edge, paper.X, paper.Y, paper.Width, paper.Height);

            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            int line = captionHeight / 2;
            var top = new Rectangle(pad, Height - pad - captionHeight, Width - 2 * pad, line);
            var bottom = new Rectangle(pad, top.Bottom, Width - 2 * pad, line);
            TextRenderer.DrawText(g, Strings.PageCaption(_number), Font, top, Theme.Ink, flags);
            TextRenderer.DrawText(g, Path.GetFileName(Picture.FilePath), Font, bottom, Theme.Muted, flags);

            if (_selected)
            {
                using var border = new Pen(Theme.Accent, LogicalToDeviceUnits(2)) { Alignment = PenAlignment.Inset };
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            DrawRemoveButton(g);
        }

        // ---- The small × in the top corner that removes the page ----------
        private Rectangle RemoveButton
        {
            get
            {
                int size = LogicalToDeviceUnits(24), inset = LogicalToDeviceUnits(4);
                return new Rectangle(Width - size - inset, inset, size, size);
            }
        }

        public bool OnRemoveButton(Point point)
        {
            var button = RemoveButton;
            button.Inflate(LogicalToDeviceUnits(2), LogicalToDeviceUnits(2));   // a little easier to hit
            return button.Contains(point);
        }

        private void DrawRemoveButton(Graphics g)
        {
            var button = RemoveButton;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fill = new SolidBrush(_overRemove ? Theme.Danger : Color.White))
                g.FillEllipse(fill, button);
            if (!_overRemove)
                using (var edge = new Pen(Theme.Border))
                    g.DrawEllipse(edge, button);
            float arm = button.Width * 0.2f;
            float cx = button.X + button.Width / 2f, cy = button.Y + button.Height / 2f;
            using var cross = new Pen(_overRemove ? Color.White : Theme.Ink, LogicalToDeviceUnits(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(cross, cx - arm, cy - arm, cx + arm, cy + arm);
            g.DrawLine(cross, cx - arm, cy + arm, cx + arm, cy - arm);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            SetOverRemove(OnRemoveButton(e.Location));
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            SetOverRemove(false);
            base.OnMouseLeave(e);
        }

        private void SetOverRemove(bool over)
        {
            if (_overRemove == over) return;
            _overRemove = over;
            _tips.SetToolTip(this, over ? Strings.RemoveImage : null);
            Invalidate(RemoveButton);
        }
    }

    /// <summary>The empty page after the others: a "+" that asks for more pictures. Pictures can be dropped on it too.</summary>
    private sealed class AddTile : Control
    {
        private bool _hover;

        public AddTile()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color accent = _hover || Focused ? Theme.Accent : Theme.Muted;
            int pad = LogicalToDeviceUnits(8);
            float radius = LogicalToDeviceUnits(8);
            var card = new RectangleF(pad, pad, Width - 2 * pad - 1, Height - 2 * pad - 1);
            using (var fill = new SolidBrush(_hover ? Theme.AccentTint : Color.White))
                g.FillRoundedRectangle(fill, card, new SizeF(radius, radius));
            using (var edge = new Pen(_hover || Focused ? Theme.Accent : Theme.Border, LogicalToDeviceUnits(2)) { DashStyle = DashStyle.Dash })
                g.DrawRoundedRectangle(edge, card, new SizeF(radius, radius));

            float circle = LogicalToDeviceUnits(52);
            int textHeight = LogicalToDeviceUnits(44);
            float cx = Width / 2f, cy = card.Y + (card.Height - textHeight) / 2f;
            using (var ring = new SolidBrush(accent))
                g.FillEllipse(ring, cx - circle / 2, cy - circle / 2, circle, circle);
            float arm = circle * 0.24f;
            using (var plus = new Pen(Color.White, LogicalToDeviceUnits(4)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(plus, cx - arm, cy, cx + arm, cy);
                g.DrawLine(plus, cx, cy - arm, cx, cy + arm);
            }

            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            var text = new Rectangle(pad * 2, (int)(cy + circle / 2 + pad), Width - 4 * pad, textHeight);
            TextRenderer.DrawText(g, Text, Font, text, _hover || Focused ? Theme.Accent : Theme.Ink, flags);
        }
    }
}
