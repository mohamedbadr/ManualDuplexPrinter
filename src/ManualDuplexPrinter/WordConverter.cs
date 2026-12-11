using System.Runtime.InteropServices;

namespace ManualDuplexPrinter;

/// <summary>
/// Turns a Word document into a PDF using the Microsoft Word installed on this computer, so the
/// pages break and look as they do in Word. From there it is handled like any other PDF.
/// </summary>
public static class WordConverter
{
    private const int NoAlerts = 0;          // wdAlertsNone
    private const int AllAlerts = -1;        // wdAlertsAll
    private const int DisableMacros = 3;     // msoAutomationSecurityForceDisable
    private const int PdfFormat = 17;        // wdExportFormatPDF

    /// <summary>True if the file name is that of a Word document.</summary>
    public static bool Handles(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".docx" or ".doc" or ".docm";

    /// <summary>Why the file cannot be used, or null if it looks like a Word document.</summary>
    public static string Check(string path)
    {
        string name = Path.GetFileName(path);
        if (Directory.Exists(path))
            return Strings.IsFolder(name);

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var head = new byte[8];
            var start = head.AsSpan(0, stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false));
            // A .docx is a zip file; a .doc, or a password-protected .docx, an OLE file.
            // Some .doc files are really RTF, which Word opens too.
            bool word = start.StartsWith("PK\u0003\u0004"u8)
                || start.StartsWith(new byte[] { 0xD0, 0xCF, 0x11, 0xE0 })
                || start.StartsWith("{\\rtf"u8);
            if (!word) return Strings.NotWordContent(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Strings.CouldNotRead(name, ex.Message);
        }
        return null;
    }

    /// <summary>
    /// The document as PDF bytes. The file itself is not changed. Runs on its own STA thread, which
    /// is not a background one: if the window is closed meanwhile, Word is still shut down properly.
    /// </summary>
    public static Task<byte[]> ToPdfAsync(string path)
    {
        var result = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            string pdf = Path.Combine(Path.GetTempPath(), $"ManualDuplexPrinter-{Guid.NewGuid():N}.pdf");
            try
            {
                Export(Path.GetFullPath(path), pdf);
                result.SetResult(File.ReadAllBytes(pdf));
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
            finally
            {
                try { File.Delete(pdf); }
                catch { /* left in the temp folder */ }
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }

    private static void Export(string source, string target)
    {
        Type type = Type.GetTypeFromProgID("Word.Application")
            ?? throw new InvalidOperationException(Strings.WordNeeded);
        dynamic word = Activator.CreateInstance(type);
        try
        {
            word.DisplayAlerts = NoAlerts;
            word.AutomationSecurity = DisableMacros;
            object skip = Type.Missing;
            // Read-only and not in the recent files. The made-up password is ignored by an ordinary
            // document and makes a protected one fail, instead of asking in a window nobody sees.
            dynamic document = word.Documents.Open(source, false, true, false, "?",
                skip, skip, skip, skip, skip, skip, false);
            try
            {
                document.ExportAsFixedFormat(target, PdfFormat);
            }
            finally
            {
                document.Close(false);
            }
        }
        finally
        {
            // A document opened by the user meanwhile can land in this Word; leave it open then.
            if (word.Documents.Count == 0)
            {
                word.Quit(false);
            }
            else
            {
                word.DisplayAlerts = AllAlerts;
                word.Visible = true;
            }
            Marshal.FinalReleaseComObject(word);
        }
    }
}
