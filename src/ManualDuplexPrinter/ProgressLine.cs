using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// A thin progress bar in the accent colour. The Windows one cannot be recoloured.
/// It repaints at once when the value changes, because printing blocks the UI thread.
/// </summary>
public sealed class ProgressLine : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private int _maximum = 100;
    private int _value;
    private int _offset;   // position of the moving segment, in percent
    private ProgressBarStyle _style = ProgressBarStyle.Blocks;

    public ProgressLine()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.ProgressBar;
        _timer.Tick += (_, _) => { _offset = (_offset + 2) % 130; Invalidate(); };
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum
    {
        get => _maximum;
        set { _maximum = Math.Max(1, value); _value = Math.Min(_value, _maximum); Refresh(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set { _value = Math.Clamp(value, 0, _maximum); Refresh(); }
    }

    /// <summary>Marquee shows a moving segment, for work with no known amount.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProgressBarStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            _offset = 0;
            _timer.Enabled = value == ProgressBarStyle.Marquee;
            Refresh();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.Disabled);

        bool moving = _style == ProgressBarStyle.Marquee;
        int width = moving ? Width * 3 / 10 : (int)((long)Width * _value / _maximum);
        int start = moving ? Width * (_offset - 30) / 100 : 0;
        if (width == 0) return;
        if (RightToLeft == RightToLeft.Yes) start = Width - start - width;

        using var brush = new SolidBrush(Theme.Accent);
        e.Graphics.FillRectangle(brush, start, 0, width, Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
