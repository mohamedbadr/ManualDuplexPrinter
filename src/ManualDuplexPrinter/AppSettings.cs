using System.Text.Json;

namespace ManualDuplexPrinter;

/// <summary>Choices remembered between runs of the app.</summary>
public sealed class AppSettings
{
    /// <summary>Language of the document being printed (it does not change the page order).</summary>
    public bool Arabic { get; set; } = true;
    public string Printer { get; set; }
    /// <summary>
    /// For each printer name, whether it puts sheets out face up (true) or face down (false).
    /// A printer missing here has not been asked about yet.
    /// </summary>
    public Dictionary<string, bool> FaceUpPrinters { get; set; } = new();
    /// <summary>Language of the app's own labels and messages.</summary>
    public bool ArabicInterface { get; set; }
    public bool ShowLog { get; set; }
    /// <summary>"How to use" opens by itself until this is set.</summary>
    public bool HelpShown { get; set; }
    /// <summary>The version whose "What's new" was last shown (or skipped on a first install), such as "1.0.6".</summary>
    public string LastSeenVersion { get; set; }
    /// <summary>The last layout chosen in "JPG to PDF"; null until one is chosen.</summary>
    public ImagePdfOptions ImagesToPdf { get; set; }

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ManualDuplexPrinter", "settings.json");

    /// <summary>The saved choices, or the defaults if there are none or they cannot be read.</summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember a choice must not stop printing.
        }
    }
}
