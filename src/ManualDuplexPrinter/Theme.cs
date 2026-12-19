using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>The colours and control styles shared by the app's windows.</summary>
public static class Theme
{
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);
    public static readonly Color AccentDark = Color.FromArgb(30, 58, 138);
    public static readonly Color AccentTint = Color.FromArgb(239, 246, 255);
    public static readonly Color AccentSoft = Color.FromArgb(191, 219, 254);
    public static readonly Color Ink = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Border = Color.FromArgb(209, 213, 219);
    public static readonly Color Surface = Color.FromArgb(249, 250, 251);
    public static readonly Color Disabled = Color.FromArgb(229, 231, 235);
    public static readonly Color Danger = Color.FromArgb(220, 38, 38);

    /// <summary>The blue band behind a window's title.</summary>
    public static void PaintHeader(Control header, PaintEventArgs e)
    {
        if (header.Width == 0 || header.Height == 0) return;
        using var brush = new LinearGradientBrush(header.ClientRectangle, Accent, AccentDark, 60f);
        e.Graphics.FillRectangle(brush, header.ClientRectangle);
    }

    /// <summary>A filled button for the main action. Turns grey while disabled.</summary>
    public static void Primary(Button button)
    {
        Flat(button);
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentDark;
        void Apply()
        {
            button.BackColor = button.Enabled ? Accent : Disabled;
            button.ForeColor = button.Enabled ? Color.White : Muted;
        }
        button.EnabledChanged += (_, _) => Apply();
        Apply();
    }

    /// <summary>An outlined button for every other action.</summary>
    public static void Secondary(Button button)
    {
        Flat(button);
        button.BackColor = Color.White;
        button.ForeColor = Ink;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = AccentTint;
    }

    private static void Flat(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
    }

    /// <summary>A white menu bar with the accent colour for the highlighted item.</summary>
    public static ToolStripRenderer MenuRenderer() => new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };

    private sealed class MenuColors : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => Color.White;
        public override Color MenuStripGradientEnd => Color.White;
        public override Color MenuItemSelected => AccentTint;
        public override Color MenuItemBorder => AccentSoft;
        public override Color MenuItemSelectedGradientBegin => AccentTint;
        public override Color MenuItemSelectedGradientEnd => AccentTint;
        public override Color MenuItemPressedGradientBegin => AccentTint;
        public override Color MenuItemPressedGradientEnd => AccentTint;
        public override Color MenuBorder => Border;
        public override Color ToolStripDropDownBackground => Color.White;
        public override Color ImageMarginGradientBegin => Color.White;
        public override Color ImageMarginGradientMiddle => Color.White;
        public override Color ImageMarginGradientEnd => Color.White;
    }
}
