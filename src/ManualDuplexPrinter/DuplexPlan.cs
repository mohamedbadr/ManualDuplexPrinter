using System.Text.Json;

namespace ManualDuplexPrinter;

/// <summary>Which pages go on each pass of a manual duplex job.</summary>
public sealed class DuplexPlan
{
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
    /// When reverseForArabic is true, both passes run in the mirrored order,
    /// which matches right-to-left documents. Confirm with the test print first.
    /// </summary>
    public static DuplexPlan Build(int totalPages, bool reverseForArabic)
    {
        var odds = Enumerable.Range(1, totalPages).Where(p => p % 2 == 1).ToList();
        var evens = Enumerable.Range(1, totalPages).Where(p => p % 2 == 0).ToList();

        if (!reverseForArabic)
        {
            evens.Reverse();
            return new DuplexPlan(odds, evens);
        }

        odds.Reverse();
        return new DuplexPlan(odds, evens);
    }
}

/// <summary>Saved progress so a stopped job can resume after restarting the app.</summary>
public sealed class JobState
{
    public string FilePath { get; set; } = "";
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
