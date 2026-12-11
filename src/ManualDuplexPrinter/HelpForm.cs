using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>The "How to use" window: the steps of a job, each with a picture.</summary>
public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = Strings.HelpTitle;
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
        AutoScroll = true;   // for screens too short to show every step
        MaximumSize = Screen.PrimaryScreen.WorkingArea.Size;

        var close = new Button
        {
            Text = Strings.CloseTitle,
            DialogResult = DialogResult.OK,
            Size = new Size(Px(120), Px(36)),
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, Px(14), 0, Px(18)),
        };
        Theme.Primary(close);
        AcceptButton = close;
        CancelButton = close;

        var page = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty,
        };
        page.Controls.Add(Header());

        // Pictures are characters of the icon font that comes with Windows.
        page.Controls.Add(Step("", Strings.HelpChooseTitle, Strings.HelpChooseText));
        page.Controls.Add(Step("", Strings.HelpCheckTitle, Strings.HelpCheckText));
        page.Controls.Add(Step("", Strings.HelpFrontTitle, Strings.HelpFrontText));
        page.Controls.Add(Step("", Strings.HelpFlipTitle, Strings.HelpFlipText));
        page.Controls.Add(Step("", Strings.HelpBackTitle, Strings.HelpBackText));

        var tip = new Label
        {
            Text = Strings.HelpTip,
            AutoSize = true,
            MaximumSize = new Size(Px(492), 0),
            BackColor = Theme.AccentTint,
            ForeColor = Theme.AccentDark,
            Padding = new Padding(Px(14), Px(10), Px(14), Px(10)),
            Anchor = AnchorStyles.None,
            Margin = new Padding(Px(24), Px(14), Px(24), 0),
        };
        page.Controls.Add(tip);
        page.Controls.Add(close);

        Controls.Add(page);
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    /// <summary>The coloured band with the window's title.</summary>
    private Control Header()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoSize = true,
            Padding = new Padding(Px(24), Px(14), Px(24), Px(14)),
            Margin = new Padding(0, 0, 0, Px(8)),
        };
        header.Paint += (_, e) => Theme.PaintHeader(header, e);
        header.Controls.Add(new Label
        {
            Text = Strings.HelpTitle,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI Semibold", 17f),
        });
        header.Controls.Add(new Label
        {
            Text = Strings.HelpSubtitle,
            AutoSize = true,
            MaximumSize = new Size(Px(490), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.AccentSoft,
            BackColor = Color.Transparent,
        });
        return header;
    }

    /// <summary>One step: its picture beside its name and explanation.</summary>
    private Control Step(string icon, string title, string text)
    {
        var row = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 2,
            AutoSize = true,
            Margin = new Padding(Px(24), Px(8), Px(24), Px(4)),
        };

        var picture = new Label
        {
            Text = icon,
            Font = new Font("Segoe MDL2 Assets", 18f),
            ForeColor = Theme.Accent,
            BackColor = Theme.AccentTint,
            Size = new Size(Px(48), Px(48)),
            TextAlign = ContentAlignment.MiddleCenter,
            RightToLeft = RightToLeft.No,
            Margin = new Padding(0, 0, Px(14), 0),
        };
        row.Controls.Add(picture, 0, 0);
        row.SetRowSpan(picture, 2);

        row.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI Semibold", 11f),
        }, 1, 0);
        row.Controls.Add(new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(Px(430), 0),
            MinimumSize = new Size(Px(430), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.Muted,
        }, 1, 1);
        return row;
    }
}
