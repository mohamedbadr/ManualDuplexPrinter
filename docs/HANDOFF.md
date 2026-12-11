# HANDOFF: Manual Duplex Printer

This document is for an LLM or developer who will continue, update, or support this app.
Read it fully before editing. It records the requirements, the design, the code map, the
known gaps, and how to verify changes. It is written from the code as delivered. The code
has **not been compiled or run** in the environment where it was written, so the first step
on any new machine is to build it and fix any compile errors.

---

## 1. Purpose and user context

The user (Mohamed) has an **HP Color LaserJet 150nw**, which has no automatic duplex
printing. He prints double-sided manually:

1. Print the odd pages.
2. Flip the stack by hand.
3. Print the even pages in reverse order.

He prints both **Arabic and English** documents. Until now he did the page math by hand and
used Adobe Reader's "Odd pages / Even pages / Reverse order" print settings.

**The app automates that workflow** with a WinForms GUI:

- Choose a PDF and a language (English or Arabic).
- Detect the page count automatically. Let the user correct it.
- Print pass 1 (odd pages).
- Pause and ask the user to flip the stack. Wait for a Continue click.
- Print pass 2 (even pages, reversed).
- Show clear status: what is happening and which settings are applied.
- Allow Pause, Unpause, and Stop at any time.

**Language:** the user communicates in Arabic and English. The **UI is English only** for now.
The Arabic language choice affects **page order only**. The user confirmed this choice.

**Explicit user requirements (verbatim intent):**

- "the application should take the file, and ask me if it arabic or english"
- "detect the pages automatically and confirm it with me, allow me to correct it if the count is wrong"
- "then print the first patch, when done ask me to flip the papers in the printer to print the other side, then continue"
- "interface should be informative and tell me what is going on and what settings are applied"
- "option for me to interfere and stop the process at any time"

**Interview answers (decisions already made, do not re-ask unless the user asks):**

| Topic | Decision |
|---|---|
| Input types | PDF only (no .docx) |
| What Arabic/English changes | Page order and flip direction |
| Print method | Built-in PDF rendering (no Adobe dependency) |
| UI framework | WinForms, .NET 8 |
| Flip edge | Long edge (book style) |
| Arabic back-side order | Unknown; user wants a test print to confirm |
| Stop/resume | Save progress and offer resume |
| Paper / copies | A4, 1 copy by default; selectable in UI |

---

## 2. Project layout

```
ManualDuplexPrinter/
├── ManualDuplexPrinter.csproj   # net8.0-windows10.0.19041.0, WinForms, Nullable disabled, ImplicitUsings enabled
├── Program.cs                   # [STAThread] Main -> ApplicationConfiguration.Initialize(); Application.Run(new MainForm())
├── MainForm.cs                  # The whole UI (built in code, no .Designer.cs) and the job orchestration
├── PdfPageRenderer.cs           # Windows.Data.Pdf wrapper: open PDF, page count, render page to Bitmap
├── DuplexPlan.cs                # DuplexPlan (page sequences) and JobState (JSON persistence)
├── README.md                    # User-facing build and usage notes
└── HANDOFF.md                   # This file
```

There is **no designer file**. All controls are created as fields and laid out in
`MainForm.BuildLayout()`. Keep it that way unless the user asks for a designer.

**Build target:** `net8.0-windows10.0.19041.0`. This TFM is required for `Windows.Data.Pdf`
and the WinRT `Windows.Storage` APIs. Do not change it to plain `net8.0` without replacing the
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
          System.Drawing.Printing.PrintDocument  -> Windows print spooler -> HP printer
```

### 3.1 Threading model (important)

- All UI code runs on the **UI thread**.
- `PdfPageRenderer.OpenAsync` and `RenderPage` run work on the **thread pool** via `Task.Run`.
  This avoids WinRT async deadlocks on the UI thread.
- `RenderPage` is **synchronous** from the caller's point of view. It calls
  `Task.Run(...).GetAwaiter().GetResult()`. It is called from inside `PrintPage`, which runs on
  the UI thread. This is safe because the render task does not need the UI thread.
- `PrintDocument.Print()` is **blocking**. The UI stays responsive only through
  `Application.DoEvents()` inside the pause loop in `WaitWhilePaused`. Preserve this when editing.
  Do not run `Print()` on a background thread without also marshalling UI updates.
- The flip prompt uses a `TaskCompletionSource<bool>` (`_flipGate`). The Continue button sets it.
  Stop cancels it through `CancellationToken` registration.
- Cancellation uses one `CancellationTokenSource` (`_cts`) per job. It is created in
  `RunJobAsync` and disposed in `finally`.

### 3.2 State machine for a job (`RunJobAsync`)

```
start
  |
  v
[if !FrontPassDone] PrintPass(FrontPass) -> FrontPassDone = true -> save state
  |
  v
[if !BackPassDone]
    if BackPass nonempty -> WaitForFlipAsync (Continue button)
    PrintPass(BackPass)  -> BackPassDone = true -> save state
  |
  v
clear state file (if persist) -> "Job complete"

Stop at any point -> OperationCanceledException -> "Stopped", progress saved
Any other exception -> "Error: ..." in status and log
```

Resume semantics: the state file records only **pass-level** completion. If the user stops
during pass 1, pass 1 is reprinted entirely on resume. If stopped during pass 2, pass 1 is
skipped and the app goes straight to the flip prompt. This is intentional and simple.
Page-level resume is listed as a possible enhancement in section 8.

---

## 4. Core logic: page sequences (`DuplexPlan.cs`)

`DuplexPlan.Build(int totalPages, bool reverseForArabic)` returns `FrontPass` and `BackPass`.

| Mode | FrontPass (odd) | BackPass (even) |
|---|---|---|
| English (`reverse = false`) | 1, 3, 5, ... ascending | ... 6, 4, 2 (descending) |
| Arabic (`reverse = true`)   | ... 5, 3, 1 (descending) | 2, 4, 6, ... (ascending) |

Example with 5 pages, English: front `1, 3, 5`; back `4, 2`.

**The Arabic mode is a hypothesis.** It mirrors both passes. The user has not yet confirmed
which real physical order matches his printed Arabic output. Verify with the test print
(pages 1 and 2 only) and change the logic if needed. Any change must be made in
`DuplexPlan.Build` only, so the rest of the app needs no edits.

**Known edge cases:**
- `totalPages = 0` produces empty lists. The UI prevents this via `Pages to print >= 1`.
- `totalPages = 1` produces an empty `BackPass`. The app skips the flip prompt in that case.

`JobState` (same file) is a plain POCO serialized with `System.Text.Json`:

| Field | Meaning |
|---|---|
| `FilePath` | Full path of the PDF the job was created for |
| `TotalPages` | Number of pages in the job (may be less than the PDF's real count) |
| `ArabicOrder` | Whether the job used reversed order |
| `FrontPassDone` | Pass 1 finished and sent to the printer |
| `BackPassDone` | Pass 2 finished and sent to the printer |
| `SavedAt` | Timestamp, updated on each save |

Storage: `%LOCALAPPDATA%\ManualDuplexPrinter\job-state.json`.
`JobState.Load()` returns `null` if the file is missing or corrupt. `JobState.Clear()` deletes it.

A resume is offered only when: the file matches, the job is not complete, the total pages
match, and the order flag matches.

---

## 5. PDF handling (`PdfPageRenderer.cs`)

- `OpenAsync(path)`: `StorageFile.GetFileFromPathAsync` then `PdfDocument.LoadFromFileAsync`.
- `PageCount`: `PdfDocument.PageCount`.
- `RenderPage(pageNumber, dpi)`: **1-based** page number. Converts to 0-based for
  `GetPage`. Size is `page.Size` (device-independent units, 1/96 inch) times `dpi / 96`.
  Renders to PNG via `InMemoryRandomAccessStream`, copies the bytes into a `MemoryStream`,
  decodes to `Bitmap`, then returns a **clone** so the stream can be disposed.
  Callers must dispose the returned `Bitmap`.
- Print resolution is set in `MainForm.PrintPass`: `RenderPage(pageNumber, 200)`.

**Known risks (verify first when something breaks):**
1. `StorageFile.GetFileFromPathAsync` from an unpackaged WinForms app may fail for some
   paths or permission contexts. If it does, fall back to opening a stream via
   `System.IO.File` and `IRandomAccessStream` from `.AsRandomAccessStream()`.
2. Rotated PDF pages are not corrected. Rendering uses the page's own orientation.
3. Page size differences are handled by fitting each page inside the printer's margin area
   (`FitInside`), preserving aspect ratio. No per-page size or orientation switching.
4. `Dispose()` sets `_doc = null`. Calling `RenderPage` after dispose throws a
   NullReferenceException. The UI disposes the old renderer only when a new file is opened,
   and disables Browse during a job.

---

## 6. UI (`MainForm.cs`)

### 6.1 Controls (fields, in layout order)

| Field | Type | Purpose |
|---|---|---|
| `_fileBox` | TextBox (read-only) | Shows the chosen PDF path |
| `_browseButton` | Button | Opens OpenFileDialog, calls `BrowseButton_Click` |
| `_englishRadio` / `_arabicRadio` | RadioButton | Language choice. Arabic sets `_reverseCheck` |
| `_reverseCheck` | CheckBox | "Reverse page order". Drives `DuplexPlan.Build` |
| `_printerCombo` | ComboBox | Installed printers from `PrinterSettings.InstalledPrinters` |
| `_paperCombo` | ComboBox (DisplayMember = `PaperName`) | Paper sizes for the selected printer; A4 preferred |
| `_copiesUpDown` | NumericUpDown | Copies **per pass** (1 to 99) |
| `_pagesUpDown` | NumericUpDown | Pages to print. Max = detected page count |
| `_pageCountLabel` | Label | Shows "detected N page(s)" |
| `_summaryLabel` | Label | Current settings and a preview of both passes |
| `_startButton` | Button | Full job (confirm, resume check, run) |
| `_testButton` | Button | Prints pages 1 and 2 only; not saved to state |
| `_pauseButton` | Button | Toggles `_paused` (text: Pause/Unpause) |
| `_continueButton` | Button | Completes `_flipGate` |
| `_stopButton` | Button | Cancels `_cts` and `_flipGate` |
| `_stepLabel` | Label (bold) | Current step, shown as the status line |
| `_progress` | ProgressBar | Pages printed in the current pass |
| `_log` | TextBox (multiline, read-only) | Timestamped log |

Layout: a `TableLayoutPanel` (2 columns, label + content) built by `AddRow`. The log fills the
last row (`RowStyle Percent 100`). `FlowLayoutPanel`s hold the small groups.

### 6.2 Event wiring (`WireEvents`)

- Language changes update `_reverseCheck`, then call `UpdateSummary()`.
- Printer change calls `LoadPaperSizes()` and then `UpdateSummary()`.
- `FormClosing` asks for confirmation if a job is running, then stops it.

### 6.3 Job entry points

- `StartButton_Click`: validates, shows a confirm dialog with the plan preview, checks for a
  resumable state (Yes = resume, No = start over, Cancel = abort), then calls
  `RunJobAsync(state, plan, persist: true)`.
- `TestButton_Click`: `total = min(2, pages)`, `persist: false`.

### 6.4 Printing (`PrintPass`)

- Creates a `PrintDocument` per pass.
- Sets `PrinterSettings.PrinterName`, `Copies`, `Duplex = Simplex`, and
  `DefaultPageSettings.PaperSize`.
- `PrintPage` handler, once per page:
  1. Cancel check. Then `WaitWhilePaused` (DoEvents loop). Then cancel check again.
  2. Updates the status line.
  3. Renders the page at 200 dpi.
  4. Draws it with `FitInside(bitmap.Size, e.MarginBounds)`.
  5. Advances the index, updates the progress bar, sets `HasMorePages`.
- After `Print()`, `token.ThrowIfCancellationRequested()` turns a cancelled print into the
  stop path. A cancelled print does **not** mark the pass as done.

### 6.5 Flip prompt (`WaitForFlipAsync`)

- Sets the status text, enables `_continueButton`, and awaits `_flipGate`.
- The flip message text is in `RunJobAsync`. Edit it there.
- The flip instruction is generic. It does not tell the user which tray side to load. The
  test print is the user's check for orientation.

### 6.6 Status and log helpers

- `SetStep(text)`: sets the status line.
- `Log(message)`: appends a timestamped line.
- `UpdateSummary()`: rebuilds the settings and plan preview.
- `Preview(list)`: shows up to 12 page numbers, then "... (N pages)".
- `SetRunning(bool)`: enables and disables controls during a job. Start, Test, Browse,
  printer, paper, copies, pages, language, and reverse are disabled while running.
  Pause and Stop are enabled.

---

## 7. Known gaps and limitations (be honest about these)

| # | Gap | Impact | Suggested fix |
|---|---|---|---|
| 1 | **Never compiled or run** | Compile or runtime errors possible, especially in WinRT calls | Build first; fix any errors |
| 2 | Arabic order is a hypothesis | Back sides may be misaligned for Arabic | Verify with test print; edit `DuplexPlan.Build` |
| 3 | `Print()` blocks the UI thread | Window can feel frozen; only the pause loop pumps messages | Move to `PrintController` with async pages or run on a dedicated STA thread with `Invoke` |
| 4 | Resume is pass-level only | Stopping during pass 1 reprints all of pass 1 | Store last printed page index per pass and skip printed pages on resume |
| 5 | Pause is checked only between pages | A page already being rendered finishes first | Acceptable; document if needed |
| 6 | Page count can only be lowered | User cannot print pages beyond what was detected | Probably not needed |
| 7 | UI is English only | Arabic users see English labels | Add resources and `RightToLeft` for Arabic |
| 8 | No Word (.docx) support | Not requested | Would require Word automation or a converter |
| 9 | No printer capability checks | Choosing an unsupported paper size fails at print time | Validate with `PrinterSettings.IsValid` and `PaperSizes` |
| 10 | No automated tests | Regressions are not caught | Extract `DuplexPlan` tests (pure logic) first |
| 11 | Rendering is always 200 dpi | Large documents use more memory and time per page | Make dpi configurable |
| 12 | Flip direction is fixed to long edge | Short-edge users must edit the code | Add a radio button and rotate the back pass if needed |
| 13 | `JobState.SavedAt` is written but never shown | Minor | Show "last saved" in the UI or remove the field |
| 14 | Renderer is not thread-safe | Using it from two threads at once is unsafe | Current code uses it from one job at a time only |

---

## 8. Suggested enhancements (not requested, do not implement without asking)

- Page-level resume (store `LastPrintedPage` per pass).
- Short-edge flip option.
- Arabic UI with `RightToLeft` and Arabic labels.
- Remember last file and settings (store in `JobState` or a separate settings file).
- Print a test sheet with alignment marks.
- Use `PrinterSettings.Duplex` detection to warn if the printer supports duplex.

---

## 9. How to build and verify

### Build
```
dotnet build
dotnet run
```
Requires the .NET 8 SDK and Windows 10 19041 or newer.

### Manual test checklist
1. Start the app. The printer list is populated and the default printer is selected.
2. Browse to a 1-page PDF. Page count shows 1. Start should print pass 1 only (no flip prompt).
3. Browse to a 5-page PDF. Summary shows front `1, 3, 5` and back `4, 2` in English mode.
4. Switch to Arabic. "Reverse page order" turns on. Summary shows front `5, 3, 1` and back `2, 4`.
5. Set Pages to print to 3. Summary updates to front `1, 3` and back `2`.
6. Run Test print. Pages 1 and 2 print. Confirm the flip and orientation match the real printer.
7. Run a full job. Pass 1 prints. Flip prompt appears. Continue enables. Pass 2 prints. Log says "Job complete" and the state file is deleted.
8. Start a job and press Pause during pass 1. Status shows "Paused". Unpause continues.
9. Start a job and press Stop during pass 1. Status shows "Stopped". Restart the app and Start the same file. The app offers to resume. Yes reprints pass 1.
10. Stop during the flip prompt. Restart. Resume goes straight to the flip prompt, not pass 1.
11. Close the window during a job. The confirmation appears. No stops the close.

---

## 10. Conventions for future edits

- Keep logic that does not touch UI in `DuplexPlan` or `PdfPageRenderer`. This keeps it testable.
- Never update controls from a background thread. Use `Invoke` if you add background work.
- Always check `_cts.IsCancellationRequested` in long loops. Use `ThrowIfCancellationRequested`
  after `Print()`.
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
| Render quality | `MainForm.PrintPass`, the `RenderPage(pageNumber, 200)` call |
| Flip message text | `MainForm.RunJobAsync`, the `WaitForFlipAsync` string |
| Default paper | `MainForm.LoadPaperSizes` (currently A4) |
| Default copies | `_copiesUpDown` initializer in `MainForm` |
| State file location | `JobState` static fields |
| Add a control | Field in `MainForm`, add to `BuildLayout`, wire in `WireEvents` |
| Change job flow | `MainForm.RunJobAsync` |
| PDF engine | `PdfPageRenderer` only |

---

## 12. Open questions for the user (not yet answered)

- Does the Arabic reversed mode produce correct back sides on the HP 150nw? (Verify with test print.)
- Does the HP 150nw need the paper loaded with the printed side up or down for the back pass? (Test print.)
- Should the app support short-edge flip?
- Should the app be packaged as a single exe?
