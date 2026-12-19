using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>The "What's new" window: the new features of the given versions, newest first.</summary>
public sealed class WhatsNewForm : Form
{
    public WhatsNewForm(IReadOnlyList<WhatsNewRelease> releases)
    {
        Text = Strings.WhatsNewTitle;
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
        AutoScroll = true;   // for many versions or short screens
        MaximumSize = Screen.PrimaryScreen.WorkingArea.Size;

        var close = new Button
        {
            Text = Strings.WhatsNewClose,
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

        foreach (var release in releases)
        {
            page.Controls.Add(new Label
            {
                Text = Strings.Version(release.Version.ToString(3)),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = Theme.AccentDark,
                Font = new Font("Segoe UI Semibold", 10f),
                Margin = new Padding(Px(24), Px(10), Px(24), 0),
            });
            foreach (var item in release.Items)
                page.Controls.Add(Item(item));
        }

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
            Margin = new Padding(0, 0, 0, Px(4)),
        };
        header.Paint += (_, e) => Theme.PaintHeader(header, e);
        header.Controls.Add(new Label
        {
            Text = Strings.WhatsNewTitle,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI Semibold", 17f),
        });
        header.Controls.Add(new Label
        {
            Text = Strings.WhatsNewSubtitle,
            AutoSize = true,
            MaximumSize = new Size(Px(490), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.AccentSoft,
            BackColor = Color.Transparent,
        });
        return header;
    }

    /// <summary>One feature: its picture beside its name and explanation.</summary>
    private Control Item(WhatsNewItem item)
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
            Text = item.Icon,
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
            Text = item.Title,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI Semibold", 11f),
        }, 1, 0);
        row.Controls.Add(new Label
        {
            Text = item.Text,
            AutoSize = true,
            MaximumSize = new Size(Px(430), 0),
            MinimumSize = new Size(Px(430), 0),
            Anchor = AnchorStyles.Left,
            ForeColor = Theme.Muted,
        }, 1, 1);
        return row;
    }
}
