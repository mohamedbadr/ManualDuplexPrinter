using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace ManualDuplexPrinter;

public enum NumberPosition { BottomLeft, BottomCenter, BottomRight, TopLeft, TopCenter, TopRight }

public enum NumberFormat { Number, NumberOfTotal, PageNumber, PageNumberOfTotal }

/// <summary>How page numbers are written onto a document.</summary>
public sealed record PageNumberOptions
{
    public NumberPosition Position { get; init; } = NumberPosition.BottomCenter;
    /// <summary>For a book-like layout: even pages get the opposite side.</summary>
    public bool MirrorEvenPages { get; init; }
    /// <summary>Distance from the page edges, in millimetres.</summary>
    public float Margin { get; init; } = 12;
    /// <summary>The number given to <see cref="FromPage"/>.</summary>
    public int FirstNumber { get; init; } = 1;
    public int FromPage { get; init; } = 1;
    public int ToPage { get; init; } = 1;
    public NumberFormat Format { get; init; } = NumberFormat.Number;
    /// <summary>Arabic digits and words instead of English ones.</summary>
    public bool Arabic { get; init; }
    public float FontSize { get; init; } = 12;
    public bool Bold { get; init; }

    /// <summary>What is written on a page, or null if that page gets no number.</summary>
    public string TextFor(int page)
    {
        if (page < FromPage || page > ToPage) return null;
        string number = Digits(FirstNumber + page - FromPage);
        string total = Digits(FirstNumber + ToPage - FromPage);
        return Format switch
        {
            NumberFormat.NumberOfTotal => $"{number} / {total}",
            NumberFormat.PageNumber => Arabic ? $"صفحة {number}" : $"Page {number}",
            NumberFormat.PageNumberOfTotal => Arabic ? $"صفحة {number} من {total}" : $"Page {number} of {total}",
            _ => number,
        };
    }

    private string Digits(int value) => Arabic
        ? string.Concat(value.ToString().Select(c => (char)('٠' + (c - '0'))))
        : value.ToString();
}

public enum ColorMode { Grayscale, BlackAndWhite, Tint }

/// <summary>How the colours of a document are changed.</summary>
public sealed record ColorOptions
{
    public ColorMode Mode { get; init; } = ColorMode.Grayscale;
    /// <summary>For black and white: the lightness below which a pixel becomes black, 1 to 99 percent.</summary>
    public int Threshold { get; init; } = 60;
    /// <summary>For tint: the colour that black becomes. White stays white.</summary>
    public Color Tint { get; init; } = Color.FromArgb(0, 70, 160);
}

public enum PageOrientation { Portrait, Landscape }

public enum ImagePageSize { A4, Letter, Fit }

public enum ImageMargin { None, Small, Big }

/// <summary>How pictures are laid out when they are made into a PDF, one picture per page.</summary>
public sealed record ImagePdfOptions
{
    public PageOrientation Orientation { get; init; } = PageOrientation.Portrait;
    /// <summary>Fit makes each page the size of its picture, so the orientation is not used.</summary>
    public ImagePageSize PageSize { get; init; } = ImagePageSize.A4;
    public ImageMargin Margin { get; init; } = ImageMargin.None;

    /// <summary>The same options with any value a settings file cannot hold replaced by its default.</summary>
    public ImagePdfOptions Valid() => new()
    {
        Orientation = Enum.IsDefined(Orientation) ? Orientation : PageOrientation.Portrait,
        PageSize = Enum.IsDefined(PageSize) ? PageSize : ImagePageSize.A4,
        Margin = Enum.IsDefined(Margin) ? Margin : ImageMargin.None,
    };

    /// <summary>Margin around the picture, in points.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public float MarginPoints => Margin switch
    {
        ImageMargin.Small => 10 * 72f / 25.4f,
        ImageMargin.Big => 20 * 72f / 25.4f,
        _ => 0,
    };

    /// <summary>
    /// The page for a picture of the given size, and where the picture goes on it, in points with the
    /// origin at the top left. The picture keeps its proportions and is made as large as the space
    /// inside the margins allows, centred. The preview and the saved PDF both use this.
    /// </summary>
    public (SizeF Page, RectangleF Place) Layout(SizeF picture)
    {
        float margin = MarginPoints;
        if (PageSize == ImagePageSize.Fit)
        {
            var fitted = new SizeF(picture.Width + 2 * margin, picture.Height + 2 * margin);
            return (fitted, new RectangleF(margin, margin, picture.Width, picture.Height));
        }

        var page = PageSize == ImagePageSize.Letter ? new SizeF(612, 792) : new SizeF(595.28f, 841.89f);
        if (Orientation == PageOrientation.Landscape) page = new SizeF(page.Height, page.Width);

        float boxWidth = page.Width - 2 * margin, boxHeight = page.Height - 2 * margin;
        float scale = Math.Min(boxWidth / picture.Width, boxHeight / picture.Height);
        var size = new SizeF(picture.Width * scale, picture.Height * scale);
        return (page, new RectangleF(margin + (boxWidth - size.Width) / 2, margin + (boxHeight - size.Height) / 2, size.Width, size.Height));
    }
}

/// <summary>A picture chosen to be made into a PDF: its upright size and a small copy for the preview.</summary>
public sealed class PictureFile : IDisposable
{
    public static readonly string[] Extensions = { ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff" };

    private const int ExifOrientation = 0x0112;

    public string FilePath { get; }
    /// <summary>Size in points at the picture's own resolution, after turning it upright.</summary>
    public SizeF Size { get; }
    public Bitmap Thumbnail { get; }

    private PictureFile(string path, SizeF size, Bitmap thumbnail)
    {
        FilePath = path;
        Size = size;
        Thumbnail = thumbnail;
    }

    /// <summary>Why a file cannot be used, or null if it looks like a picture.</summary>
    public static string Check(string path)
    {
        string name = Path.GetFileName(path);
        if (Directory.Exists(path) || !Extensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
            return Strings.NotImage(name);
        return null;
    }

    /// <summary>Reads a picture. Throws <see cref="InvalidDataException"/> with a message to show if it cannot be used.</summary>
    public static PictureFile Load(string path, int thumbnailSize)
    {
        string name = Path.GetFileName(path);
        string problem = Check(path);
        if (problem != null) throw new InvalidDataException(problem);
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var image = Image.FromStream(stream);
            int orientation = OrientationOf(image);
            SizeF size = SizeInPoints(image, orientation);

            float scale = Math.Min(1f, (float)thumbnailSize / Math.Max(image.Width, image.Height));
            var thumbnail = new Bitmap(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
            using (var graphics = Graphics.FromImage(thumbnail))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(image, 0, 0, thumbnail.Width, thumbnail.Height);
            }
            thumbnail.RotateFlip(RotateFlipFor(orientation));
            return new PictureFile(path, size, thumbnail);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException(Strings.CouldNotRead(name, ex.Message), ex);
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or ExternalException)
        {
            // GDI+ reports a damaged or unknown picture in these unhelpful ways.
            throw new InvalidDataException(Strings.NotImageContent(name), ex);
        }
    }

    /// <summary>The EXIF orientation a camera stores instead of turning the picture, 1 if there is none.</summary>
    internal static int OrientationOf(Image image)
    {
        if (!image.PropertyIdList.Contains(ExifOrientation)) return 1;
        byte[] value = image.GetPropertyItem(ExifOrientation)?.Value;
        int orientation = value is { Length: >= 2 } ? BitConverter.ToUInt16(value, 0) : 1;
        return orientation is >= 1 and <= 8 ? orientation : 1;
    }

    internal static RotateFlipType RotateFlipFor(int orientation) => orientation switch
    {
        2 => RotateFlipType.RotateNoneFlipX,
        3 => RotateFlipType.Rotate180FlipNone,
        4 => RotateFlipType.Rotate180FlipX,
        5 => RotateFlipType.Rotate90FlipX,
        6 => RotateFlipType.Rotate90FlipNone,
        7 => RotateFlipType.Rotate270FlipX,
        8 => RotateFlipType.Rotate270FlipNone,
        _ => RotateFlipType.RotateNoneFlipNone,
    };

    internal static SizeF SizeInPoints(Image image, int orientation)
    {
        float dpiX = image.HorizontalResolution > 1 ? image.HorizontalResolution : 96;
        float dpiY = image.VerticalResolution > 1 ? image.VerticalResolution : 96;
        var size = new SizeF(image.Width * 72f / dpiX, image.Height * 72f / dpiY);
        return orientation >= 5 ? new SizeF(size.Height, size.Width) : size;   // 5 to 8 are turned a quarter
    }

    public void Dispose() => Thumbnail.Dispose();
}

/// <summary>Makes PDFs: changed copies with pages removed, page numbers added or colours changed, or one from pictures.</summary>
public static class PdfEditor
{
    private const float PointsPerMm = 72f / 25.4f;

    /// <summary>
    /// A new document with one picture per page, in the given order. A JPEG that is already upright is
    /// stored as it is; other pictures are turned upright and stored as PNG (JPEG for a JPEG). Runs on a worker thread.
    /// </summary>
    public static byte[] ImagesToPdf(IReadOnlyList<string> paths, ImagePdfOptions options)
    {
        var streams = new List<MemoryStream>();   // pictures are read when the document is saved
        try
        {
            using var result = new PdfDocument();
            foreach (string path in paths)
            {
                var (picture, size) = PictureForPdf(path);
                streams.Add(picture);
                var (pageSize, place) = options.Layout(size);

                PdfPage page = result.AddPage();
                page.Width = XUnit.FromPoint(pageSize.Width);
                page.Height = XUnit.FromPoint(pageSize.Height);
                using XImage image = XImage.FromStream(picture);
                using XGraphics graphics = XGraphics.FromPdfPage(page);
                graphics.DrawImage(image, place.X, place.Y, place.Width, place.Height);
            }
            return Save(result);
        }
        finally
        {
            foreach (var stream in streams) stream.Dispose();
        }
    }

    private static (MemoryStream Picture, SizeF Size) PictureForPdf(string path)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            using var input = new MemoryStream(bytes);
            using var image = Image.FromStream(input);
            int orientation = PictureFile.OrientationOf(image);
            SizeF size = PictureFile.SizeInPoints(image, orientation);
            bool jpeg = image.RawFormat.Guid == ImageFormat.Jpeg.Guid;
            if (jpeg && orientation == 1) return (new MemoryStream(bytes), size);

            using var bitmap = new Bitmap(image);
            bitmap.RotateFlip(PictureFile.RotateFlipFor(orientation));
            var output = new MemoryStream();
            if (jpeg) SaveJpeg(bitmap, output, 95);
            else bitmap.Save(output, ImageFormat.Png);
            output.Position = 0;
            return (output, size);
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or ExternalException)
        {
            throw new InvalidDataException(Strings.NotImageContent(Path.GetFileName(path)), ex);
        }
    }

    /// <summary>A copy of the document without the given 1-based pages.</summary>
    public static byte[] DeletePages(byte[] pdf, IReadOnlySet<int> pages)
    {
        using var input = new MemoryStream(pdf);
        using PdfDocument source = PdfReader.Open(input, PdfDocumentOpenMode.Import);
        using var result = new PdfDocument();
        for (int i = 0; i < source.PageCount; i++)
        {
            if (!pages.Contains(i + 1)) result.AddPage(source.Pages[i]);
        }
        return Save(result);
    }

    /// <summary>A copy of the document with page numbers written on it.</summary>
    public static byte[] AddPageNumbers(byte[] pdf, PageNumberOptions options)
    {
        using var input = new MemoryStream(pdf);
        using PdfDocument document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
        for (int i = 0; i < document.PageCount; i++)
        {
            if (options.TextFor(i + 1) != null) Stamp(document.Pages[i], options, i + 1);
        }
        return Save(document);
    }

    private const int ColorDpi = 200;

    /// <summary>
    /// A copy of the document with every page redrawn in the chosen colours. Each page becomes a
    /// picture, so its text can no longer be selected. Runs on a worker thread.
    /// </summary>
    public static byte[] ConvertColors(byte[] pdf, ColorOptions options)
    {
        using PdfPageRenderer renderer = PdfPageRenderer.OpenAsync(pdf).GetAwaiter().GetResult();
        var streams = new List<MemoryStream>();   // pictures are read when the document is saved
        try
        {
            using var result = new PdfDocument();
            for (int number = 1; number <= renderer.PageCount; number++)
            {
                SizeF size = renderer.PageSize(number);
                using Bitmap source = renderer.RenderPage(number, ColorDpi);
                using Bitmap changed = Recolor(source, options);

                var picture = new MemoryStream();
                streams.Add(picture);
                if (options.Mode == ColorMode.BlackAndWhite) changed.Save(picture, ImageFormat.Png);
                else SaveJpeg(changed, picture, 90);
                picture.Position = 0;

                PdfPage page = result.AddPage();
                page.Width = XUnit.FromPoint(size.Width);
                page.Height = XUnit.FromPoint(size.Height);
                using XImage image = XImage.FromStream(picture);
                using XGraphics graphics = XGraphics.FromPdfPage(page);
                graphics.DrawImage(image, 0, 0, size.Width, size.Height);
            }
            return Save(result);
        }
        finally
        {
            foreach (var stream in streams) stream.Dispose();
        }
    }

    /// <summary>A recoloured copy of a picture of a page. The preview and the saved PDF both use it.</summary>
    public static Bitmap Recolor(Bitmap source, ColorOptions options)
    {
        int width = source.Width, height = source.Height;
        var rect = new Rectangle(0, 0, width, height);
        var result = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        int cut = options.Threshold * 255 / 100;
        Color tint = options.Tint;

        BitmapData from = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData to = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        try
        {
            var input = new byte[width * 4];
            var output = new byte[width * 3];
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(from.Scan0 + y * from.Stride, input, 0, input.Length);
                for (int x = 0; x < width; x++)
                {
                    // Bytes are blue, green, red, alpha; the weights are the usual luminance ones.
                    int gray = (input[x * 4] * 114 + input[x * 4 + 1] * 587 + input[x * 4 + 2] * 299) / 1000;
                    int red, green, blue;
                    switch (options.Mode)
                    {
                        case ColorMode.BlackAndWhite:
                            red = green = blue = gray < cut ? 0 : 255;
                            break;
                        case ColorMode.Tint:   // black becomes the tint, white stays white
                            red = tint.R + (255 - tint.R) * gray / 255;
                            green = tint.G + (255 - tint.G) * gray / 255;
                            blue = tint.B + (255 - tint.B) * gray / 255;
                            break;
                        default:
                            red = green = blue = gray;
                            break;
                    }
                    output[x * 3] = (byte)blue;
                    output[x * 3 + 1] = (byte)green;
                    output[x * 3 + 2] = (byte)red;
                }
                Marshal.Copy(output, 0, to.Scan0 + y * to.Stride, output.Length);
            }
        }
        finally
        {
            source.UnlockBits(from);
            result.UnlockBits(to);
        }
        return result;
    }

    private static void SaveJpeg(Bitmap bitmap, Stream stream, long quality)
    {
        ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        bitmap.Save(stream, codec, parameters);
    }

    private static byte[] Save(PdfDocument document)
    {
        using var output = new MemoryStream();
        document.Save(output, closeStream: false);
        return output.ToArray();
    }

    /// <summary>
    /// The outline of a page's number, placed on the page as it is seen: origin at the top left,
    /// in points. Writing the PDF and the preview both use it. Outlines are used instead of PDF
    /// text so that Windows shapes the Arabic and no font has to be embedded.
    /// </summary>
    public static GraphicsPath NumberOutline(PageNumberOptions options, int page, SizeF pageSize)
    {
        var path = new GraphicsPath(FillMode.Winding);
        string text = options.TextFor(page);
        if (text == null) return path;

        using (var family = new FontFamily("Arial"))
        using (var format = new StringFormat(StringFormat.GenericTypographic))
        {
            if (options.Arabic) format.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
            var style = options.Bold ? FontStyle.Bold : FontStyle.Regular;
            path.AddString(text, family, (int)style, options.FontSize, PointF.Empty, format);
        }

        var position = options.Position;
        bool top = position >= NumberPosition.TopLeft;
        int column = (int)position % 3;   // 0 left, 1 centre, 2 right
        if (options.MirrorEvenPages && page % 2 == 0) column = 2 - column;

        RectangleF bounds = path.GetBounds();
        float margin = options.Margin * PointsPerMm;
        float x = column == 0 ? margin
            : column == 1 ? (pageSize.Width - bounds.Width) / 2
            : pageSize.Width - margin - bounds.Width;
        float y = top ? margin : pageSize.Height - margin - bounds.Height;

        using var move = new Matrix();
        move.Translate(x - bounds.X, y - bounds.Y);
        path.Transform(move);
        return path;
    }

    private static void Stamp(PdfPage page, PageNumberOptions options, int number)
    {
        // What is seen is the crop box, turned clockwise by the page's rotation.
        PdfRectangle media = page.MediaBox;
        PdfRectangle crop = page.Elements.ContainsKey("/CropBox") ? page.CropBox : media;
        double left = Math.Max(Math.Min(crop.X1, crop.X2), Math.Min(media.X1, media.X2));
        double right = Math.Min(Math.Max(crop.X1, crop.X2), Math.Max(media.X1, media.X2));
        double bottom = Math.Max(Math.Min(crop.Y1, crop.Y2), Math.Min(media.Y1, media.Y2));
        double top = Math.Min(Math.Max(crop.Y1, crop.Y2), Math.Max(media.Y1, media.Y2));

        int rotation = ((page.Rotate % 360) + 360) % 360;
        bool sideways = rotation == 90 || rotation == 270;
        var seen = new SizeF((float)(sideways ? top - bottom : right - left),
                             (float)(sideways ? right - left : top - bottom));

        using GraphicsPath outline = NumberOutline(options, number, seen);

        // From the page as seen to the PDF's own coordinates (origin at the bottom left, y upwards).
        PointF ToPdf(PointF p) => rotation switch
        {
            90 => new PointF((float)left + p.Y, (float)bottom + p.X),
            180 => new PointF((float)right - p.X, (float)bottom + p.Y),
            270 => new PointF((float)right - p.Y, (float)top - p.X),
            _ => new PointF((float)left + p.X, (float)top - p.Y),
        };

        // PDFsharp tries to allow for rotation itself; it is hidden while drawing so that only ToPdf does.
        int original = page.Rotate;
        page.Rotate = 0;
        using (XGraphics graphics = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
        {
            double height = page.Height.Point;
            XPoint ToCanvas(PointF seenPoint)
            {
                PointF p = ToPdf(seenPoint);
                return new XPoint(p.X, height - p.Y);
            }
            graphics.DrawPath(XBrushes.Black, ToXPath(outline, ToCanvas));
        }
        page.Rotate = original;
    }

    private static XGraphicsPath ToXPath(GraphicsPath source, Func<PointF, XPoint> map)
    {
        var path = new XGraphicsPath { FillMode = XFillMode.Winding };
        PointF[] points = source.PathPoints;
        byte[] types = source.PathTypes;
        for (int i = 0; i < points.Length; i++)
        {
            var type = (PathPointType)types[i] & PathPointType.PathTypeMask;
            int last = i;
            if (type == PathPointType.Start)
            {
                path.StartFigure();
                continue;
            }
            if (type == PathPointType.Line)
            {
                path.AddLine(map(points[i - 1]), map(points[i]));
            }
            else   // a curve: two control points and an end point
            {
                last = i + 2;
                path.AddBezier(map(points[i - 1]), map(points[i]), map(points[i + 1]), map(points[last]));
            }
            if (((PathPointType)types[last] & PathPointType.CloseSubpath) != 0) path.CloseFigure();
            i = last;
        }
        return path;
    }

    /// <summary>Reads a list such as "2, 5-7". False if it is not understood or out of range.</summary>
    public static bool TryParsePages(string text, int pageCount, out SortedSet<int> pages)
    {
        pages = new SortedSet<int>();
        // Arabic digits and comma are accepted as well.
        string plain = string.Concat(text.Select(c =>
            c >= '٠' && c <= '٩' ? (char)('0' + (c - '٠')) : c == '،' ? ',' : c));

        foreach (string part in plain.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] ends = part.Split('-', StringSplitOptions.TrimEntries);
            if (ends.Length > 2 || !int.TryParse(ends[0], out int from) || !int.TryParse(ends[^1], out int to) ||
                from < 1 || to < from || to > pageCount)
                return false;
            for (int page = from; page <= to; page++) pages.Add(page);
        }
        return true;
    }

    /// <summary>The shortest list for the pages, such as "2, 5-7".</summary>
    public static string FormatPages(IEnumerable<int> pages)
    {
        var parts = new List<string>();
        int start = 0, end = 0;
        void Close()
        {
            if (start != 0) parts.Add(start == end ? $"{start}" : $"{start}-{end}");
        }
        foreach (int page in pages.OrderBy(p => p))
        {
            if (page != end + 1 || start == 0)
            {
                Close();
                start = page;
            }
            end = page;
        }
        Close();
        return string.Join(", ", parts);
    }
}
