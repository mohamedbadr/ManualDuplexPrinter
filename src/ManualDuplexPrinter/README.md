# Manual Duplex Printer (C# / WinForms, .NET 10)

Prints a PDF or Word file double-sided on a printer without automatic duplex. The app prints the
odd pages first, asks you to flip the stack, then prints the even pages.

## Install
Run `ManualDuplexPrinter-Setup-<version>.exe`. It works on Windows 10 (version 1607 or later) and
Windows 11, 64-bit, 32-bit and ARM. Windows 7 and 8 are not supported. Nothing else needs to be installed
for PDFs; Word files also need Microsoft Word.

By default it installs for you only, without administrator rights. The setup is not digitally signed, so
Windows may warn about it: choose **More info > Run anyway**. Uninstall it from **Settings > Apps**; your
remembered choices and saved job are kept.

You can download the latest setup from the
[releases page](https://github.com/mohamedbadr/ManualDuplexPrinter/releases/latest).

## Updates
When it starts, the app checks the releases page for a newer version. If there is one, it asks whether to
download and install it; the app then closes and the setup opens. Nothing is installed without your answer.
**Settings > Check for updates** checks whenever you like, and becomes **Install update** once one is found.
Without internet access the app works as usual.

## Requirements to build
- .NET 10 SDK or newer (Visual Studio 2026 or `dotnet` CLI)
- Inno Setup 6, for the installer only
- No Adobe software needed. PDFs are rendered with the built-in Windows PDF engine.

## Build and run
1. Open the folder in Visual Studio and press F5, or run:
   ```
   dotnet run
   ```
2. Publish a single exe (optional):
   ```
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```
3. Release a new version, from the repository root, with everything committed and pushed:
   ```
   pwsh installer\build.ps1
   ```
   It raises the version number, builds the setup in `artifacts\installer\` and publishes it as a GitHub release,
   which installed copies then offer as an update. Commit and push the new version number afterwards.
   This needs the GitHub CLI (`winget install GitHub.cli`, then `gh auth login`). To build the setup without
   releasing it, add `-NoRelease`.

## Interface language
Choose **Settings > Interface language**, then **English** or **العربية**. It changes the app's labels and
messages only, and is remembered. It is separate from the language of the document you print.
The Windows "Printing" box and some system messages stay in the Windows language.

The log at the bottom of the window is hidden at first. **Settings > Show log** shows or hides it, and your
choice is remembered the next time you open the app. The log keeps recording while hidden. The window gets
shorter or taller to match.

The **About** item in the menu shows the version and how to contact the developer.

## Help in the app
**How to use** in the menu (or **F1**) shows the five steps of a job with pictures. It also opens by itself
the first time you run the app. Hold the mouse over a setting or button to see what it does.

**What's new** in the menu lists the new features of each version. After an update it opens by itself once,
showing what has been added since the version you had.

## Editing before printing
With a file open, the **PDF Tools** menu offers three editing tools. Each saves a **new PDF** and opens it straight away,
ready to print. The file you opened is never changed. You can use one tool after the other.

- **Delete pages**: point at a page to see it large beside the list, then click the pages to remove (they are
  crossed out), or type them, such as `2, 5-7`.
- **Add page numbers**: choose the position (top or bottom; left, centre or right), the margin, numbers in
  English or Arabic, the text (`1`, `1 / 10`, `Page 1`, `Page 1 of 10`), the first number, the range of pages,
  the size and bold. **Opposite side on even pages** is for book-like printing. The preview shows each page.

- **Change colours**: turn a coloured document into greyscale or pure black and white (with a setting for how
  dark a pixel must be to print black), or give black ink a colour (a tint, chosen from a colour dialog; white
  stays white). It cannot restore the real colours of a black and white original. Every page is redrawn at
  200 dpi as a picture, so the text can no longer be selected or searched and the file may be larger.

The suggested file name says what was done, such as `Report (numbered).pdf`, `Report (pages deleted).pdf`, `Report (greyscale).pdf`.
They work on Word files too; the result is a PDF.

**JPG to PDF** (also in **PDF Tools**) needs no open file. Choose one or more pictures (JPG, PNG, BMP, GIF or TIFF),
then set the **page orientation** (Portrait or Landscape), the **page size** (A4, US Letter, or the same size as the
picture) and the **margin** (No margin, Small or Big). The first time these are Portrait, A4 and No margin; after
that the app remembers your last choice. The preview shows every page and changes as soon as you change an option.
Add more pictures with the **+** page after the others (or drag them onto the window), drag a page to put it in a
different place, and click the **×** in a page's corner to remove it.
**Convert and save** asks where to save the PDF, then opens it ready to print. Each picture fills its page as far as
the margins allow, keeping its shape. Phone photos are turned upright. Only the first frame of a GIF or a
multi-page TIFF is used.

## How a job runs
1. **Browse** for a PDF or Word file (`.docx`, `.doc`, `.docm`), or drag one onto the dashed drop area (anywhere on the window works).
   One file at a time. The page count is detected automatically. A Word file takes a few seconds, while Word prepares it.
2. Choose the **document language**: **Arabic** (the default) or **English**. Both print in the same order.
   The app remembers it, and your printer, for next time.
3. Check the printer, paper and **Pages to print** (lower it to correct the count). One copy is printed.
   The first time you choose a printer, the app asks whether it puts pages out **face down** (printed side
   down, as most laser printers do) or **face up**. Your answer is remembered for that printer and shown
   under **Pages come out**; change it there at any time, or click the question-mark icon beside that label to
   be asked again. It sets the order of the back sides.
4. Click **Preview** to see the front and back of each sheet. Nothing is printed.
5. **Start job**. You confirm once, then:
   - Pass 1 prints the odd pages. The app then shows what the printer's queue reports (such as
     printing, paused or out of paper) until the job has left it.
   - When all the sheets are out, flip and reload the stack, then click **Continue (stack flipped)**.
     You do not have to wait for the app: if your printer says it has finished, the status says so, but
     some printers are very late saying it.
   - Pass 2 prints the even pages: last first on a face-down printer, first first on a face-up one.
     On a face-up printer, turn the finished stack over so that page 1 is on top.
6. **Reset** asks for confirmation, then returns the app to how it was at startup. While waiting for the printer or at
   the flip step it also abandons the current job; you can resume it by starting the same file again.
7. To cancel while pages are printing, use **Cancel** on the Windows "Printing" box, the print
   queue, or the printer.

## Files
| File | Purpose |
|---|---|
| `MainForm.cs` | Window, job flow, reset, flip confirmation, logging |
| `AppSettings.cs` | Remembered languages, printer, log and JPG to PDF choices |
| `PdfPageRenderer.cs` | Opens PDFs, counts pages, renders pages (Windows.Data.Pdf) |
| `WordConverter.cs` | Turns a Word file into a PDF using Microsoft Word |
| `DuplexPlan.cs` | Page sequences for each pass, page placement, and saved job state |
| `PreviewForm.cs` | Sheet-by-sheet preview window |
| `PdfEditor.cs` | Deletes pages, adds page numbers, changes colours, makes a PDF from pictures (PDFsharp) |
| `DeletePagesForm.cs` / `PageNumbersForm.cs` / `ColorsForm.cs` / `ImagesToPdfForm.cs` | Windows for those tools |
| `PrintQueue.cs` | Reads job status from the selected printer's Windows queue |
| `UpdateChecker.cs` | Finds and downloads a newer release from GitHub |
| `Strings.cs` | All on-screen text in English and Arabic |
| `Dialogs.cs` | Message dialogs in the interface language |
| `AboutForm.cs` | About window |
| `HelpForm.cs` | "How to use" window |
| `WhatsNew.cs`, `WhatsNewForm.cs` | New features of each version and the "What's new" window |
| `PrinterFacingForm.cs`, `IconButton.cs` | The face down / face up question and the icon that opens it |
| `Theme.cs` / `ProgressLine.cs` | Shared colours and styles; progress bar |
| `Program.cs` | Entry point |

## Notes and limits
- **Word files** need Microsoft Word on the computer. The app takes the file as last saved: save your changes
  first, and open it again in the app if you edit it. Password-protected documents cannot be opened. Check
  **Preview** before printing. If a file changes after pass 1, that job cannot be resumed.
- **Odd page counts.** The last sheet gets a blank back, so reload the whole stack. On a face-down
  printer pass 2 starts with that blank; on a face-up printer it ends with it.
- **Page size.** Pages print at their real size, centred, and shrink only if larger than
  the paper. Content very close to the paper edge may be cut off by the printer.
- **Check your printer once** with a short document of 5 pages (3 sheets). The preview
  follows your **Pages come out** answer (face down: the sheet printed last goes back in first; face up:
  the sheet printed first does), and cannot show whether the back
  side comes out upside down. The flip is assumed to be on the long edge.
- **Printer status** comes from the Windows print queue of the printer you selected. How much it
  shows depends on that printer's driver: some report no page count or paper problems. A job
  leaving the queue only means Windows has sent it. Some printers also report their own
  status; with others, check that all sheets are out before flipping.
  If a stuck job disappears from the queue, the app asks whether it printed.
- **Editing.** Password-protected or unusual PDFs may open and print but refuse to be edited. A PDF with pages
  deleted may lose its bookmarks. Page numbers are drawn as shapes, so they cannot be searched or selected.
- **Resume** reprints the pass that was interrupted. Completed passes are not reprinted.
- Page count can only be lowered below the detected total, not raised.
- Saved progress (`job-state.json`) and your remembered choices (`settings.json`, including each
  printer's face down / face up answer) are stored in `%LOCALAPPDATA%\ManualDuplexPrinter\`.
