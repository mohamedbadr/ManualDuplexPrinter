using System.Drawing;
using System.Text.Json;

namespace ManualDuplexPrinter;

/// <summary>Which pages go on each pass of a manual duplex job.</summary>
public sealed class DuplexPlan
{
    /// <summary>A pass entry that feeds a sheet through without printing a page on it.</summary>
    public const int Blank = 0;

    /// <summary>Pass 1: front sides (odd pages).</summary>
    public List<int> FrontPass { get; }

    /// <summary>Pass 2: back sides (even pages), printed after you flip the stack.</summary>
    public List<int> BackPass { get; }

    private DuplexPlan(List<int> front, List<int> back)
    {
        FrontPass = front;
        BackPass = back;
    }

    /// <summary>
    /// Standard long-edge plan: odd pages ascending, then even pages descending.
    /// With an odd page count the last sheet has no back but is fed first in pass 2,
    /// so that pass starts with a blank.
    /// The document language does not change this: page n lands on the same sheet in any language.
    /// When reverse is true (a manual override, off by default), both passes run in the mirrored
    /// order, which makes the finished stack come out in the opposite order.
    /// </summary>
    public static DuplexPlan Build(int totalPages, bool reverse)
    {
        var odds = Enumerable.Range(1, totalPages).Where(p => p % 2 == 1).ToList();
        var evens = Enumerable.Range(1, totalPages).Where(p => p % 2 == 0).ToList();

        if (!reverse)
        {
            evens.Reverse();
            if (evens.Count > 0 && odds.Count > evens.Count) evens.Insert(0, Blank);
            return new DuplexPlan(odds, evens);
        }

        odds.Reverse();
        return new DuplexPlan(odds, evens);
    }

    /// <summary>
    /// The finished sheets in reading order, assuming the sheet printed last in pass 1
    /// is fed first in pass 2.
    /// </summary>
    public IReadOnlyList<(int Front, int Back)> Sheets()
    {
        var fed = Enumerable.Reverse(FrontPass).ToList();
        return fed.Select((front, i) => (Front: front, Back: i < BackPass.Count ? BackPass[i] : Blank))
                  .OrderBy(sheet => sheet.Front)
                  .ToList();
    }
}

/// <summary>Where a PDF page goes on the paper. Shared by printing and preview.</summary>
public static class PageLayout
{
    /// <summary>
    /// Centres the page on the paper at its real size, shrinking it only if it is larger
    /// than the paper. Both sizes must use the same unit.
    /// </summary>
    public static RectangleF Place(SizeF page, SizeF paper)
    {
        float ratio = Math.Min(1f, Math.Min(paper.Width / page.Width, paper.Height / page.Height));
        float width = page.Width * ratio;
        float height = page.Height * ratio;
        return new RectangleF((paper.Width - width) / 2, (paper.Height - height) / 2, width, height);
    }
}

/// <summary>Saved progress so a stopped job can resume after restarting the app.</summary>
public sealed class JobState
{
    public string FilePath { get; set; } = "";
    /// <summary>When the file was last changed. Null in a state saved by an older version.</summary>
    public DateTime? FileModified { get; set; }
    public int TotalPages { get; set; }
    public bool ArabicOrder { get; set; }
    public bool FrontPassDone { get; set; }
    public bool BackPassDone { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.Now;

    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     "ManualDuplexPrinter");

    private static readonly string FilePathOnDisk = Path.Combine(Folder, "job-state.json");

    public static JobState Load()
    {
        try
        {
            if (!File.Exists(FilePathOnDisk)) return null;
            return JsonSerializer.Deserialize<JobState>(File.ReadAllText(FilePathOnDisk));
        }
        catch
        {
            return null;
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        SavedAt = DateTime.Now;
        File.WriteAllText(FilePathOnDisk, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static void Clear()
    {
        try { if (File.Exists(FilePathOnDisk)) File.Delete(FilePathOnDisk); }
        catch { /* ignore */ }
    }

    public bool IsComplete => FrontPassDone && BackPassDone;
}
