# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

WinForms app (.NET 10) that does manual duplex printing of PDF and Word files on a printer with no auto-duplex: print odd pages, prompt the user to flip the stack, print even pages. Documents are Arabic or English.

[docs/DOCUMENTATION.md](docs/DOCUMENTATION.md) is the official solution documentation: requirements, the user's interview decisions (do not re-ask them), the control-by-control UI map, known issues, and the manual test checklist. Read it before changing behavior. Code is in `src/ManualDuplexPrinter/`; the solution is `Printer.slnx` at the root.

## Commands

Run from the repository root.

```
dotnet build Printer.slnx
dotnet run --project src/ManualDuplexPrinter
dotnet publish src/ManualDuplexPrinter -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
pwsh installer/build.ps1 -NoRelease   # setup exe in artifacts/installer/; needs Inno Setup 6
pwsh installer/build.ps1              # also publishes a public GitHub release that users are offered
```

There are no test projects or lint configuration. Verification is the manual checklist in documentation section 9. Running a job sends real pages to the selected printer (Preview does not); the default printer is a physical one, so select Microsoft Print to PDF when trying a job.

## Architecture

- `MainForm.cs`: the whole UI (built in code in `BuildLayout()`, no designer file; keep it that way) and the job flow in `RunJobAsync`: front pass, wait for flip (`_flipGate`), back pass.
- `DuplexPlan.cs`: `DuplexPlan.Build` is the single source of truth for page order, and `PageLayout.Place` for placement on paper; printing and `PreviewForm.cs` both use them. The order depends on whether the printer puts pages out face down (the last sheet printed is fed first on pass 2, so odd counts start pass 2 with `DuplexPlan.Blank`) or face up (the first sheet is fed first; odd counts end pass 2 with a blank). `JobState` persists progress to `%LOCALAPPDATA%\ManualDuplexPrinter\job-state.json`; `AppSettings.cs` keeps the remembered language, printer and each printer's face down / face up answer (`FaceUpPrinters`, asked the first time a printer is selected) in `settings.json` beside it.
- `WordConverter.cs`: turns a Word file into PDF bytes with the installed Microsoft Word (late-bound COM, no package) when it is opened; everything after that is the PDF path.
- `PdfEditor.cs`: deletes pages, adds page numbers and changes colours (pages become pictures) with PDFsharp, saving a new PDF that is then opened (`MainForm.EditAsync`; windows in `DeletePagesForm.cs`, `PageNumbersForm.cs` and `ColorsForm.cs`). It also makes a PDF from pictures ("JPG to PDF", `MainForm.ImagesToPdf`, window `ImagesToPdfForm.cs`); `ImagePdfOptions.Layout` places them for both the preview and the PDF, and the options are remembered in `settings.json`. Keep PDFsharp at 6.2.4: 6.5.0 needs a licence key.
- `PrintQueue.cs`: reads a job's status from the selected printer's Windows queue (`winspool.drv`); `MainForm.FollowQueueAsync` waits on it after each pass. A job leaves the queue before the paper stops, so `MainForm.WatchPrinterAsync` then reads `PrintQueue.ReadPrinterState` (the printer's own busy/idle, where it reports one) in the background. Never block on it: some printers stay "busy" long after finishing. It must stay printer-independent.
- `UpdateChecker.cs`: finds and downloads a newer setup from the GitHub releases that `installer/build.ps1` makes (tag `v1.2.3`, asset `ManualDuplexPrinter-Setup-1.2.3.exe`); `MainForm.CheckForUpdate` offers it.
- `WhatsNew.cs`: the new features of each version (texts in `Strings`), shown once by `WhatsNewForm.cs` after an update and from the menu. Before each release, add an entry for the version `build.ps1` will make (the csproj number plus one).
- `Strings.cs`: all on-screen text, English and Arabic. `Dialogs.cs`: use it instead of `MessageBox`. `MainForm.ApplyInterfaceLanguage` sets texts and right-to-left layout.
- `Theme.cs`: the shared colours and button styles; use it, do not hard-code colours.
- `PdfPageRenderer.cs`: the only code that touches the PDF engine (`Windows.Data.Pdf`). It is why the target framework is `net10.0-windows10.0.19041.0`.

Threading: `PrintDocument.Print()` runs and blocks on the UI thread, including the `PrintPage` handler, so the window is unresponsive while a pass is sent. `RenderPage` blocks on a `Task.Run` so WinRT async never needs the UI thread. There are deliberately no Pause or Stop buttons (the user had them removed). If printing moves off the UI thread, all control updates must be marshalled.

Resume is per pass: state is saved when a pass has been handed to the queue, and undone if the job is then deleted from it.

## Rules for changes

- Keep non-UI logic in `DuplexPlan`, `PdfPageRenderer`, `WordConverter`, `PdfEditor`, `PrintQueue` or `UpdateChecker`.
- The flip prompt must stay blocking so pass 2 cannot start by accident.
- The interface language (English or Arabic) and the document language are independent; the document language does not change the page order (page n is on the same sheet in any language). Add every new text to `Strings` in both languages.
- When behavior changes, update both `src/ManualDuplexPrinter/README.md` (user-facing) and `docs/DOCUMENTATION.md`.
- Do not implement the enhancements in documentation section 8 without asking.

## Open issues

No result from paper has been recorded: feed order, back-side orientation and the blank side are unconfirmed.
