using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>What the app is, its version and who made it.</summary>
public sealed class AboutForm : Form
{
    private const string Developer = "Mohamed Badr";
    private const string Email = "eng.ma.badr@gmail.com";


    public AboutForm()
    {
        Text = Strings.AboutTitle;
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

        var close = new Button
        {
            Text = Strings.CloseTitle,
            DialogResult = DialogResult.OK,

            Size = new Size(Px(120), Px(36)),
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, Px(6), 0, Px(20)),
        };
        Theme.Primary(close);
        AcceptButton = close;
        CancelButton = close;

        var page = Column(Color.White);
        page.Controls.Add(Header());

        var description = Line(Strings.AboutDescription, Theme.Ink);
        description.Margin = new Padding(Px(28), Px(20), Px(28), Px(12));
        page.Controls.Add(description);

        foreach (string feature in new[] { Strings.FeatureLanguages, Strings.FeaturePreview, Strings.FeaturePrinters })
            page.Controls.Add(Line("✓  " + feature, Theme.Muted));

        page.Controls.Add(new Panel
        {
            Height = 1,
            Width = Px(320),
            BackColor = Theme.Disabled,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, Px(18), 0, Px(14)),
        });

        page.Controls.Add(Line(Strings.DevelopedBy, Theme.Muted));
        var name = Line(Developer, Theme.Ink);
        name.Font = new Font("Segoe UI Semibold", 12f);
        page.Controls.Add(name);
        page.Controls.Add(EmailLink());

        var copyright = Line($"© 2026 {Developer}", Theme.Muted);
        copyright.RightToLeft = RightToLeft.No;   // otherwise Arabic shows it back to front
        copyright.Font = new Font("Segoe UI", 8.5f);
        copyright.Margin = new Padding(0, Px(16), 0, Px(4));
        page.Controls.Add(copyright);
        page.Controls.Add(close);

        Controls.Add(page);
    }

    private int Px(int value) => LogicalToDeviceUnits(value);

    private TableLayoutPanel Column(Color back) => new()
    {
        ColumnCount = 1,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(Px(440), 0),
        BackColor = back,
        Margin = Padding.Empty,
    };

    /// <summary>A centred line of text that wraps if it is too long.</summary>
    private Label Line(string text, Color color) => new()
    {
        Text = text,
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoSize = true,
        MaximumSize = new Size(Px(384), 0),
        Anchor = AnchorStyles.None,
        TextAlign = ContentAlignment.MiddleCenter,
        Margin = new Padding(0, Px(2), 0, Px(2)),
    };

    /// <summary>The coloured band with the icon, name and version.</summary>
    private Control Header()
    {
        var header = Column(Theme.Accent);
        header.Padding = new Padding(0, Px(24), 0, Px(18));
        header.Paint += (_, e) => Theme.PaintHeader(header, e);

        using (var stream = typeof(AboutForm).Assembly.GetManifestResourceStream("app.ico"))
        using (var icon = new Icon(stream, 256, 256))
        {
            header.Controls.Add(new PictureBox
            {
                Image = icon.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(Px(96), Px(96)),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.None,
            });
        }

        var title = Line(Strings.AppTitle, Color.White);
        title.Font = new Font("Segoe UI Semibold", 17f);
        title.Margin = new Padding(0, Px(10), 0, 0);
        header.Controls.Add(title);

        var version = typeof(AboutForm).Assembly.GetName().Version;
        header.Controls.Add(Line(Strings.Version(version.ToString(3)), Theme.AccentSoft));
        return header;
    }

    private LinkLabel EmailLink()
    {
        var link = new LinkLabel
        {
            Text = Email,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            RightToLeft = RightToLeft.No,
            LinkColor = Theme.Accent,
            ActiveLinkColor = Theme.AccentDark,
            LinkBehavior = LinkBehavior.HoverUnderline,
        };
        link.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("mailto:" + Email) { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                // No mail program is set up; leave the address ready to paste.
                Clipboard.SetText(Email);
                Dialogs.Warn(this, Strings.AboutTitle, Strings.EmailCopied);
            }
        };
        return link;
    }
}
