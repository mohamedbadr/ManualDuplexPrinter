using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// A small round button showing one icon (a character of the Segoe MDL2 Assets font) in the accent
/// colour: no border, a soft tint under the pointer, a ring for keyboard focus.
/// </summary>
public sealed class IconButton : Button
{
    private bool _hover;
    private bool _pressed;

    public IconButton(string glyph)
    {
        Text = glyph;
        Font = new Font("Segoe MDL2 Assets", 12f);
        Cursor = Cursors.Hand;
        RightToLeft = RightToLeft.No;   // an icon is not mirrored
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float inset = LogicalToDeviceUnits(1);
        var circle = new RectangleF(inset, inset, Width - 2 * inset - 1, Height - 2 * inset - 1);
        if (Enabled && (_hover || _pressed))
        {
            using var fill = new SolidBrush(_pressed ? Theme.AccentSoft : Theme.AccentTint);
            g.FillEllipse(fill, circle);
        }
        if (Enabled && Focused && ShowFocusCues)
        {
            using var ring = new Pen(Theme.Accent, LogicalToDeviceUnits(1));
            g.DrawEllipse(ring, circle);
        }

        Color ink = !Enabled ? Theme.Border : _hover || _pressed ? Theme.AccentDark : Theme.Accent;
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }
}
