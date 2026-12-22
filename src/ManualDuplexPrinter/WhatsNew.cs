namespace ManualDuplexPrinter;

/// <summary>One new feature: a picture (a character of the Segoe MDL2 Assets font), a name and an explanation.</summary>
public sealed record WhatsNewItem(string Icon, string Title, string Text);

/// <summary>The new features of one version.</summary>
public sealed record WhatsNewRelease(Version Version, WhatsNewItem[] Items);

/// <summary>
/// The new features of each version, shown once after an update and from the menu.
/// Add an entry for the next version before running installer/build.ps1, which raises the
/// version's last number; the texts themselves are in <see cref="Strings"/>.
/// </summary>
public static class WhatsNew
{
    /// <summary>Every version with notes, newest first. Built on each call, in the current interface language.</summary>
    public static WhatsNewRelease[] Releases =>
    [
        new(new Version(1, 0, 7),
        [
            new("\uE749", Strings.WhatsNewFacingTitle, Strings.WhatsNewFacingText),
            new("\uE8CB", Strings.WhatsNewArabicOrderTitle, Strings.WhatsNewArabicOrderText),
        ]),
        new(new Version(1, 0, 6),
        [
            new("\uE8B9", Strings.WhatsNewImagesTitle, Strings.WhatsNewImagesText),
            new("\uE71E", Strings.WhatsNewDeletePreviewTitle, Strings.WhatsNewDeletePreviewText),
        ]),
    ];

    /// <summary>The running app's version, as major.minor.build.</summary>
    public static Version Current
    {
        get
        {
            var v = typeof(WhatsNew).Assembly.GetName().Version ?? new Version(0, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
        }
    }

    /// <summary>
    /// What to show at startup, given the version last seen (from settings, null if none was saved).
    /// Nothing on a first install. With no saved version (an update from a version before this
    /// window existed), only the running version's notes; otherwise every version since the one last seen.
    /// </summary>
    public static WhatsNewRelease[] ForStartup(string lastSeen, bool firstRun)
    {
        if (firstRun) return [];
        var current = Current;
        if (!Version.TryParse(lastSeen, out var seen))
            return Releases.Where(r => r.Version == current).ToArray();
        return Releases.Where(r => r.Version > seen && r.Version <= current).ToArray();
    }
}
