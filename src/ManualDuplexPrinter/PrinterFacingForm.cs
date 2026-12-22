using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Asks whether a printer puts pages out face down or face up, with a card for each answer.
/// One click on a card answers and closes; <see cref="FaceUp"/> is then set. Cancel, Esc or the
/// close button leave it null.
/// </summary>
public sealed class PrinterFacingForm : Form
{
    public bool? FaceUp { get; private set; }

    /// <param name="printer">The printer's name, shown under the title.</param>
    /// <param name="current">The answer saved for it, highlighted; null if it was never asked.</param>
    public PrinterFacingForm(string printer, bool? current)
    {
        Text = Strings.FacingTitle;
        RightToLeft = Strings.Arabic ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = Strings.Arabic;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        ForeColor = Theme.Ink;
        Font = new Font("Segoe UI", 10f);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var page = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty,
        };
        page.Controls.Add(Header(printer));

        page.Controls.Add(new Label
        {
            Text = Strings.FacingPrompt,
            AutoSize = true,
            MaximumSize = new Size(Px(492), 0),
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI Semibold", 11f),
            Margin = new Padding(Px(24), Px(18), Px(24), Px(12)),
        });

        var faceDown = new FacingCard(Strings.FaceDown, Strings.FaceDownDetail, faceUp: false, selected: current == false);
        var faceUp = new FacingCard(Strings.FaceUp, Strings.FaceUpDetail, faceUp: true, selected: current == true);
        foreach (var card in new[] { faceDown, faceUp })
        {
            card.Size = new Size(Px(238), Px(222));
            card.Click += (_, _) => Answer(((FacingCard)card).IsFaceUp);
        }
        faceDown.Margin = new Padding(0, 0, Px(16), 0);
        faceUp.Margin = Padding.Empty;
        var cards = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(Px(24), 0, Px(24), 0),
        };
        cards.Controls.AddRange(new Control[] { faceDown, faceUp });
        page.Controls.Add(cards);

        page.Controls.Add(new Label
        {
            Text = Strings.FacingNote,
            AutoSize = true,
            MaximumSize = new Size(Px(492), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.Muted,
            Margin = new Padding(Px(24), Px(14), Px(24), 0),
        });

        var cancel = new Button
        {
            Text = Strings.Cancel,
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            MinimumSize = new Size(Px(108), Px(36)),
            Padding = new Padding(Px(10), 0, Px(10), 0),
            Anchor = AnchorStyles.Right,
            Margin = new Padding(Px(24), Px(16), Px(24), Px(20)),
        };
        Theme.Secondary(cancel);
        CancelButton = cancel;
        page.Controls.Add(cancel);

        Controls.Add(page);
        // Keyboard focus starts on the saved answer, or on face down, the common case.
        ActiveControl = current == true ? faceUp : faceDown;
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    private void Answer(bool faceUp)
    {
        FaceUp = faceUp;
        DialogResult = DialogResult.OK;
    }

    /// <summary>The coloured band with the question and the printer's name.</summary>
    private Control Header(string printer)
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoSize = true,
            Padding = new Padding(Px(24), Px(14), Px(24), Px(14)),
            Margin = Padding.Empty,
        };
        header.Paint += (_, e) => Theme.PaintHeader(header, e);
        header.Controls.Add(new Label
        {
            Text = Strings.FacingTitle,
            AutoSize = true,
            MaximumSize = new Size(Px(492), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI Semibold", 15f),
        });
        header.Controls.Add(new Label
        {
            Text = printer,
            AutoSize = true,
            MaximumSize = new Size(Px(492), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.AccentSoft,
            BackColor = Color.Transparent,
            UseMnemonic = false,
        });
        return header;
    }

    /// <summary>
    /// One answer: a drawing of a sheet lying in the output tray, the answer's name and a line on
    /// how to recognise it. The saved answer has an accent edge and a tick.
    /// </summary>
    private sealed class FacingCard : Button
    {
        private readonly string _detail;
        private Font _titleFont;
        private Font _tickFont;
        private bool _hover;
        private bool _pressed;

        public bool IsFaceUp { get; }
        private readonly bool Selected;   // the answer saved for this printer

        public FacingCard(string title, string detail, bool faceUp, bool selected)
        {
            Text = title;
            _detail = detail;
            IsFaceUp = faceUp;
            Selected = selected;
            AccessibleName = title;
            AccessibleDescription = detail;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnFontChanged(EventArgs e)
        {
            _titleFont?.Dispose();
            _titleFont = null;
            base.OnFontChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool active = _hover || _pressed || Focused;
            Color fill = _pressed ? Theme.AccentTint : Selected || _hover ? Theme.AccentTint : Color.White;
            Color edge = Selected || _pressed ? Theme.Accent : active ? Theme.AccentSoft : Theme.Border;
            float width = LogicalToDeviceUnits(Selected ? 2 : 1);
            float radius = LogicalToDeviceUnits(10);

            var card = new RectangleF(width / 2, width / 2, Width - width - 1, Height - width - 1);
            using (var brush = new SolidBrush(fill)) g.FillRoundedRectangle(brush, card, new SizeF(radius, radius));
            using (var pen = new Pen(edge, width)) g.DrawRoundedRectangle(pen, card, new SizeF(radius, radius));

            int pad = LogicalToDeviceUnits(16);
            var art = new RectangleF(pad, pad, Width - 2 * pad, LogicalToDeviceUnits(104));
            DrawTray(g, art, IsFaceUp);

            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            _titleFont ??= new Font("Segoe UI Semibold", 11.5f);
            int titleTop = (int)art.Bottom + LogicalToDeviceUnits(12);
            int titleHeight = TextRenderer.MeasureText(g, Text, _titleFont).Height;
            TextRenderer.DrawText(g, Text, _titleFont, new Rectangle(pad, titleTop, Width - 2 * pad, titleHeight),
                Selected ? Theme.AccentDark : Theme.Ink, flags);
            int detailTop = titleTop + titleHeight + LogicalToDeviceUnits(2);
            TextRenderer.DrawText(g, _detail, Font, new Rectangle(pad, detailTop, Width - 2 * pad, Height - detailTop - pad),
                Theme.Muted, flags);

            if (Selected)
            {
                // A tick in the top corner on the reading side's end, for the saved answer.
                _tickFont ??= new Font("Segoe MDL2 Assets", 9f);
                int size = LogicalToDeviceUnits(20);
                int inset = LogicalToDeviceUnits(10);
                int x = RightToLeft == RightToLeft.Yes ? inset : Width - inset - size;
                var badge = new Rectangle(x, inset, size, size);
                using (var brush = new SolidBrush(Theme.Accent)) g.FillEllipse(brush, badge);
                TextRenderer.DrawText(g, "\uE73E", _tickFont, badge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            if (Focused && ShowFocusCues)
            {
                var ring = RectangleF.Inflate(card, -LogicalToDeviceUnits(4), -LogicalToDeviceUnits(4));
                using var pen = new Pen(Theme.Accent, LogicalToDeviceUnits(1)) { DashStyle = DashStyle.Dot };
                g.DrawRoundedRectangle(pen, ring, new SizeF(radius - 3, radius - 3));
            }
        }

        /// <summary>
        /// A sheet lying on the output tray, seen from above. Face up shows the printed lines with the
        /// blank back in its turned-up corner; face down shows the blank back with the print in the corner.
        /// </summary>
        private void DrawTray(Graphics g, RectangleF area, bool faceUp)
        {
            float u = area.Height / 104f;   // drawing unit

            // The tray: a soft rounded bed under the sheet.
            var tray = new RectangleF(area.X + area.Width / 2 - 66 * u, area.Bottom - 22 * u, 132 * u, 18 * u);
            using (var bed = new SolidBrush(Theme.Disabled)) g.FillRoundedRectangle(bed, tray, new SizeF(6 * u, 6 * u));

            // The sheet, portrait, its bottom resting in the tray, with a soft offset shadow.
            float w = 68 * u, h = 88 * u;
            var sheet = new RectangleF(area.X + (area.Width - w) / 2, area.Bottom - 12 * u - h, w, h);
            float fold = 20 * u;
            bool rtl = RightToLeft == RightToLeft.Yes;

            PointF[] Outline(RectangleF r) => rtl
                ? [new(r.Left + fold, r.Bottom), new(r.Left, r.Bottom - fold), new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom)]
                : [new(r.Left, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom - fold), new(r.Right - fold, r.Bottom), new(r.Left, r.Bottom)];

            var shadow = sheet;
            shadow.Offset(0, 3 * u);
            using (var soft = new SolidBrush(Color.FromArgb(28, Theme.AccentDark))) g.FillPolygon(soft, Outline(shadow));
            using (var paper = new SolidBrush(Color.White)) g.FillPolygon(paper, Outline(sheet));

            using var line = new SolidBrush(Theme.Ink);
            using var accent = new SolidBrush(Theme.Accent);
            if (faceUp)
            {
                // Printed side on top: a heading bar and lines of text.
                float x = sheet.X + 10 * u, y = sheet.Y + 12 * u, full = w - 20 * u;
                g.FillRoundedRectangle(accent, new RectangleF(rtl ? sheet.Right - 10 * u - full * 0.55f : x, y, full * 0.55f, 6 * u), new SizeF(3 * u, 3 * u));
                float[] lengths = [1f, 0.9f, 1f, 0.7f, 0.85f];
                using var text = new SolidBrush(Theme.Muted);
                for (int i = 0; i < lengths.Length; i++)
                {
                    float length = (i == lengths.Length - 1 ? 0.5f : lengths[i]) * full;
                    float lineY = y + (14 + i * 9) * u;
                    if (lineY + 3 * u > sheet.Bottom - fold - 2 * u) break;
                    g.FillRoundedRectangle(text, new RectangleF(rtl ? sheet.Right - 10 * u - length : x, lineY, length, 3.5f * u), new SizeF(1.75f * u, 1.75f * u));
                }
            }

            using (var border = new Pen(faceUp ? Theme.Border : Theme.Muted, 1.2f * u)) g.DrawPolygon(border, Outline(sheet));

            // The turned-up corner shows the other side.
            PointF corner = rtl ? new(sheet.Left, sheet.Bottom) : new(sheet.Right, sheet.Bottom);
            float dir = rtl ? 1 : -1;
            PointF[] flap =
            [
                new(corner.X, corner.Y - fold),
                new(corner.X + dir * fold, corner.Y),
                new(corner.X + dir * fold, corner.Y - fold),
            ];
            using (var flapFill = new SolidBrush(faceUp ? Theme.Surface : Color.White)) g.FillPolygon(flapFill, flap);
            if (!faceUp)
            {
                // A glimpse of print on the underside, set from the flap's square corner.
                float squareX = corner.X + dir * fold;
                for (int i = 0; i < 2; i++)
                {
                    float ly = corner.Y - fold + (4 + i * 5) * u;
                    float length = (i == 0 ? 10 : 5) * u;
                    float lx = rtl ? squareX - 3 * u - length : squareX + 3 * u;
                    g.FillRectangle(line, new RectangleF(lx, ly, length, 2.2f * u));
                }
            }
            using (var flapEdge = new Pen(faceUp ? Theme.Border : Theme.Muted, 1.2f * u) { LineJoin = LineJoin.Round })
                g.DrawPolygon(flapEdge, flap);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont?.Dispose();
                _tickFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
