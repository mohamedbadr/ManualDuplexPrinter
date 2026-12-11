using System.Drawing;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ManualDuplexPrinter;

/// <summary>
/// Reads and renders PDF pages using the built-in Windows PDF engine (Windows.Data.Pdf).
/// No Adobe software and no third-party native libraries are required.
/// </summary>
public sealed class PdfPageRenderer : IDisposable
{
    private PdfDocument _doc;

    public int PageCount => (int)_doc.PageCount;

    private PdfPageRenderer(PdfDocument doc)
    {
        _doc = doc;
    }

    /// <summary>Opens a PDF. Runs on a worker thread so the UI never blocks on WinRT.</summary>
    public static Task<PdfPageRenderer> OpenAsync(string path)
    {
        return Task.Run(async () =>
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(path);
            PdfDocument doc = await PdfDocument.LoadFromFileAsync(file);
            return new PdfPageRenderer(doc);
        });
    }

    /// <summary>
    /// Renders a 1-based page to a bitmap at the given DPI.
    /// Safe to call from the UI thread; the work happens on a worker thread.
    /// </summary>
    public Bitmap RenderPage(int pageNumber, int dpi)
    {
        return Task.Run(() => RenderPageAsync(pageNumber, dpi)).GetAwaiter().GetResult();
    }

    private async Task<Bitmap> RenderPageAsync(int pageNumber, int dpi)
    {
        using PdfPage page = _doc.GetPage((uint)(pageNumber - 1));

        // Page.Size is in device-independent units (1/96 inch).
        double scale = dpi / 96.0;
        uint width = (uint)Math.Max(1, Math.Round(page.Size.Width * scale));
        uint height = (uint)Math.Max(1, Math.Round(page.Size.Height * scale));

        var options = new PdfPageRenderOptions
        {
            DestinationWidth = width,
            DestinationHeight = height
        };

        using var stream = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(stream, options);
        stream.Seek(0);

        using var netStream = stream.AsStreamForRead();
        using var memory = new MemoryStream();
        await netStream.CopyToAsync(memory);
        memory.Position = 0;

        // GDI+ keeps the source stream alive, so copy into an independent bitmap.
        using var decoded = new Bitmap(memory);
        return new Bitmap(decoded);
    }

    public void Dispose()
    {
        _doc = null;
    }
}
