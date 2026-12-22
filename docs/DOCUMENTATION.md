# Manual Duplex Printer: Solution Documentation

This is the official documentation of the solution, for anyone who develops or supports it.
It records the requirements, the design, the code map, the known issues, and how to verify
changes. End-user instructions are in the
[README](../src/ManualDuplexPrinter/README.md).

**Status (2026-12-11):** the solution builds with no warnings or errors. Full 5-page jobs
(Arabic and English) have run to completion with Microsoft Print to PDF, and reset, remembered
choices and cancelling the save prompt have been checked. Following the print queue was checked
with Microsoft Print to PDF and with jobs held in its queue. One 46-page Arabic job was sent to
the physical printer, before queue following was added; the result on paper has not been
recorded here. Completing a resumed job has not been verified. Word conversion was checked outside the
window with 5-page `.docx` and `.doc` files, a protected one and a fake one; opening and printing a
Word file in the app itself has not been tried. Deleting pages and adding page numbers were checked with
generated PDFs (rotated and cropped pages, both numbering languages, saving and reloading through the real
windows), not with documents from other programs, a Word file, or on paper. JPG to PDF was checked with generated
pictures (a sideways phone photo with an EXIF rotation, a transparent PNG, a damaged file) for every page size and
margin, and its window in both languages; not with real camera photos, from the menu end to end, or on paper. The update check and download
were tested against a local stand-in for GitHub, and the release steps of `build.ps1` with stand-ins for the
tools. No real release has been made, and updating an installed copy has not been tried.

---

## 1. Purpose and user context

The user (Mohamed) has a printer with no automatic duplex
printing. The manual double-sided workflow is:

1. Print the odd pages.
2. Flip the stack by hand.
3. Print the even pages in reverse order.

The documents are both **Arabic and English**. Before this app, the page math was done by
hand with Adobe Reader's "Odd pages / Even pages / Reverse order" print settings.

**The app automates that workflow** with a WinForms GUI:

- Choose a PDF or Word file (Browse or drag and drop) and a language (English or Arabic).
- Detect the page count automatically. Let the user correct it.
- Print pass 1 (odd pages).
- Pause and ask the user to flip the stack. Wait for a Continue click.
- Print pass 2 (even pages, reversed).
- Preview the finished sheets before printing.
- Show clear status: what is happening and which settings are applied.
- Reset the window to its startup state. (Pause and Stop were removed, see below.)
- Remember the last language and printer. Arabic is the default.

**Language:** the user communicates in Arabic and English. There are **two independent choices**:
the **interface language** (labels and messages, English or Arabic) and the **document language**,
which since 2026-12-22 does not change the page order (see section 4).

**Explicit user requirements (verbatim intent):**

- "the application should take the file, and ask me if it arabic or english"
- "detect the pages automatically and confirm it with me, allow me to correct it if the count is wrong"
- "then print the first patch, when done ask me to flip the papers in the printer to print the other side, then continue"
- "interface should be informative and tell me what is going on and what settings are applied"
- "option for me to interfere and stop the process at any time"

**Later changes requested by the user (2026-12-11), which override the above:**

- "make Arabic the default choice"
- "remove the pause and stop buttons"
- "add button to reset everything make the application as if it started now"
- "rememebr the last choices for (Language, Printer) and load them when the application start"
- "in addition to broose I want to select the file by drag and drop, validate the file type"
- "show a confirm dialog when reset button is clicked , don't reset directly"
- "in the UI make anything to inform the user that he can drop the file"
- Show the print queue's status and page count while printing, "genrally applicable to all printers
  according to the selected printer"
- "localizre the app, add option to show the label in Arabic, it's unrelated tot he langiage of the
  printed document"
- "remove Copies per side, it will always print one copy"
- "create a menu and move the interface language option to the menu"
- "add in the menu link to about form, and create modern nice looking form". Developer name
  "Mohamed Badr" (same in both languages), contact eng.ma.badr@gmail.com
- "update the main form of the application to be modern and have the same look and feel of the
  about form"
- "add option in the menu under settings to toggle the visibility of the log text area"
- "make it by default invisible and remeber my choice during the app restart"
- "adjust the form heigh according to the visibility of the logs don't make the height fixed"
- "create installer package and make this app available to run on all windows versions"
- "make the version increase automatically"
- Help the user use the application. Agreed: a "How to use" window, tooltips, and a picture guide at
  the flip step. The picture guide, and a flip drawing in "How to use", are **not built yet**: they
  wait for a paper test that shows how the stack must be reloaded.
- "I want to allow the user to print word files too preserving the logic and the rules of the main goal
  which is to print on both sides". This replaces the earlier "PDF only" decision.

- "there are two features in the website Ilovepdf I want to replicate to this application 1- delete pages
  from pdf 2- add page numbers ... when done save the output file and load it for printing directly"

- "move these two features to the menu, create topic "PDF Tools" and make these options under this"

- "I want to add a new feature to convert jpg to pdf, I want it similar to this feature on https://www.ilovepdf.com/jpg_to_pdf":
  one or more pictures; page orientation, page size and margin (No margin, Small, Big), by default Portrait, A4 and
  No margin; a real-time preview of the result; every change remembered as the next default; the PDF saved to disk and
  loaded ready to print (2026-12-19).

- "if I shared old version with a user I want the application to check if update is released and download it".
  The repository was then made public: "do the necessary update so that the build script add the release to
  github and it would be available for download and update the application to check for the latest version"

- "when print Arabic I have to flip the papers to be in the correct direction" (2026-12-22): Arabic no longer
  reverses the page order.

- Add a "Pages come out: face-down / face-up" setting: "when the user select a printer for first time ask him this
  question and remember the answer make it the default selection later every time the app start" (2026-12-22).
  It replaces the "Reverse page order" check box.

**Interview answers (decisions already made, do not re-ask unless the user asks):**

| Topic | Decision |
|---|---|
| Input types | PDF and Word (`.docx`, `.doc`, `.docm`); originally PDF only |
| What Arabic/English changes | Originally page order and flip direction. Since 2026-12-22 nothing in printing: the user reported that Arabic jobs (reversed order) had to be turned over by hand afterwards, so both languages use the same order and long edge. The order now follows the printer's face down / face up answer instead |
| Face down or face up | Asked the first time each printer is selected, remembered per printer in `settings.json`, changeable in the main window (2026-12-22) |
| Print method | Built-in PDF rendering (no Adobe dependency) |
| UI framework | WinForms, .NET 10 (originally .NET 8; upgraded 2026-12-11) |
| Flip edge | Long edge (book style) |
| Arabic back-side order | Same as English (2026-12-22, after the paper result above) |
| Checking before printing | Preview window; the 2-page test print button was removed at the user's request (2026-12-11) |
| Stop/resume | No Pause or Stop buttons (removed 2026-12-11); save progress and offer resume |
| Paper / copies | A4 by default, selectable. Always one copy; the copies control was removed (2026-12-11) |

---

## 2. Project layout

```
<repository root>/
├── Printer.slnx                     # Solution file
├── CLAUDE.md                        # Short guidance for Claude Code
├── docs/
│   ├── DOCUMENTATION.md             # This file
│   └── RELEASE.md                   # How to publish a new version
├── installer/
│   ├── build.ps1                    # Publishes x64, x86 and ARM64, then compiles the setup
│   └── ManualDuplexPrinter.iss      # Inno Setup 6 script
└── src/ManualDuplexPrinter/
    ├── ManualDuplexPrinter.csproj   # net10.0-windows10.0.19041.0, WinForms, Nullable disabled, ImplicitUsings enabled
    ├── Program.cs                   # [STAThread] Main -> ApplicationConfiguration.Initialize(); Application.Run(new MainForm())
    ├── MainForm.cs                  # The whole UI (built in code, no .Designer.cs) and the job orchestration
    ├── PdfPageRenderer.cs           # Windows.Data.Pdf wrapper: open PDF, page count, render page to Bitmap
    ├── WordConverter.cs             # Word file to PDF bytes, using the installed Microsoft Word
    ├── app.ico                      # Exe and window icon (16 to 256 px)
    ├── PreviewForm.cs               # Sheet-by-sheet preview window
    ├── PdfEditor.cs                 # Delete pages, add page numbers, change colours, pictures to PDF, page-list text (PDFsharp)
    ├── DeletePagesForm.cs           # Choosing pages to delete
    ├── PageNumbersForm.cs           # Page number options with preview
    ├── ColorsForm.cs                # Colour options (greyscale, black and white, tint) with preview
    ├── ImagesToPdfForm.cs           # JPG to PDF: pictures, their order and page layout, with a live preview
    ├── AppSettings.cs               # Remembered languages, printer, log, and JPG to PDF layout (JSON)
    ├── DuplexPlan.cs                # DuplexPlan (page sequences), PageLayout (placement), JobState (JSON)
    ├── PrintQueue.cs                # Reads a job's status from the selected printer's Windows queue
    ├── UpdateChecker.cs             # Finds and downloads a newer GitHub release
    ├── Strings.cs                   # Every on-screen text, English and Arabic side by side
    ├── Dialogs.cs                   # Message dialogs with localized buttons and right-to-left layout
    ├── AboutForm.cs                 # About window: description, version, developer and email
    ├── HelpForm.cs                  # "How to use" window: the steps of a job with icons
    ├── WhatsNew.cs                  # New features of each version, and which to show at startup
    ├── WhatsNewForm.cs              # "What's new" window
    ├── PrinterFacingForm.cs         # Face down / face up question: two cards with a drawing of the output tray
    ├── IconButton.cs                # Small round icon button (the question mark beside "Pages come out:")
    ├── Theme.cs                     # Colours, header band, button and menu styles shared by the windows
    ├── ProgressLine.cs              # Thin accent-coloured progress bar
    └── README.md                    # User-facing build and usage notes
```

There is **no designer file**. All controls are created as fields and laid out in
`MainForm.BuildLayout()`. Keep it that way unless the user asks for a designer.

**Build target:** `net10.0-windows10.0.19041.0`. This TFM is required for `Windows.Data.Pdf`
and the WinRT `Windows.Storage` APIs. Do not change it to plain `net10.0` without replacing the
PDF engine.

---

## 3. Architecture

```
            +-------------------+
            |    Program.cs     |  entry point
            +---------+---------+
                      |
            +---------v---------+
            |     MainForm      |  UI + job orchestration (single class)
            +----+---------+----+
                 |         |
   +-------------v--+   +--v-------------------+
   | PdfPageRenderer|   |  DuplexPlan / JobState|
   | (Windows.Data. |   |  (pure logic + JSON)  |
   |  Pdf, WinRT)   |   +-----------------------+
   +----------------+
                 |
          System.Drawing.Printing.PrintDocument  -> Windows print spooler -> selected printer
                                                          ^
          PrintQueue (winspool.drv) ----------------------+  job status
```

### 3.1 Threading model (important)

- All UI code runs on the **UI thread**.
- `PdfPageRenderer.OpenAsync` and `RenderPage` run work on the **thread pool** via `Task.Run`.
  This avoids WinRT async deadlocks on the UI thread.
- `RenderPage` is **synchronous** from the caller's point of view. It calls
  `Task.Run(...).GetAwaiter().GetResult()`. It is called from inside `PrintPage`, which runs on
  the UI thread. This is safe because the render task does not need the UI thread.
- `PrintDocument.Print()` is **blocking**: the main window does not respond while a pass is sent.
  Cancelling is possible from the Windows "Printing" box, which runs on its own thread.
  Do not run `Print()` on a background thread without also marshalling UI updates.
- The flip prompt uses a `TaskCompletionSource<bool>` (`_flipGate`), which is non-null only
  while waiting. Continue completes it; Reset cancels it, then awaits `_job` before resetting.
- After `Print()` returns, `FollowQueueAsync` polls the queue every 500 ms. The queue is read on
  the thread pool, because an unreachable network printer can be slow to answer. The window
  responds during this time. `_queueWait` is non-null only then, and Reset cancels it.

### 3.2 State machine for a job (`RunJobAsync`)

```
start
  |
  v
[if !FrontPassDone] PrintPass(FrontPass) -> FrontPassDone = true -> save state
                    FollowQueueAsync (job deleted -> undo the save, cancel)
  |
  v
[if !BackPassDone]
    if BackPass nonempty -> WaitForFlipAsync (Continue button)
    PrintPass(BackPass)  -> BackPassDone = true -> save state
    FollowQueueAsync (job deleted -> undo the save, cancel)
  |
  v
clear state file -> "Job complete"

Print cancelled, or Reset at the flip -> OperationCanceledException -> completed passes stay saved
Any other exception -> "Error: ..." in status and log
```

Resume semantics: the state file records only **pass-level** completion and is first written
when pass 1 finishes. Cancelling during pass 1 saves nothing, so the next Start is a fresh job.
Reset or close at the flip prompt, or cancelling during pass 2, resumes at the flip prompt.
A pass is saved as soon as it is handed to Windows, so closing or resetting while the printer is
still working keeps it as done: what was sent goes on printing. Page-level resume is listed as
a possible enhancement in section 8.

An older state file is not removed when a new job starts. If the user answers "No" (start
over) or runs a different job, then cancels during pass 1, the older state remains and can
still be offered for its own file and settings.

---

## 4. Core logic: page sequences (`DuplexPlan.cs`)

`DuplexPlan.Build(int totalPages, bool faceUp)` returns `FrontPass`, `BackPass` and `FaceUp`.

| Printer output | FrontPass (odd) | BackPass (even) |
|---|---|---|
| Face down (`faceUp = false`) | 1, 3, 5, ... ascending | ... 6, 4, 2 (descending); starts with a blank for odd counts above 1 |
| Face up (`faceUp = true`) | 1, 3, 5, ... ascending | 2, 4, 6, ... (ascending); ends with a blank for odd counts above 1 |

Example with 5 pages: face down, front `1, 3, 5` and back `blank, 4, 2`; face up, front `1, 3, 5`
and back `2, 4, blank`.

**Feed model.** The user turns the pass-1 stack over along the long edge and puts it back in
the tray, which feeds from the top. Face down, the stack comes out with the sheet printed last
on top, printed side down; as the plan has always assumed, that sheet is fed first. Face up, the sheet printed last is on top printed side up; turned
over, the sheet printed first is fed first. `DuplexPlan.Sheets()` applies the model chosen by
`FaceUp` to list each sheet's front and back, and the preview window uses it. With an odd count
the last sheet has no back, hence the blank (`DuplexPlan.Blank`, value 0), which keeps the
following backs in step (face down) or brings the last sheet out with the others (face up).

**Finished stack.** Face down, pass 2 comes out with page 1 on top, ready to read. Face up, it
comes out with the last sheet on top, so the app tells the user to turn it over at the end
(`Strings.FinishedFaceUp`).

**Face down or face up** is a property of the printer, not of the document. The app asks the
first time each printer is selected (`MainForm.ShowFacing(ask: true)`, also from `OnShown` for
the printer chosen at startup) and stores the answer in `AppSettings.FaceUpPrinters`, a map from
printer name to `true` (face up) or `false` (face down). Closing the question leaves face down
and asks again next time. The face-up order is derived from the paper path and has not been
printed on a face-up printer yet.

**Why the language does not change the order.** Page n goes on the same sheet and side in any
language: sheet k carries pages 2k-1 and 2k, and with portrait pages a long-edge flip gives the
same back orientation whichever long edge is the binding. Until 2026-12-22 Arabic reversed both
passes, which paired the same pages but made the finished stack come out in the opposite order;
the user reported having to turn the Arabic output over by hand. Any further change must be made
in `DuplexPlan.Build` only, so the rest of the app needs no edits.

**Known edge cases:**
- `totalPages = 0` produces empty lists. The UI prevents this via `Pages to print >= 1`.
- `totalPages = 1` produces an empty `BackPass`. The app skips the flip prompt in that case.

`JobState` (same file) is a plain POCO serialized with `System.Text.Json`:

| Field | Meaning |
|---|---|
| `FilePath` | Full path of the file the job was created for |
| `FileModified` | The file's last-write time when it was opened (null in older state files) |
| `TotalPages` | Number of pages in the job (may be less than the PDF's real count) |
| `ArabicOrder` | Written by versions up to 1.0.6 when pass 1 was printed in reverse; such a job is never resumed |
| `FaceUp` | Whether the job was planned for a face-up printer |
| `FrontPassDone` | Pass 1 handed to the print queue and not deleted from it |
| `BackPassDone` | Pass 2 handed to the print queue and not deleted from it |
| `SavedAt` | Timestamp, updated on each save |

Storage: `%LOCALAPPDATA%\ManualDuplexPrinter\job-state.json`.
`JobState.Load()` returns `null` if the file is missing or corrupt. `JobState.Clear()` deletes it.

A resume is offered only when: the file matches, the job is not complete, the total pages
match, `ArabicOrder` is false, and `FaceUp` matches the current choice. A changed `FileModified` rules it out (see 5.1).

---

## 5. PDF handling (`PdfPageRenderer.cs`)

- `CheckIsPdf(path)`: returns why a file is refused, or null. Requires a `.pdf` extension and a
  `%PDF-` signature in the first 1024 bytes.
- `OpenAsync(path)`: `StorageFile.GetFileFromPathAsync` then `PdfDocument.LoadFromFileAsync`.
- `PageCount`: `PdfDocument.PageCount`.
- `RenderPage(pageNumber, dpi)`: **1-based** page number. Converts to 0-based for
  `GetPage`. Size is `page.Size` (device-independent units, 1/96 inch) times `dpi / 96`.
  Renders to PNG via `InMemoryRandomAccessStream`, copies the bytes into a `MemoryStream`,
  decodes to `Bitmap`, then returns a **clone** so the stream can be disposed.
  Callers must dispose the returned `Bitmap`.
- Print resolution is `MainForm.PrintDpi` (200). The preview renders at 80 dpi.

**Known risks (verify first when something breaks):**
1. `StorageFile.GetFileFromPathAsync` from an unpackaged WinForms app may fail for some
   paths or permission contexts. If it does, fall back to opening a stream via
   `System.IO.File` and `IRandomAccessStream` from `.AsRandomAccessStream()`.
2. Rotated PDF pages are not corrected. Rendering uses the page's own orientation.
3. `PageLayout.Place` centres each page on the paper at its real size and shrinks it only if
   it is larger than the paper. Printer margins are not added, so content inside the
   printer's unprintable edge is clipped. No per-page paper size or orientation switching,
   so a landscape page is shrunk onto portrait paper.
4. `Dispose()` sets `_doc = null`. Calling `RenderPage` after dispose throws a
   NullReferenceException. The UI disposes the old renderer only when a new file is opened,
   and disables Browse during a job.

---

## 5.1 Word files (`WordConverter.cs`)

A Word file is converted to PDF once, when it is opened. Preview, page order, printing and the flip are
then the same as for a PDF, and both passes use that one conversion even if the file is edited meanwhile.

- `Handles` goes by extension (`.docx`, `.doc`, `.docm`); `Check` requires a zip, OLE or RTF signature.
- `ToPdfAsync` automates Word through late-bound COM on its own STA thread: opened read-only, macros
  disabled, alerts off, exported with `ExportAsFixedFormat`. The temporary PDF is read into memory and
  deleted. Word is quit unless another document has appeared in it.
- Microsoft Word is required; without it the file is refused with a message. PDFs do not need it.
- While converting, the controls are disabled (`SetRunning`). There is no timeout or cancel.
- The state file stores the file's last-write time. If it differs, the job is not resumed and the user is
  asked whether to start over.

---

## 5.2 Editing (`PdfEditor.cs`)

`Windows.Data.Pdf` only reads, so writing uses the **PDFsharp** NuGet package, pinned to **6.2.4** (MIT).
Do not upgrade it without checking the licence: 6.5.0 throws `PdfSharpLicenseException` without a licence key.

- `MainForm.EditAsync`: editing window, then Save dialog (cancelling returns to the window), then the new file
  is written and opened with `OpenFileAsync`. Saving over the opened file is refused. A PDF changed on disk
  since it was opened is not edited. A Word file is edited from its converted PDF.
  The suggested name is `name (tag).pdf`, the tag being pages deleted, numbered, greyscale, black and white or tinted.
- `DeletePages` copies the kept pages into a new document, so document-level items such as bookmarks can be lost.
- `DeletePagesForm` shows the pages as small pictures (24 dpi) and, beside them (mirrored in Arabic), the page under
  the pointer or the keyboard focus shown large (`PagePreview`), because the small pictures are too small to read.
  The large page appears at once from the small picture, fading and growing in over the last one (180 ms), and
  120 ms after the pointer rests it is redrawn sharp at the preview's own size (at most 300 dpi). The last six
  sharp pages are kept. Clicking the large page marks or keeps it, like clicking its small picture. Added by
  request in place of a zoom on hover, which would cover the neighbouring pages.
- `AddPageNumbers` appends to each page. `NumberOutline` builds the number as a GDI+ outline in Arial, placed
  on the page as seen; the preview and the output both use it. Outlines give Arabic shaping and need no PDF
  font. `Stamp` maps them through the crop box and rotation.
- Even-page mirroring and the `of N` total follow the position in the file and the numbered range respectively.
- The numbering language is chosen in the window; it does not follow the document language.
- `ConvertColors` renders each page at 200 dpi (`PdfPageRenderer`), recolours it with `Recolor` (luminance
  greyscale; threshold to black or white; tint maps black to the chosen colour and white to white) and draws it
  as a full-page image on a new page of the same size. Black and white is saved as PNG, the others as JPEG
  (quality 90). Text becomes a picture. The preview uses the same `Recolor`. True colorization of a black and
  white original is not attempted; it would need an AI model. Added by request in v1.0.4; checked headlessly
  on a generated PDF, not on paper.
- **JPG to PDF** (`MainForm.ImagesToPdf`, window `ImagesToPdfForm`) needs no open file. It asks for pictures first
  (JPG, PNG, BMP, GIF, TIFF; `PictureFile.Check` goes by extension, `PictureFile.Load` refuses what GDI+ cannot read),
  then shows the window, then the Save dialog (suggesting the first picture's name with `.pdf`), then saves and opens
  the result through `MainForm.SaveAndOpenAsync`, which the other tools use too. Cancelling the Save dialog returns
  to the window with the pictures kept.
- The window's options follow iLovePDF's look: orientation and margin are cards with a small drawing (`ChoiceCard`, a
  radio button painted by hand, so arrow keys still move between them), page size is a drop-down. Pages are reordered
  by dragging one over another: it takes that page's place at once, and Escape or a drop outside the pages puts it
  back. Holding it near the top or bottom edge scrolls. There are no buttons beside the
  pages: an empty dashed page with a "+" (`AddTile`, always the last control in the list) asks for more pictures, and
  each page has a small × in its top corner that removes it (Delete also removes the selected page).
- `ImagePdfOptions.Layout` is the single source for page size and picture placement; the window's page tiles and
  `PdfEditor.ImagesToPdf` both use it. A4 is 595.28 × 841.89 pt, US Letter 612 × 792 pt, swapped for landscape. Fit
  makes the page the picture's size at its own resolution (96 dpi if it has none) plus the margins, and ignores the
  orientation (greyed out). Margins: none, Small 10 mm, Big 20 mm. The picture keeps its proportions and is scaled,
  up or down, to the largest size inside the margins, centred.
- Pictures are turned upright from their EXIF orientation (phone photos). An upright JPEG is embedded unchanged;
  a turned JPEG is re-encoded as JPEG (quality 95); other formats are stored as PNG. Only the first frame of a GIF
  or multi-page TIFF is used. The preview uses thumbnails of at most 300 px.
- The layout is saved to `settings.json` (`ImagesToPdf`) as soon as it changes, even if the window is then
  cancelled, and shown the next time. `ImagePdfOptions.Valid` replaces values a hand-edited file cannot hold.
  `MainForm.RememberChoices` loads the file before saving, so it keeps this value.

---

## 5.3 Updates (`UpdateChecker.cs`)

- `FindAsync` reads `releases/latest` of `mohamedbadr/ManualDuplexPrinter` through the GitHub API, which skips
  drafts and pre-releases. A release counts if its tag (`v1.2.3`) is newer than the assembly version and it has a
  `ManualDuplexPrinter-Setup-*.exe` asset. The repository must stay **public**; the app holds no token.
- `DownloadAsync` saves the setup in `%TEMP%\ManualDuplexPrinter-update\`, checks it against the SHA-256 that
  GitHub reports, and gives up after 30 seconds without data.
- `MainForm.CheckForUpdate` runs after the window is shown. At startup a failure is only logged, and the user is
  asked only if the app is idle with no other window open; otherwise the menu item offers the update.
- `MainForm.OfferUpdate` downloads with the controls disabled, starts the setup and closes the app. The menu item
  is disabled during a job. Settings and a saved job survive the update.
- The setup is not code-signed, so the download is only as trustworthy as the GitHub account.
- Copies of version 1.0.3 and earlier have no update check and must be updated by hand once.

### 5.3.1 What's new

- `WhatsNew.Releases` lists the new features of each version, newest first; the texts are in `Strings`
  (`WhatsNew...`, both languages). **Before each release, add an entry for the version `build.ps1` will
  make** (the csproj number plus one). The GitHub release notes are still generated from commits and are
  not shown in the app.
- `MainForm.OnShown` calls `WhatsNew.ForStartup` with `LastSeenVersion` from `settings.json`, then saves the running
  version there. A first install (`HelpShown` not yet set) shows "How to use" and no notes. After an update it
  shows every version newer than the one last seen, up to the running one. With no `LastSeenVersion` (an update from
  1.0.5 or earlier) it shows only the running version's notes. Nothing opens when there are no notes.
- The "What's new" menu item always shows every entry in `WhatsNew.Releases`, the latest first, even one newer than the
  running version (such as a development build before `build.ps1` raises the number), or a message if there are none.

---

## 6. UI (`MainForm.cs`)

### 6.1 Controls (fields, in layout order)

| Field | Type | Purpose |
|---|---|---|
| `_pdfMenu` > `_deletePagesItem` / `_numberPagesItem` / `_colorsItem` | Menu items | "PDF Tools": open `DeletePagesForm` / `PageNumbersForm` / `ColorsForm`; see 5.2. Disabled during a job |
| `_pdfMenu` > `_imagesItem` | Menu item | "JPG to PDF...": choose pictures, then `ImagesToPdfForm`; see 5.2. Works with no file open. Disabled during a job |
| `_settingsMenu` > `_interfaceMenu` | Menu items | Interface language: `_englishInterfaceItem` / `_arabicInterfaceItem`, the current one ticked. Disabled during a job |
| `_settingsMenu` > `_showLogItem` | Menu item | Ticked while the log is shown; `ShowLog` hides `_logFrame`. Saved as `ShowLog` (default off). Works during a job |
| `_settingsMenu` > `_updateItem` | Menu item | "Check for updates", or "Install update N" once found; see 5.3. Disabled during a job |
| `_helpItem` | Menu item | Opens `HelpForm` (F1). Also opened once by `OnShown`, until `HelpShown` is saved |
| `_whatsNewItem` | Menu item | Opens `WhatsNewForm` with every entry, the latest first; also opened once after an update, see 5.3.1 |
| `_aboutItem` | Menu item | Opens `AboutForm` |
| `_tips` | ToolTip | Hints on the settings and buttons, set by `ApplyTips`. Windows shows none on a disabled control |
| `_fileBox` | TextBox (read-only) | Shows the chosen file's path (always left to right) |
| `_browseButton` | Button | Opens OpenFileDialog, calls `BrowseButton_Click` |
| `_dropZone` | Label | Dashed drop hint; highlighted while a file is dragged over the window, greyed during a job |
| `_englishRadio` / `_arabicRadio` | RadioButton | Document language (Arabic by default). Remembered; does not change the page order |
| `_faceDownRadio` / `_faceUpRadio` | RadioButton | "Pages come out", the row below the printer. Shows the selected printer's answer from `AppSettings.FaceUpPrinters` (face down if never asked); a click saves it for that printer. Drives `DuplexPlan.Build` |
| `_facingAskButton` | `IconButton` (circled question mark, accent colour, round tint on hover, ring on keyboard focus) | Beside the "Pages come out:" label (`AddRow`'s `besideLabel`). Opens the face down / face up question (`AskFacing`) for the selected printer, even if it was answered before. Disabled during a job |
| `_printerCombo` | ComboBox | Installed printers from `PrinterSettings.InstalledPrinters` |
| `_paperCombo` | ComboBox (DisplayMember = `PaperName`) | Paper sizes for the selected printer; A4 preferred |
| `_pagesUpDown` | NumericUpDown | Pages to print. Max = detected page count |
| `_pageCountLabel` | Label | Shows "detected N page(s)" |
| `_summaryLabel` | Label | Current settings and a preview of both passes |
| `_previewButton` | Button | Opens `PreviewForm` for the current settings |
| `_startButton` | Button | Full job (confirm, resume check, run) |
| `_continueButton` | Button | Completes `_flipGate` |
| `_resetButton` | Button | Confirms (default No), then `ResetToStartup()`; also abandons a job waiting for the printer or the flip |
| `_stepLabel` | Label (bold) | Current step, shown as the status line |
| `_progress` | ProgressLine | Pages sent, then pages the queue reports printed (moving bar if it reports none) |
| `_log` | TextBox (multiline, read-only) | Timestamped log |

Layout, top to bottom: menu bar, header band (`Header()`), then a `TableLayoutPanel` body. Field
rows (label + content) are built by `AddRow`, full-width blocks (drop zone, summary, actions,
status, progress) by `AddWide`, and the log fills the last row. The body scrolls when the window
is too short; `AutoScrollMinSize` is set by hand because the stretching log row hides the height.

Style: colours and button styles come from `Theme`; do not hard-code colours elsewhere. Start and
Continue are filled (`Theme.Primary`, grey while disabled), other buttons outlined. Form fields stay
native Windows controls. `ProgressLine` replaces `ProgressBar`, which cannot be recoloured; it
repaints immediately because `Print()` blocks the UI thread. The preview window is not restyled.

### 6.2 Event wiring (`WireEvents`)

- Language changes call `UpdateSummary()` (and Arabic saves the choice).
- Printer change calls `ShowFacing(ask: false)`, then, outside startup, `BeginInvoke(ShowFacing(ask: true))`, which
  calls `AskFacing` (the question: `PrinterFacingForm`, which highlights the saved answer with a tick and answers on one click of a card) when the printer has no saved answer. The icon beside
  the label calls `AskFacing` directly. `OnShown` calls `ShowFacing(ask: true)` once.
  `FacingChanged` saves a click on either radio button with `RememberFacing`; `_showingFacing` stops that while
  the buttons are set from settings.
- Printer change calls `LoadPaperSizes()` and then `UpdateSummary()`.
- The window accepts a dropped file whenever Browse is enabled. Browse and drop both go through
  `OpenFileAsync`, which calls `WordConverter.Check` or `CheckIsPdf`. A refused file leaves the current one loaded.
- `FormClosing` asks for confirmation if the app is waiting for the printer or at the flip prompt.
- The log can be hidden, so anything the user must see also goes to the status line or a dialog.
- `FitHeight()` sets the window height: the content, plus the log when shown (240 px at first, then
  whatever it was resized to before hiding; not saved between runs), capped at the screen. It runs at
  load, on toggling the log, and, while the log is hidden, whenever the content height changes. A
  maximized window is left alone.
- Language, printer and log visibility changes call `RememberChoices()`, which writes `AppSettings` to
  `%LOCALAPPDATA%\ManualDuplexPrinter\settings.json`. Nothing is written while `_starting`.
- `ResetToStartup()` runs at launch and on Reset, so both give the same state. It reloads the
  remembered choices and does not delete the saved job.

### 6.2.1 Interface language

- All texts come from `Strings` (`Strings.Arabic` selects the language). Do not write literal
  on-screen text elsewhere. A hand-written class is used instead of `.resx`, so both languages sit
  together and a missing text is a compile error.
- `ApplyInterfaceLanguage()` re-sets every text and mirrors the window (`RightToLeft` and
  `RightToLeftLayout`). It runs at startup and from `ChooseInterfaceLanguage` (the menu). Lines already in
  the log stay in the language they were written in.
- Use `Dialogs`, not `MessageBox`: `MessageBox` buttons follow the Windows display language.
- The choice is saved as `ArabicInterface` in `settings.json`. English is the default.
- Not translated, because Windows or the driver supplies them: the file-open dialog's own
  controls, the "Printing" box, error messages from exceptions, and driver status text.

### 6.3 Job entry points

- `StartButton_Click`: validates, shows a confirm dialog with the plan preview, checks for a
  resumable state (Yes = resume, No = start over, Cancel = abort), then calls
  `RunJobAsync(state, plan)`.
- `ShowPreview`: opens `PreviewForm` as a modal dialog. It shows one sheet at a time (front
  and back) and sends nothing to the printer.

### 6.4 Printing (`PrintPass`)

- Creates a `PrintDocument` per pass.
- Sets `PrinterSettings.PrinterName`, `Copies = 1`, `Duplex = Simplex`, and
  `DefaultPageSettings.PaperSize`.
- `PrintPage` handler, once per page:
  1. Updates the status line.
  2. For a blank entry, draws an invisible pixel so the driver still feeds the sheet.
  3. Otherwise renders the page at `PrintDpi` and draws it where `PageLayout.Place` says,
     corrected for the printer's hard margins.
  4. Advances the index, updates the progress bar, sets `HasMorePages`.
- After `Print()`, fewer pages drawn than requested means it was cancelled, which raises
  `OperationCanceledException`. A cancelled print does **not** mark the pass as done.
- Returns the queue job name, which has a random suffix so it can be found again.

### 6.4.1 Following the print queue (`FollowQueueAsync`, `PrintQueue`)

`PrintQueue.Find(printer, documentName)` uses `OpenPrinter`, `EnumJobs` (level 1) and
`GetPrinter` (level 6) from `winspool.drv`, so it works for any installed printer.

| What the queue shows | Result |
|---|---|
| Job waiting, printing or held up | Status line shows the problem or activity; keep waiting |
| Job marked printed or complete | Pass sent (then see 6.4.2) |
| Job marked deleting | Pass cancelled, not saved |
| Job gone, no problem when last seen | Pass sent (then see 6.4.2) |
| Job gone, had a problem when last seen | Ask "Did all the sheets of this pass print?" (default No) |
| Queue cannot be read three times in a row | Log it and treat the pass as sent |

**Limits.** "Done" means Windows finished sending the job, not that the paper is out. Page
counts, paper out, jams and similar appear only if the driver and connection report them. A
healthy job deleted so quickly that it is never seen as deleting counts as printed.

### 6.4.2 The printer's own status (`WatchPrinterAsync`)

Requested as "the logs reflect the live status of the printer", after a pass was logged as finished
while the printer was still printing it. The first version waited for the printer to say it was idle;
the user then reported that the printer had completed and the app did not respond. **Nothing waits
for this status now.**

`PrintQueue.ReadPrinterState(printer)` reads the `STATUS:` field of the printer's IEEE 1284 device ID
through the Windows Bidi interface (`IBidiSpl`). `WatchPrinter` starts reading it in the background
when the flip prompt appears and when the job ends. Continue, Reset and a new job stop it.

| What the printer reports | Result |
|---|---|
| Anything but idle, such as `BUSY` | Logged once per change |
| `IDLE`, `READY`, `SLEEP` or `POWERSAVE` three times, 2 s apart | Logged; the status line says the printer has finished |
| No status field (3 tries), or silent for 30 tries after answering | Logged; stop reading |
| Still not idle after about 15 minutes | Stop reading |

Observed on one USB printer: `BUSY` for minutes after the last sheet, once for more
than half an hour with an empty queue; the cause is not known. Microsoft Print to PDF and OneNote
report nothing. Network printers are untested.

### 6.5 Flip prompt (`WaitForFlipAsync`)

- Sets the status text, enables `_continueButton`, and awaits `_flipGate`.
- The flip message text is in `RunJobAsync`. Edit it there.
- The flip instruction is generic. It does not tell the user which tray side to load. A short
  physical print is the check for orientation.

### 6.6 Status and log helpers

- `SetStep(text)`: sets the status line.
- `Log(message)`: appends a timestamped line.
- `UpdateSummary()`: rebuilds the settings and plan preview.
- `Describe(list)`: shows up to 12 page numbers, then "... (N pages)".
- `SetRunning(bool)`: enables and disables controls during a job. Start, Preview, Browse,
  printer, paper, pages, language, face down / face up, and Reset are disabled while running.
  `WaitForFlipAsync` enables Continue and Reset; `FollowQueueAsync` enables Reset.

---

## 7. Known issues and limitations

| # | Gap | Impact | Suggested fix |
|---|---|---|---|
| 1 | No paper result recorded yet | Feed order, back-side orientation and the blank side are unconfirmed (some drivers skip blank pages) | Print a 5-page document |
| 2 | New orders not yet confirmed on paper | The reversed Arabic order made the user turn the finished stack over by hand (2026-12-22); the fix, and the face-up order, have not been printed yet | Print a 5-page document on a face-down and on a face-up printer |
| 3 | `Print()` blocks the UI thread | The window does not respond while a pass is sent; cancel from the Windows "Printing" box | Print on a dedicated STA thread with `Invoke` |
| 4 | Resume is pass-level only | Cancelling during pass 1 reprints all of pass 1 | Store last printed page index per pass and skip printed pages on resume |
| 6 | Page count can only be lowered | User cannot print pages beyond what was detected | Probably not needed |
| 7 | Some system texts are not translated | The "Printing" box, file dialog controls and error details may be in English | Replace the print status box with an own one |
| 8 | Word files need Microsoft Word | Without Word they are refused; a hung Word leaves the window disabled | Add a timeout; another converter |
| 9 | No printer capability checks | Choosing an unsupported paper size fails at print time | Validate with `PrinterSettings.IsValid` and `PaperSizes` |
| 10 | No automated tests | Regressions are not caught | Extract `DuplexPlan` tests (pure logic) first |
| 11 | Print rendering is always 200 dpi | Large documents use more memory and time per page | Make dpi configurable |
| 12 | Flip direction is fixed to long edge | Short-edge users must edit the code | Add a radio button and rotate the back pass if needed |
| 13 | `JobState.SavedAt` is written but never shown | Minor | Show "last saved" in the UI or remove the field |
| 14 | Renderer is not thread-safe | Using it from two threads at once is unsafe | Current code uses it from one job at a time only |

---

## 8. Suggested enhancements (not requested, do not implement without asking)

- Page-level resume (store `LastPrintedPage` per pass).
- Short-edge flip option.
- Remember last file and settings (store in `JobState` or a separate settings file).
- Print a test sheet with alignment marks.
- Use `PrinterSettings.Duplex` detection to warn if the printer supports duplex.

---

## 9. How to build and verify

### Build, run, publish
Run from the repository root:
```
dotnet build Printer.slnx
dotnet run --project src/ManualDuplexPrinter
dotnet publish src/ManualDuplexPrinter -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
Building requires the .NET 10 SDK or newer. The publish command produces a single self-contained
exe and is optional.

### Installer and release
The step-by-step guide, with the tools the machine needs, is in [RELEASE.md](RELEASE.md).

```
pwsh installer\build.ps1              # build and release on GitHub
pwsh installer\build.ps1 -NoRelease   # build the setup only
```
Needs Inno Setup 6 (`winget install JRSoftware.InnoSetup`). The result is
`artifacts\installer\ManualDuplexPrinter-Setup-<version>.exe`, with the next version number (see below).

- Releasing needs the GitHub CLI, signed in (`winget install GitHub.cli`, then `gh auth login`). Before
  building, the script requires a clean working tree, a pushed commit and an unused version. It then creates the
  release `v<version>` on that commit, with generated notes and the setup attached. Installed copies offer it
  at their next start.
- Each run raises the last number of `Version` in the csproj, after the build and release succeed; commit and
  push that change. The tagged commit therefore still shows the previous number. `-SameVersion` builds without
  raising it. `dotnet build` and `dotnet run` never change it.
- One setup holds self-contained x64, x86 and ARM64 builds and installs the matching one, so the
  target needs no .NET runtime.
- Supported: Windows 10 1607 (build 14393) and later, and Windows 11. This is set twice, as
  `SupportedOSPlatformVersion` in the csproj and `MinVersion` in the `.iss`; keep them equal.
  Windows 7, 8 and 8.1 would need another .NET version and PDF engine.
- Installs per user without administrator rights; all users can be chosen. Setup texts are in
  English or Arabic. Uninstalling keeps `%LOCALAPPDATA%\ManualDuplexPrinter\`.
- The setup and exe are not code-signed, so SmartScreen may warn.
- Checked on Windows 11 x64 only: silent per-user install, launch, uninstall, and launch of the x86
  build. Windows 10, 32-bit Windows and ARM64 are untested.

### Manual test checklist
1. Start the app with no `settings.json`. Arabic is selected and the Windows default printer is chosen. After
   "How to use" is closed, the app asks whether that printer puts pages out face down or face up; answer Face down.
2. Browse to a 1-page PDF. Page count shows 1. Start should print pass 1 only (no flip prompt).
3. Browse to a 5-page PDF and choose English. Summary shows front `1, 3, 5` and back `blank, 4, 2` in English mode.
4. Switch to Arabic: the summary is unchanged. Choose Face up: back becomes `2, 4, blank`, and Preview still shows
   1 / 2, 3 / 4 and 5 / blank. Choose Face down again.
5. Set Pages to print to 3. Summary updates to front `1, 3` and back `blank, 2`.
6. Click Preview. Sheets show 1 / 2, 3 / 4 and 5 / blank. Previous and Next work. Nothing prints.
7. Run a full job. Pass 1 prints. Flip prompt appears. Continue enables. Pass 2 prints. Log says "Job complete" and the state file is deleted.
8. Start a job and click Cancel on the Windows "Printing" box during pass 1. Status says "Cancelled" and no state file is written.
9. Click Reset and answer No: nothing changes. At the flip prompt, click Reset and confirm. The window returns to its startup state. Start the same file: resume is offered and goes straight to the flip prompt.
10. Choose English and another printer, close and reopen the app. Both are selected again.
11. Close the window at the flip prompt. The confirmation appears. No stops the close.
12. Drag a PDF onto the window: it opens. Drag a text file, a renamed non-PDF and two files: each is refused with a message. Dragging during a job shows the "not allowed" cursor.
13. Pause the printer's queue, then start a job. The status shows the pause, no flip prompt appears, and resuming the queue lets the job continue.
14. Delete a paused job from the queue. The app asks whether it printed; answering No marks the pass as not done.
15. Choose Settings > Interface language > العربية: the window is mirrored, labels, dialogs and preview are Arabic, and the document language, file, printer and paper are unchanged. Reopen the app: Arabic is still shown.
16. Start with no `settings.json`: "How to use" opens by itself, and not on the next start. F1 and the menu
    open it again. In both interface languages the five steps fit, and hovering over a setting shows its
    tooltip.
17. Open a `.docx` (Arabic, and English) and a `.doc`: the page count and Preview match Word, and no
    `WINWORD` process is left behind. A protected document and a renamed non-Word file are refused. With
    the same document already open in Word, it opens in the app and stays open in Word.
18. Delete pages: point at pages and move with the arrow keys; the large page follows, fades in and turns sharp,
    and its text can be read. Click pages (small and large) and type a list such as `2, 5-7`; all three stay in step, and all pages cannot be
    deleted. Cancel the Save dialog: the choices are still there. Save: the new file loads with the lower page
    count and the original is unchanged. Choosing the original's name is refused.
19. Add page numbers to a real Arabic and a real English document (also a scanned or landscape one): the
    saved file matches the preview in both numbering languages. Do this from a Word file once.
19b. Change colours: greyscale, black and white and tint on a coloured and a scanned document; the preview
    matches the saved file, page count and sizes are unchanged, and the original is unchanged.
19c. JPG to PDF with no file open: choose a portrait phone photo, a landscape photo and a PNG. The window shows
    Portrait, A4, No margin the first time. Change each option: every page in the preview changes at once, and Fit
    greys out the orientation cards. Reorder by dragging a page (it never goes after the + page), press Escape during a drag (the
    page goes back), remove with the × and with Delete, add with the + page and by dropping pictures; a text file and a damaged
    `.jpg` are refused with a message. Cancel the Save dialog: the window comes back as it was. Save: the PDF opens
    with one page per picture, matching the preview, the photos upright. Reopen the tool (and the app): the last
    options are selected. Change the printer or language afterwards: the options are still remembered.
20. Print a full English job with 5 pages on paper. Page 2 is behind 1, 4 behind 3, and the back of 5 is blank. The back sides are the right way up and text is at its real size.
21. Install a release, then publish a newer one. At the next start the app offers it: No leaves the app as it is,
    with "Install update" in Settings; Yes downloads, closes and runs the setup, and the new version number
    shows. Without internet the app starts normally and Settings > Check for updates reports the failure.
22. What's new: start with no `settings.json`: only "How to use" opens. Set `LastSeenVersion` to the previous
    version (or remove it) and start a build with a newer `Version` (`dotnet build -p:Version=...`): "What's new"
    opens by itself with that version's notes, and not on the next start. The menu item opens it again, and shows the latest notes even in a plain `dotnet run`. Check it
    in both interface languages.
23. Face down / face up: choose a printer never chosen before: the question appears once the list closes. Answer
    Face up: "Pages come out" shows Face up and `settings.json` has it under `FaceUpPrinters`. Choose another printer
    and come back: no question, Face up is shown. Restart: Face up is shown for it. Close the question with Esc for a
    new printer: Face down is shown and the question comes again next time. Click Face down for a printer: it is
    remembered. Click the question-mark icon beside "Pages come out:": the question opens for the selected printer even
    though it was answered; an answer is shown and saved, Esc changes nothing. The icon is disabled during a job.
    Check the question and the icon's tooltip in both interface languages (the icon sits after the label in Arabic too).

---

## 10. Conventions for future edits

- Keep logic that does not touch UI in `DuplexPlan` or `PdfPageRenderer`. This keeps it testable.
- Never update controls from a background thread. Use `Invoke` if you add background work.
- After `Print()`, check that every page was drawn before treating the pass as done.
- Do not mark a pass as done unless it actually completed without cancellation.
- Save state only at pass boundaries (or at page boundaries if you add page-level resume).
- Keep the flip prompt blocking (through `_flipGate`), so the user cannot start pass 2 by mistake.
- Keep `DuplexPlan.Build` as the single source of truth for page order.
- When you change behavior, update the "Manual test checklist" above and the relevant table.
- Keep the README for the user and this file for developers. Update both when behavior changes.

---

## 11. Quick reference: where to change what

| Change | Edit |
|---|---|
| Page order (odd/even, Arabic) | `DuplexPlan.Build` |
| Render quality | `MainForm.PrintDpi` |
| Page size and position on paper | `PageLayout.Place` |
| Preview window | `PreviewForm.cs` |
| Deleting pages, page numbers, colours | `PdfEditor.cs`, `DeletePagesForm.cs`, `PageNumbersForm.cs`, `ColorsForm.cs` |
| JPG to PDF: page sizes, margins, placement | `ImagePdfOptions` in `PdfEditor.cs`; window in `ImagesToPdfForm.cs` |
| "What's new" notes for a release | `WhatsNew.Releases` and its texts in `Strings.cs` |
| Any on-screen text | `Strings.cs` (both languages) |
| Colours and button style | `Theme.cs` |
| Developer name and email | `AboutForm` constants; also `Company` and `Copyright` in the csproj |
| App version | Raised by `installer/build.ps1`; edit `Version` in the csproj to change the major or minor number |
| Installer | `installer/ManualDuplexPrinter.iss` |
| Update source and release naming | `UpdateChecker` constants and `installer/build.ps1`; keep them matching |
| Printer status wording | `Strings.cs`; which flags are read is in `PrintQueue` |
| Default paper | `MainForm.LoadPaperSizes` (currently A4) |
| State file location | `JobState` static fields |
| Add a control | Field in `MainForm`, add to `BuildLayout`, wire in `WireEvents` |
| Change job flow | `MainForm.RunJobAsync` |
| PDF engine | `PdfPageRenderer` only |

---

## 12. Open questions for the user (not yet answered)

- Does the face-up order give correct back sides on a face-up printer? (Print 5 pages.)
- Does the user's printer need the paper loaded with the printed side up or down for the back pass? (Print 5 pages.)
- Does the printer feed the last printed sheet first on pass 2, as the plan assumes? (Print 5 pages.)
- Should the app support short-edge flip?