# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

WinForms app (.NET 10) that does manual duplex printing of PDFs on a printer with no auto-duplex (HP Color LaserJet 150nw): print odd pages, prompt the user to flip the stack, print even pages. Documents are Arabic or English.

[docs/DOCUMENTATION.md](docs/DOCUMENTATION.md) is the official solution documentation: requirements, the user's interview decisions (do not re-ask them), the control-by-control UI map, known issues, and the manual test checklist. Read it before changing behavior. Code is in `src/ManualDuplexPrinter/`; the solution is `Printer.slnx` at the root.

## Commands

Run from the repository root.

```
dotnet build Printer.slnx
dotnet run --project src/ManualDuplexPrinter
dotnet publish src/ManualDuplexPrinter -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

There are no test projects or lint configuration. Verification is the manual checklist in documentation section 9. Running a job sends real pages to the selected printer (Preview does not); the default printer is a physical one, so select Microsoft Print to PDF when trying a job.

## Architecture

- `MainForm.cs`: the whole UI (built in code in `BuildLayout()`, no designer file; keep it that way) and the job flow in `RunJobAsync`: front pass, wait for flip (`_flipGate`), back pass.
- `DuplexPlan.cs`: `DuplexPlan.Build` is the single source of truth for page order, and `PageLayout.Place` for placement on paper; printing and `PreviewForm.cs` both use them. The plan assumes the last sheet printed is fed first on pass 2, so English odd counts start pass 2 with `DuplexPlan.Blank`. `JobState` persists progress to `%LOCALAPPDATA%\ManualDuplexPrinter\job-state.json`.
- `PdfPageRenderer.cs`: the only code that touches the PDF engine (`Windows.Data.Pdf`). It is why the target framework is `net10.0-windows10.0.19041.0`.

Threading: `PrintDocument.Print()` runs and blocks on the UI thread, including the `PrintPage` handler. `RenderPage` blocks on a `Task.Run` so WinRT async never needs the UI thread. The only message pumping during a pass is `Application.DoEvents()` in `WaitWhilePaused`. If printing moves off the UI thread, all control updates must be marshalled.

Resume is per pass: state is saved only after a pass completes, and a pass counts as done only if it was not cancelled.

## Rules for changes

- Keep non-UI logic in `DuplexPlan` or `PdfPageRenderer`.
- The flip prompt must stay blocking so pass 2 cannot start by accident.
- UI is English only; the Arabic choice affects page order only.
- When behavior changes, update both `src/ManualDuplexPrinter/README.md` (user-facing) and `docs/DOCUMENTATION.md`.
- Do not implement the enhancements in documentation section 8 without asking.

## Open issues

Nothing has been printed on paper yet: feed order, back-side orientation and the blank side are unconfirmed.

Found by reading the code, not yet reproduced at runtime:

- Pause and Stop clicks are probably not processed while a pass is printing, because `DoEvents()` only runs once `_paused` is already true.
- Stopping during pass 1 writes no state file, so no resume is offered, although the log says progress is saved.
