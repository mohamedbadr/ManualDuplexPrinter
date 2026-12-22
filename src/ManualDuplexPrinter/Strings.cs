namespace ManualDuplexPrinter;

/// <summary>
/// Every text the app shows, in English and Arabic. This is the language of the interface
/// only; the language of the document being printed is a separate choice.
/// </summary>
public static class Strings
{
    /// <summary>True to show the interface in Arabic.</summary>
    public static bool Arabic { get; set; }

    private static string L(string english, string arabic) => Arabic ? arabic : english;

    private static string YesNo(bool value) => value ? L("yes", "نعم") : L("no", "لا");

    // ---- Main window -----------------------------------------------------
    public static string AppTitle => L("Manual Duplex Printer", "الطباعة اليدوية على الوجهين");
    public static string SettingsMenu => L("&Settings", "الإعدادات");
    public static string InterfaceMenu => L("&Interface language", "لغة الواجهة");
    public static string ShowLogMenu => L("Show &log", "إظهار السجل");
    public static string FileLabel => L("File:", "الملف:");
    public static string DocumentLanguageLabel => L("Document language:", "لغة المستند:");
    public static string FacingLabel => L("Pages come out:", "تخرج الأوراق:");
    public static string PrinterLabel => L("Printer:", "الطابعة:");
    public static string PaperSizeLabel => L("Paper size:", "حجم الورق:");
    public static string PagesLabel => L("Pages to print:", "عدد الصفحات:");

    public static string Browse => L("Browse...", "استعراض...");
    public static string English => L("English", "الإنجليزية");
    public static string ArabicDocument => L("Arabic (right-to-left)", "العربية (من اليمين إلى اليسار)");
    public static string FaceDown => L("Face down", "الوجه لأسفل");
    public static string FaceUp => L("Face up", "الوجه لأعلى");
    public static string FacingTitle => L("How does this printer put pages out?", "كيف تُخرج هذه الطابعة الأوراق؟");
    public static string FacingPrompt => L("When a sheet lands in the output tray, what do you see?",
        "عندما تستقر الورقة في درج الإخراج، ماذا ترى؟");
    public static string FaceDownDetail => L("The blank back. Most laser printers work this way.",
        "الظهر الفارغ. هكذا تعمل معظم طابعات الليزر.");
    public static string FaceUpDetail => L("The printed side, facing you.", "الوجه المطبوع، مواجهاً لك.");
    public static string FacingNote => L(
        "Not sure? Print one page and look. Your answer sets the order of the back sides and is remembered for this printer.",
        "غير متأكد؟ اطبع صفحة واحدة وانظر. تحدد إجابتك ترتيب الظهور، وتُحفظ لهذه الطابعة.");
    public static string StartJob => L("Start job", "بدء الطباعة");
    public static string Preview => L("Preview", "معاينة");
    public static string Continue => L("Continue (stack flipped)", "متابعة (قلبت الورق)");
    public static string Reset => L("Reset", "إعادة ضبط");

    public static string DropRelease => L("Release to open the file", "أفلت لفتح الملف");
    public static string DropHint => L("Drag and drop a PDF or Word file here, or click Browse", "اسحب ملف PDF أو Word وأفلته هنا، أو اضغط استعراض");
    public static string DropReplace => L("Drop another file here to replace this one", "أفلت ملفاً آخر هنا لاستبدال الحالي");

    public static string OpenFileFirst => L("(open a file first)", "(افتح ملفاً أولاً)");
    public static string PagesDetected(int count) => L($"detected {count} page(s). Lower this if you want fewer.",
        $"عدد صفحات الملف: {count}. قلّل العدد إن أردت طباعة أقل.");

    public static string Summary(string printer, string paper, bool faceUp, int total, string front, string back) => L(
        $"Printer: {printer}   |   Paper: {paper}   |   Pages come out: {Facing(faceUp)}\n" +
        $"Flip: long edge (manual)   |   Pages: {total}\n" +
        $"Pass 1 (front): {front}\n" +
        $"Pass 2 (back):  {back}",
        $"الطابعة: {printer}   |   الورق: {paper}   |   تخرج الأوراق: {Facing(faceUp)}\n" +
        $"القلب: على الحافة الطويلة (يدوي)   |   الصفحات: {total}\n" +
        $"المرحلة 1 (الوجه): {front}\n" +
        $"المرحلة 2 (الظهر): {back}");

    private static string Facing(bool faceUp) => faceUp ? FaceUp : FaceDown;

    public static string None => L("(none)", "(لا يوجد)");
    public static string Blank => L("blank", "فارغة");
    public static string ListSeparator => L(", ", "، ");
    public static string PageTotal(int count) => L($"({count} pages)", $"(عدد الصفحات: {count})");

    // ---- Editing the document --------------------------------------------
    public static string PdfToolsMenu => L("&PDF Tools", "أدوات PDF");
    public static string DeletePages => L("Delete pages...", "حذف صفحات...");
    public static string AddPageNumbers => L("Add page numbers...", "ترقيم الصفحات...");
    public static string DeletePagesTip => L("Remove pages and save the result as a new PDF, which is then opened for printing.",
        "احذف صفحات واحفظ الناتج في ملف PDF جديد يُفتح بعدها للطباعة.");
    public static string AddPageNumbersTip => L("Write page numbers and save the result as a new PDF, which is then opened for printing.",
        "أضف أرقام الصفحات واحفظ الناتج في ملف PDF جديد يُفتح بعدها للطباعة.");

    public static string ChangeColors => L("Change colours...", "تغيير الألوان...");
    public static string ChangeColorsTip => L("Turn a coloured document grey or black and white, or give a black and white one an ink colour, and save the result as a new PDF, which is then opened for printing. Each page becomes a picture, so its text can no longer be selected.",
        "حوّل مستنداً ملوناً إلى رمادي أو أبيض وأسود، أو امنح مستنداً أبيض وأسود لون حبر، واحفظ الناتج في ملف PDF جديد يُفتح بعدها للطباعة. تتحول كل صفحة إلى صورة فلا يمكن تحديد نصها.");
    public static string ColorModeLabel => L("Change to:", "التحويل إلى:");
    public static string ModeGrayscale => L("Greyscale (colours become greys)", "رمادي (تتحول الألوان إلى درجات الرمادي)");
    public static string ModeBlackWhite => L("Black and white only (saves ink)", "أبيض وأسود فقط (يوفر الحبر)");
    public static string ModeTint => L("Ink colour (black becomes a colour)", "لون حبر (يتحول الأسود إلى لون)");
    public static string ThresholdLabel => L("Black below (%):", "الأسود دون (%):");
    public static string TintLabel => L("Colour:", "اللون:");
    public static string ChooseColor => L("Choose...", "اختيار...");
    public static string ColorsNote => L("Every page becomes a picture, so its text can no longer be selected.",
        "تتحول كل صفحة إلى صورة فلا يمكن تحديد نصها.");
    public static string ConvertAndSave => L("Change and save...", "تغيير وحفظ...");
    public static string ColorsLog(string mode) => L($"Changed the colours of every page: {mode}.", $"تغيّرت ألوان كل الصفحات: {mode}.");
    public static string ColorModeName(ColorMode mode) => mode switch
    {
        ColorMode.BlackAndWhite => L("black and white", "أبيض وأسود"),
        ColorMode.Tint => L("ink colour", "لون حبر"),
        _ => L("greyscale", "رمادي"),
    };

    public static string ImagesToPdf => L("JPG to PDF...", "تحويل JPG إلى PDF...");
    public static string ImagesToPdfTip => L("Make a PDF from one or more pictures (JPG, PNG, BMP, GIF or TIFF), one per page, and open it for printing. No open file is needed.",
        "أنشئ ملف PDF من صورة أو أكثر (JPG أو PNG أو BMP أو GIF أو TIFF)، صورة في كل صفحة، ثم افتحه للطباعة. لا يلزم فتح ملف أولاً.");
    public static string ChooseImagesTitle => L("Choose pictures", "اختر الصور");
    public static string ImageFilter =>
        L("Pictures", "الصور") + " (*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff)|*.jpg;*.jpeg;*.jpe;*.jfif;*.png;*.bmp;*.gif;*.tif;*.tiff|" +
        L("JPG pictures", "صور JPG") + " (*.jpg;*.jpeg)|*.jpg;*.jpeg;*.jpe;*.jfif";
    public static string OrientationLabel => L("Page orientation:", "اتجاه الصفحة:");
    public static string Portrait => L("Portrait", "طولي");
    public static string Landscape => L("Landscape", "عرضي");
    public static string ImagePageSizeLabel => L("Page size:", "حجم الصفحة:");
    public static string SizeA4 => L("A4 (210 × 297 mm)", "ورق A4 بمقاس 210 × 297 مم");
    public static string SizeLetter => L("US Letter (216 × 279 mm)", "ورق Letter الأمريكي بمقاس 216 × 279 مم");
    public static string SizeFit => L("Same size as the picture", "بحجم الصورة نفسه");
    public static string MarginNone => L("No margin", "بدون هامش");
    public static string MarginBig => L("Big", "كبير");
    public static string AddImages => L("Add pictures...", "إضافة صور...");
    public static string RemoveImage => L("Remove this page", "إزالة هذه الصفحة");
    public static string ImagesHint => L("Click + or drag pictures onto this window to add pages. Drag a page to change the order, and click × on a page to remove it. Your layout choices are remembered.",
        "اضغط + أو اسحب الصور إلى هذه النافذة لإضافة صفحات. اسحب صفحة لتغيير ترتيبها، واضغط × على الصفحة لإزالتها. تُحفظ اختياراتك للمرة القادمة.");
    public static string ImageCount(int count) => L($"{count} picture(s), one per page.", $"عدد الصور: {count}، صورة في كل صفحة.");
    public static string NoImages => L("Add at least one picture.", "أضف صورة واحدة على الأقل.");
    public static string LoadingImages => L("Reading the pictures...", "جارٍ قراءة الصور...");
    public static string MakePdfAndSave => L("Convert and save...", "تحويل وحفظ...");
    public static string NotImage(string name) => L($"'{name}' is not a picture. Use JPG, PNG, BMP, GIF or TIFF.",
        $"«{name}» ليس صورة. استخدم JPG أو PNG أو BMP أو GIF أو TIFF.");
    public static string NotImageContent(string name) => L($"'{name}' has a picture's name, but it cannot be read as a picture.",
        $"«{name}» يحمل اسم صورة لكن لا يمكن قراءته كصورة.");
    public static string ImagesLog(int count) => L($"Made a PDF from {count} picture(s).", $"أُنشئ ملف PDF من الصور، وعددها {count}.");

    public static string DeleteHint =>L("Point at a page to see it large on the side. Click it (small or large) to mark it for deletion; click it again to keep it.",
        "مرّر المؤشر على الصفحة لتظهر مكبّرة بجانب القائمة. اضغط عليها (صغيرة أو مكبّرة) لتحديدها للحذف، واضغط مرة أخرى للإبقاء عليها.");
    public static string PagesToDelete => L("Pages to delete (for example 2, 5-7):", "الصفحات المراد حذفها (مثال: 2، 5-7):");
    public static string DeleteCount(int delete, int keep) => L($"{delete} page(s) will be deleted, {keep} will remain.",
        $"عدد الصفحات المحذوفة: {delete}، الباقية: {keep}.");
    public static string BadPageList(int count) => L($"Use page numbers from 1 to {count}, such as 2, 5-7.",
        $"استخدم أرقام صفحات من 1 إلى {count}، مثل 2، 5-7.");
    public static string CannotDeleteAll => L("At least one page must remain.", "يجب أن تبقى صفحة واحدة على الأقل.");
    public static string PageCaption(int page) => L($"Page {page}", $"الصفحة {page}");
    public static string PreviewCaption(int page, bool marked) => marked
        ? L($"Page {page}: will be deleted", $"الصفحة {page}: ستُحذف")
        : L($"Page {page}", $"الصفحة {page}");
    public static string DeleteAndSave => L("Delete and save...", "حذف وحفظ...");

    public static string PositionLabel => L("Position:", "الموضع:");
    public static string BottomLeft => L("Bottom left", "أسفل اليسار");
    public static string BottomCenter => L("Bottom centre", "أسفل الوسط");
    public static string BottomRight => L("Bottom right", "أسفل اليمين");
    public static string TopLeft => L("Top left", "أعلى اليسار");
    public static string TopCenter => L("Top centre", "أعلى الوسط");
    public static string TopRight => L("Top right", "أعلى اليمين");
    public static string MirrorEven => L("Opposite side on even pages (book)", "الجهة المقابلة في الصفحات الزوجية (كتاب)");
    public static string MarginLabel => L("Margin:", "الهامش:");
    public static string MarginSmall => L("Small", "صغير");
    public static string MarginMedium => L("Medium", "متوسط");
    public static string MarginLarge => L("Large", "كبير");
    public static string NumberLanguageLabel => L("Numbers in:", "لغة الترقيم:");
    public static string NumbersEnglish => L("English (1 2 3)", "الإنجليزية (1 2 3)");
    public static string NumbersArabic => L("Arabic (١ ٢ ٣)", "العربية (١ ٢ ٣)");
    public static string FormatLabel => L("Text:", "الصيغة:");
    public static string FirstNumberLabel => L("First number:", "أول رقم:");
    public static string FromPageLabel => L("From page:", "من الصفحة:");
    public static string ToPageLabel => L("To page:", "إلى الصفحة:");
    public static string FontSizeLabel => L("Font size:", "حجم الخط:");
    public static string BoldText => L("Bold", "خط عريض");
    public static string PreviousPage => L("< Previous", "السابقة");
    public static string NextPage => L("Next >", "التالية");
    public static string PageOf(int page, int count) => L($"Page {page} of {count}", $"الصفحة {page} من {count}");
    public static string AddAndSave => L("Add numbers and save...", "ترقيم وحفظ...");

    public static string NoFileTitle => L("No file", "لا يوجد ملف");
    public static string SaveTitle => L("Save the new PDF", "حفظ ملف PDF الجديد");
    public static string PdfFilter => L("PDF files", "ملفات PDF") + " (*.pdf)|*.pdf";
    public static string EditedName(string name, string tag) => L($"{name} ({tag}).pdf", $"{name} ({tag}).pdf");
    public static string TagDeleted => L("pages deleted", "بعد الحذف");
    public static string TagNumbered => L("numbered", "مرقم");
    public static string TagColors(ColorMode mode) => mode switch
    {
        ColorMode.BlackAndWhite => L("black and white", "أبيض وأسود"),
        ColorMode.Tint => L("tinted", "بلون حبر"),
        _ => L("greyscale", "رمادي"),
    };
    public static string KeepOriginal => L("Choose another name. The file you opened is kept as it is.",
        "اختر اسماً آخر. يبقى الملف الذي فتحته كما هو.");
    public static string ChangedSinceOpened => L("The file has changed since it was opened. Open it again.",
        "تغيّر الملف بعد فتحه. افتحه من جديد.");
    public static string SavingPdf => L("Saving the new PDF...", "جارٍ حفظ الملف الجديد...");
    public static string DeletedLog(string pages) => L($"Deleted page(s) {pages}.", $"حُذفت الصفحات: {pages}.");
    public static string NumberedLog(int from, int to) => L($"Added page numbers to pages {from} to {to}.",
        $"أُضيفت الأرقام إلى الصفحات من {from} إلى {to}.");
    public static string SavedAs(string path) => L($"Saved {path}", $"حُفظ الملف: {path}");
    public static string CouldNotSaveTitle => L("Could not save", "تعذر الحفظ");
    public static string CouldNotSave(string error) => L($"Could not save the new PDF: {error}", $"تعذر حفظ ملف PDF الجديد: {error}");

    // ---- Status and log --------------------------------------------------
    public static string Idle => L("Idle", "في الانتظار");
    public static string Welcome => L(
        "Ready. Browse for a PDF or Word file, or drag one onto this window. The printer's own duplex option is not used; pages are split by this app.",
        "جاهز. اختر ملف PDF أو Word أو اسحبه إلى هذه النافذة. لا تُستخدم خاصية الطباعة على الوجهين في الطابعة؛ التطبيق هو الذي يقسم الصفحات.");
    public static string ReadingPdf => L("Reading PDF...", "جارٍ قراءة الملف...");
    public static string ConvertingWord => L("Preparing the document with Microsoft Word...",
        "جارٍ تجهيز المستند باستخدام Microsoft Word...");
    public static string DetectedLog(int count, string file) => L(
        $"Detected {count} page(s) in {file}. Confirm the page count before starting.",
        $"عدد الصفحات في {file}: {count}. تأكد من العدد قبل البدء.");
    public static string ReadyToStart => L("Ready. Confirm settings, check Preview, then Start job.",
        "جاهز. راجع الإعدادات والمعاينة ثم ابدأ الطباعة.");
    public static string CouldNotOpenBecause(string error) => L($"Could not open the file: {error}", $"تعذر فتح الملف: {error}");
    public static string CouldNotPreview(string error) => L($"Could not show the preview: {error}", $"تعذر عرض المعاينة: {error}");

    // ---- Refused files ---------------------------------------------------
    public static string IsFolder(string name) => L($"'{name}' is a folder. Choose a PDF or Word file.", $"«{name}» مجلد. اختر ملف PDF أو Word.");
    public static string NotPdf(string name) => L($"'{name}' is not a PDF or Word file. Only those can be printed.",
        $"«{name}» ليس ملف PDF أو Word. يمكن طباعة هذين النوعين فقط.");
    public static string NotPdfContent(string name) => L($"'{name}' has a .pdf name, but its content is not a PDF document.",
        $"«{name}» ينتهي بـ ‎.pdf لكن محتواه ليس مستند PDF.");
    public static string NotWordContent(string name) => L($"'{name}' has a Word file name, but its content is not a Word document.",
        $"«{name}» يحمل اسم ملف Word لكن محتواه ليس مستند Word.");
    public static string WordNeeded => L("Printing a Word file needs Microsoft Word on this computer. Save the document as PDF and open that instead.",
        "طباعة ملف Word تتطلب وجود Microsoft Word على هذا الجهاز. احفظ المستند بصيغة PDF وافتحه بدلاً منه.");
    public static string CouldNotRead(string name, string error) => L($"Could not read '{name}': {error}", $"تعذرت قراءة «{name}»: {error}");
    public static string OneAtATime => L("Drop one file at a time.", "أفلت ملفاً واحداً في كل مرة.");

    // ---- Dialogs ---------------------------------------------------------
    public static string Yes => L("Yes", "نعم");
    public static string No => L("No", "لا");
    public static string Ok => L("OK", "موافق");
    public static string Cancel => L("Cancel", "إلغاء");

    public static string CloseTitle => L("Close", "إغلاق");
    public static string CloseAtFlip => L("The back sides are not printed yet. Close anyway? You can resume later.",
        "لم تُطبع ظهور الأوراق بعد. هل تريد الإغلاق؟ يمكنك المتابعة لاحقاً.");
    public static string CloseWhilePrinting => L("The printer has not finished this pass. Close anyway? What was already sent keeps printing.",
        "لم تنتهِ الطابعة من هذه المرحلة. هل تريد الإغلاق؟ ما أُرسل إليها سيستمر في الطباعة.");
    public static string ResetAtFlip => L("The back sides are not printed yet. Reset anyway? You can resume later.",
        "لم تُطبع ظهور الأوراق بعد. هل تريد إعادة الضبط؟ يمكنك المتابعة لاحقاً.");
    public static string ResetWhilePrinting => L("The printer has not finished this pass. Reset anyway? What was already sent keeps printing.",
        "لم تنتهِ الطابعة من هذه المرحلة. هل تريد إعادة الضبط؟ ما أُرسل إليها سيستمر في الطباعة.");
    public static string ResetQuestion => L(
        "Reset the app? The chosen file and the settings on screen are cleared. Your languages and printer are kept.",
        "هل تريد إعادة ضبط التطبيق؟ سيُمسح الملف المختار والإعدادات الظاهرة. تبقى اللغات والطابعة كما هي.");

    public static string CannotOpenTitle => L("Cannot open file", "تعذر فتح الملف");
    public static string ChooseFileTitle => L("Choose a file to print", "اختر ملفاً للطباعة");
    public static string FileFilter => 
        L("PDF and Word files", "ملفات PDF و Word") + " (*.pdf;*.docx;*.doc;*.docm)|*.pdf;*.docx;*.doc;*.docm|" +
        L("PDF files", "ملفات PDF") + " (*.pdf)|*.pdf|" +
        L("Word files", "ملفات Word") + " (*.docx;*.doc;*.docm)|*.docx;*.doc;*.docm";
    public static string NothingTitle => L("Nothing to print", "لا يوجد ما يُطبع");
    public static string ChooseFirst => L("Choose a file first.", "اختر ملفاً أولاً.");
    public static string SettingsTitle => L("Settings", "الإعدادات");
    public static string SelectPrinter => L("Select a printer and paper size.", "اختر الطابعة وحجم الورق.");

    public static string ConfirmTitle => L("Confirm job", "تأكيد الطباعة");
    public static string ConfirmJob(int total, string file, string printer, string front, string back) => L(
        $"Print {total} page(s) of {file} on '{printer}'?\n\n" +
        $"Pass 1 (front sides): {front}\n" +
        $"Pass 2 (back sides, after you flip the stack): {back}",
        $"طباعة {file} على «{printer}»، عدد الصفحات: {total}؟\n\n" +
        $"المرحلة 1 (وجوه الأوراق): {front}\n" +
        $"المرحلة 2 (ظهور الأوراق، بعد قلبها): {back}");

    public static string ResumeTitle => L("Resume previous job", "متابعة طباعة سابقة");
    public static string ResumeQuestion(bool frontDone, bool backDone) => L(
        $"An unfinished job for this file was found.\n\nFront sides done: {YesNo(frontDone)}\n" +
        $"Back sides done: {YesNo(backDone)}\n\nResume it? (No starts over.)",
        $"توجد طباعة غير مكتملة لهذا الملف.\n\nاكتملت الوجوه: {YesNo(frontDone)}\n" +
        $"اكتملت الظهور: {YesNo(backDone)}\n\nهل تريد متابعتها؟ (اختيار «لا» يبدأ من جديد.)");

    public static string FileChanged => L(
        "This file has changed since its unfinished job was printed, so that job cannot be resumed.\n\n" +
        "Print it all from the start, on fresh paper?",
        "تغيّر هذا الملف بعد طباعته غير المكتملة، فلا يمكن متابعتها.\n\n" +
        "هل تريد طباعته كاملاً من البداية على ورق جديد؟");

    // ---- The job ---------------------------------------------------------
    public static string FrontPass => L("Pass 1 (front)", "المرحلة 1 (الوجه)");
    public static string BackPass => L("Pass 2 (back)", "المرحلة 2 (الظهر)");

    public static string JobStarted(int total, string printer, string paper, bool faceUp) => L(
        $"Job started: {total} page(s), printer '{printer}', paper {paper}, pages come out {Facing(faceUp).ToLowerInvariant()}.",
        $"بدأت الطباعة: الصفحات {total}، الطابعة «{printer}»، الورق {paper}، تخرج الأوراق {Facing(faceUp)}.");
    public static string FrontPassStart(string pages) => L($"Pass 1 of 2: front sides. Pages: {pages}",
        $"المرحلة 1 من 2: وجوه الأوراق. الصفحات: {pages}");
    public static string BackPassStart(string pages) => L($"Pass 2 of 2: back sides. Pages: {pages}",
        $"المرحلة 2 من 2: ظهور الأوراق. الصفحات: {pages}");
    public static string PassFinished(string pass) => L($"{pass}: the printer reports it has finished.",
        $"{pass}: أفادت الطابعة بأنها انتهت.");
    public static string PrinterReports(string pass, string state) => L($"{pass}: the printer reports \"{state}\".",
        $"{pass}: حالة الطابعة «{state}».");
    public static string PrinterDoesNotReport(string pass) => L(
        $"{pass}: sent to the printer, which does not report when it finishes. Wait for the last sheet.",
        $"{pass}: أُرسلت إلى الطابعة، وهي لا تبلّغ عن انتهائها. انتظر خروج آخر ورقة.");
    public static string FlipInstruction(int sheets) => L(
        $"When all {sheets} sheet(s) are out, turn the stack over along the long edge and reload it. Then click Continue.",
        $"بعد خروج جميع الأوراق (عددها {sheets})، اقلب الرزمة على الحافة الطويلة وأعد وضعها، ثم اضغط «متابعة».");
    public static string PrinterDoneFlip(int sheets) => L(
        $"The printer has finished. Turn the {sheets} sheet(s) over along the long edge, reload, then click Continue.",
        $"انتهت الطابعة. اقلب الأوراق (عددها {sheets}) على الحافة الطويلة وأعد وضعها، ثم اضغط «متابعة».");
    public static string Finished => L("All pages were sent to the printer. Wait for the last sheet.",
        "أُرسلت جميع الصفحات إلى الطابعة. انتظر خروج آخر ورقة.");
    public static string FinishedFaceUp => L(
        "All pages were sent to the printer. When the last sheet is out, turn the stack over: page 1 is then on top.",
        "أُرسلت جميع الصفحات إلى الطابعة. بعد خروج آخر ورقة اقلب الرزمة لتصبح الصفحة 1 في الأعلى.");
    public static string PrinterDone => L("Finished. The printer reports it is done.", "انتهى. أفادت الطابعة بأنها انتهت.");
    public static string JobComplete => L("Job complete.", "اكتملت الطباعة.");
    public static string Cancelled(bool frontSaved) => frontSaved
        ? L("Cancelled. Pass 1 is saved; start the same file again to resume.",
            "أُلغيت. المرحلة 1 محفوظة؛ ابدأ الملف نفسه من جديد للمتابعة.")
        : L("Cancelled. Nothing was saved; start again to reprint.",
            "أُلغيت. لم يُحفظ شيء؛ ابدأ من جديد لإعادة الطباعة.");
    public static string Error(string error) => L($"Error: {error}", $"خطأ: {error}");

    public static string NoPages(string pass) => L($"{pass}: no pages to print.", $"{pass}: لا توجد صفحات للطباعة.");
    public static string PrintingSide(string pass, int page, int number, int count)
    {
        string what = page == DuplexPlan.Blank ? L("a blank side", "وجه فارغ") : L($"page {page}", $"الصفحة {page}");
        return L($"{pass}: printing {what} ({number} of {count})", $"{pass}: تُطبع {what} ({number} من {count})");
    }
    public static string SentToQueue(string pass, int count) => L($"{pass}: sent {count} page(s) to the print queue.",
        $"{pass}: أُرسلت الصفحات إلى قائمة الطباعة، وعددها {count}.");

    // ---- The print queue -------------------------------------------------
    public static string CannotReadQueue(string pass, string error) => L(
        $"{pass}: cannot read the print queue ({error}). Check the printer yourself.",
        $"{pass}: تعذرت قراءة قائمة الطباعة ({error}). تحقق من الطابعة بنفسك.");
    public static string CheckPrinterTitle => L("Check the printer", "تحقق من الطابعة");
    public static string DidItPrint(string pass, string status) => L(
        $"{pass}: the job left the print queue while the printer reported \"{status}\".\n\n" +
        "Did all the sheets of this pass print? Choose No if the job was deleted.",
        $"{pass}: خرجت المهمة من قائمة الطباعة بينما كانت حالة الطابعة «{status}».\n\n" +
        "هل طُبعت جميع أوراق هذه المرحلة؟ اختر «لا» إذا حُذفت المهمة.");
    public static string YouAnswered(string pass, bool printed) => printed
        ? L($"{pass}: you answered that the pass printed.", $"{pass}: أجبت بأن المرحلة طُبعت.")
        : L($"{pass}: you answered that the pass did not print.", $"{pass}: أجبت بأن المرحلة لم تُطبع.");
    public static string LeftQueue(string pass) => L($"{pass}: Windows has sent it all to the printer.",
        $"{pass}: أرسلها Windows بالكامل إلى الطابعة.");
    public static string DeletedFromQueue(string pass) => L($"{pass}: the job was deleted from the print queue.",
        $"{pass}: حُذفت المهمة من قائمة الطباعة.");
    public static string QueueReports(string pass, string status) => L($"{pass}: printer queue reports \"{status}\".",
        $"{pass}: حالة الطابعة «{status}».");
    public static string PagesReported(string pass, string status, int printed, int total) => L(
        $"{pass}: {status}, {printed} of {total} page(s) reported printed.",
        $"{pass}: {status}، طُبع {printed} من {total} حسب الطابعة.");
    public static string WaitingForPrinter(string pass, string status) => L($"{pass}: waiting for the printer ({status}).",
        $"{pass}: في انتظار الطابعة ({status}).");
    public static string WaitingForFlip => L("Waiting for you to flip the stack.", "في انتظار قلب الورق.");
    public static string FlipConfirmed => L("Flip confirmed. Starting pass 2.", "تم تأكيد القلب. تبدأ المرحلة 2.");

    public static string PaperJam => L("paper jam", "انحشار ورق");
    public static string OutOfPaper => L("out of paper", "نفد الورق");
    public static string PaperProblem => L("paper problem", "مشكلة في الورق");
    public static string ManualFeed => L("waiting for manual feed", "في انتظار التغذية اليدوية");
    public static string OutOfToner => L("out of toner", "نفد الحبر");
    public static string CoverOpen => L("cover open", "الغطاء مفتوح");
    public static string TrayFull => L("output tray full", "درج الإخراج ممتلئ");
    public static string Offline => L("printer offline", "الطابعة غير متصلة");
    public static string NotAvailable => L("printer not available", "الطابعة غير متاحة");
    public static string PrinterPaused => L("printer paused", "الطابعة متوقفة مؤقتاً");
    public static string NeedsAttention => L("printer needs attention", "الطابعة تحتاج إلى تدخل");
    public static string PrinterError => L("printer error", "خطأ في الطابعة");
    public static string JobPaused => L("job paused", "المهمة متوقفة مؤقتاً");
    public static string JobBlocked => L("job blocked", "المهمة محجوبة");
    public static string JobError => L("job error", "خطأ في المهمة");
    public static string Printing => L("printing", "جارٍ الطباعة");
    public static string Preparing => L("preparing", "جارٍ التحضير");
    public static string Queued => L("waiting in the queue", "في قائمة الانتظار");

    // ---- How to use ------------------------------------------------------
    public static string HelpMenu => L("&How to use", "طريقة الاستخدام");
    public static string HelpTitle => L("How to use", "طريقة الاستخدام");
    public static string HelpSubtitle => L("Printing on both sides takes five steps. You turn the paper over once.",
        "الطباعة على الوجهين في خمس خطوات، وتقلب الورق مرة واحدة.");
    public static string HelpChooseTitle => L("1. Choose your file", "1. اختر الملف");
    public static string HelpChooseText => L(
        "Click Browse, or drag a PDF or Word file onto the window. Then say whether the document is Arabic or English. To delete pages, add page numbers or change colours first, use the PDF Tools menu.",
        "اضغط «استعراض» أو اسحب ملف PDF أو Word إلى النافذة، ثم حدد لغة المستند: العربية أو الإنجليزية. ولحذف صفحات أو ترقيمها أو تغيير ألوانها قبل الطباعة استخدم قائمة «أدوات PDF».");
    public static string HelpCheckTitle => L("2. Check before printing", "2. راجع قبل الطباعة");
    public static string HelpCheckText => L(
        "Check the printer, paper size and number of pages. Preview shows every sheet and prints nothing.",
        "تأكد من الطابعة وحجم الورق وعدد الصفحات. زر «معاينة» يعرض كل ورقة دون أن يطبع شيئاً.");
    public static string HelpFrontTitle => L("3. Print the front sides", "3. اطبع وجوه الأوراق");
    public static string HelpFrontText => L(
        "Click Start job and confirm. Wait until the last sheet is out.",
        "اضغط «بدء الطباعة» وأكّد، ثم انتظر خروج آخر ورقة.");
    public static string HelpFlipTitle => L("4. Turn the stack over", "4. اقلب الرزمة");
    public static string HelpFlipText => L(
        "Turn the stack over along the long edge, put it back in the printer, then click Continue.",
        "اقلب الرزمة على الحافة الطويلة وأعدها إلى الطابعة، ثم اضغط «متابعة».");
    public static string HelpBackTitle => L("5. Collect your pages", "5. استلم أوراقك");
    public static string HelpBackText => L(
        "The back sides are printed. If you stopped at step 4, start the same file again to resume.",
        "تُطبع ظهور الأوراق. وإن توقفت عند الخطوة 4، فابدأ الملف نفسه من جديد للمتابعة.");
    public static string HelpTip => L(
        "First time with this printer? Try a document of 5 pages, to check how to reload the paper.",
        "أول استخدام لهذه الطابعة؟ جرّب مستنداً من 5 صفحات لتتأكد من طريقة إعادة وضع الورق.");

    // ---- What's new ------------------------------------------------------
    public static string WhatsNewMenu => L("&What's new", "ما الجديد");
    public static string WhatsNewTitle => L("What's new", "ما الجديد");
    public static string WhatsNewSubtitle => L("New in this version of the app.", "الجديد في هذا الإصدار من البرنامج.");
    public static string WhatsNewClose => L("Got it", "حسناً");
    public static string WhatsNewNone => L("There are no notes for this version.", "لا توجد ملاحظات لهذا الإصدار.");
    // Version 1.0.7
    public static string WhatsNewArabicOrderTitle => L("Arabic documents come out in order", "المستندات العربية تخرج مرتبة");
    public static string WhatsNewArabicOrderText => L(
        "Arabic documents now print in the same order as English ones, so the finished pages come out ready, with no need to put them in order by hand.",
        "تُطبع المستندات العربية الآن بترتيب المستندات الإنجليزية نفسه، فتخرج الأوراق جاهزة دون الحاجة إلى ترتيبها يدوياً.");
    public static string WhatsNewFacingTitle => L("Printers that put pages out face up", "الطابعات التي تُخرج الأوراق ووجهها لأعلى");
    public static string WhatsNewFacingText => L(
        "The first time you choose a printer, the app asks whether its pages come out face down or face up, and prints the back sides in the right order for it. The answer is remembered for each printer; change it any time with \"Pages come out\".",
        "عند اختيار طابعة لأول مرة يسألك البرنامج هل تخرج أوراقها ووجهها لأسفل أم لأعلى، ويطبع الظهور بالترتيب المناسب لها. تُحفظ الإجابة لكل طابعة، ويمكنك تغييرها في أي وقت من «تخرج الأوراق».");

    // Version 1.0.6
    public static string WhatsNewImagesTitle => L("JPG to PDF", "تحويل JPG إلى PDF");
    public static string WhatsNewImagesText => L(
        "In the PDF Tools menu. Make a PDF from one or more pictures (JPG, PNG, BMP, GIF or TIFF), one per page. Choose the orientation, page size and margin, put the pages in order in the preview, then save: the PDF opens ready to print. No open file is needed.",
        "في قائمة «أدوات PDF». أنشئ ملف PDF من صورة أو أكثر (JPG أو PNG أو BMP أو GIF أو TIFF)، كل صورة في صفحة. اختر اتجاه الصفحة وحجمها والهامش، ورتّب الصفحات في المعاينة، ثم احفظ: يُفتح الملف جاهزاً للطباعة. لا حاجة إلى فتح ملف أولاً.");
    public static string WhatsNewDeletePreviewTitle => L("Large page view in Delete pages", "عرض الصفحة مكبّرة في «حذف صفحات»");
    public static string WhatsNewDeletePreviewText => L(
        "Point at a page, or move with the arrow keys, to see it large beside the list, big enough to read. Click the large page to mark it for deleting.",
        "أشر إلى صفحة، أو تنقّل بمفاتيح الأسهم، لتظهر مكبّرة بجانب القائمة بحجم يمكن قراءته. اضغط الصفحة المكبّرة لتحديدها للحذف.");

    // ---- Tooltips --------------------------------------------------------
    public static string DocumentLanguageTip => L("The language of the document. Arabic and English print in the same order.",
        "لغة المستند. تُطبع العربية والإنجليزية بالترتيب نفسه.");
    public static string FacingAskTip => L("Not sure? Click to answer the question about how this printer puts pages out.",
        "غير متأكد؟ اضغط للإجابة عن سؤال كيف تُخرج هذه الطابعة الأوراق.");
    public static string FacingTip => L(
        "How the selected printer puts paper out: printed side down (most laser printers) or printed side up. It sets the order of the back sides and is remembered for this printer.",
        "كيف تُخرج الطابعة المختارة الورق: الوجه المطبوع لأسفل (معظم طابعات الليزر) أو لأعلى. يحدد ترتيب الظهور، ويُحفظ لهذه الطابعة.");
    public static string PrinterTip => L("The printer that gets both passes.", "الطابعة التي تُرسل إليها المرحلتان.");
    public static string PaperTip => L("The size of the paper loaded in the printer.", "حجم الورق الموجود في الطابعة.");
    public static string PagesTip => L("Counted from the first page. Lower it to print only the start of the document.",
        "تُحسب من الصفحة الأولى. قلّل العدد لطباعة بداية المستند فقط.");
    public static string PreviewTip => L("See the front and back of each sheet. Nothing is printed.",
        "عرض وجه كل ورقة وظهرها دون طباعة أي شيء.");
    public static string StartTip => L("Asks you to confirm, then prints the front sides.", "يطلب التأكيد ثم يطبع وجوه الأوراق.");
    public static string ContinueTip => L("Click after the stack is turned over and back in the printer.",
        "اضغط بعد قلب الرزمة وإعادتها إلى الطابعة.");
    public static string ResetTip => L("Clears the window, after you confirm.", "يمسح محتوى النافذة بعد التأكيد.");

    // ---- About window ----------------------------------------------------
    public static string AboutMenu => L("&About", "حول البرنامج");
    public static string AboutTitle => L("About", "حول البرنامج");
    public static string Version(string version) => L($"Version {version}", $"الإصدار {version}");
    public static string AboutDescription => L(
        "Prints PDF and Word files on both sides on printers without automatic duplex: the front sides first, then you flip the stack for the back sides.",
        "يطبع ملفات PDF و Word على الوجهين في الطابعات التي لا تدعم ذلك تلقائياً: الوجوه أولاً، ثم تقلب الورق لطباعة الظهور.");
    public static string FeatureLanguages => L("Arabic and English documents", "مستندات عربية وإنجليزية");
    public static string FeaturePreview => L("Preview every sheet before printing", "معاينة كل ورقة قبل الطباعة");
    public static string FeaturePrinters => L("Works with any installed printer", "يعمل مع أي طابعة مثبتة");
    public static string DevelopedBy => L("Developed by", "تطوير");
    public static string EmailCopied => L("No mail program was found. The email address has been copied.",
        "لا يوجد برنامج بريد. تم نسخ عنوان البريد الإلكتروني.");

    // ---- Updates ---------------------------------------------------------
    public static string CheckForUpdatesMenu => L("Check for &updates", "البحث عن تحديثات");
    public static string InstallUpdateMenu(string version) => L($"Install &update {version}...", $"تثبيت التحديث {version}...");
    public static string UpdateTitle => L("Update", "التحديث");
    public static string UpToDate => L("You have the latest version.", "لديك أحدث إصدار.");
    public static string UpdateAvailable(string version) => L($"Version {version} is available.", $"الإصدار {version} متاح.");
    public static string UpdateQuestion(string version) => L(
        $"Version {version} is available. Download and install it now?\n\nThe app closes and the setup opens.",
        $"الإصدار {version} متاح. هل تريد تنزيله وتثبيته الآن؟\n\nيُغلق التطبيق ويُفتح برنامج الإعداد.");
    public static string Downloading(string version) => L($"Downloading version {version}...", $"جارٍ تنزيل الإصدار {version}...");
    public static string CouldNotCheckUpdates(string error) => L($"Could not check for updates: {error}",
        $"تعذر البحث عن تحديثات: {error}");
    public static string CouldNotUpdate(string error) => L($"Could not update: {error}", $"تعذر التحديث: {error}");
    public static string DownloadDamaged => L("The downloaded file is damaged. Try again.", "الملف الذي نُزّل تالف. حاول مرة أخرى.");
    public static string SetupNotAllowed => L("The setup was not allowed to run.", "لم يُسمح بتشغيل برنامج الإعداد.");

    // ---- Preview window --------------------------------------------------
    public static string PreviewNote => L(
        "Assumes the sheet printed last in pass 1 is fed first in pass 2. " +
        "The preview cannot show whether your printer turns the back side upside down.",
        "تفترض المعاينة أن آخر ورقة طُبعت في المرحلة 1 تُسحب أولاً في المرحلة 2. " +
        "ولا يمكنها إظهار ما إذا كانت طابعتك تطبع الظهر مقلوباً رأساً على عقب.");
    public static string PreviousSheet => L("< Previous sheet", "الورقة السابقة");
    public static string NextSheet => L("Next sheet >", "الورقة التالية");
    public static string FrontPage(int page) => L($"Front: page {page}", $"الوجه: الصفحة {page}");
    public static string BackPage(int page) => page == DuplexPlan.Blank
        ? L("Back: blank", "الظهر: فارغ")
        : L($"Back: page {page}", $"الظهر: الصفحة {page}");
    public static string SheetNumber(int number, int count) => L($"Sheet {number} of {count}", $"الورقة {number} من {count}");
}
