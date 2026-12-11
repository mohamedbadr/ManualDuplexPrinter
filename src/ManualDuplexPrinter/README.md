# Manual Duplex Printer (C# / WinForms, .NET 8)

Prints a PDF double-sided on a printer without automatic duplex. The app prints the
odd pages first, asks you to flip the stack, then prints the even pages in reverse.

## Requirements
- Windows 10 (19041) or Windows 11
- .NET 8 SDK (Visual Studio 2022 17.8+ or `dotnet` CLI)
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

## How a job runs
1. **Browse** and choose a PDF. The page count is detected automatically.
2. Choose **English** or **Arabic**. Arabic turns on "Reverse page order".
3. Check the printer, paper, copies, and **Pages to print** (lower it to correct the count).
4. Click **Test print (pages 1-2)** first to confirm the orientation of the back side.
5. **Start job**. You confirm once, then:
   - Pass 1 prints the odd pages.
   - Flip and reload the stack, then click **Continue (stack flipped)**.
   - Pass 2 prints the even pages in reverse.
6. **Pause/Unpause** and **Stop** work at any time. Stopping saves progress.
   On the next Start, the app offers to resume.

## Files
| File | Purpose |
|---|---|
| `MainForm.cs` | Window, job flow, pause/stop, flip confirmation, logging |
| `PdfPageRenderer.cs` | Opens PDFs, counts pages, renders pages (Windows.Data.Pdf) |
| `DuplexPlan.cs` | Page sequences for each pass, and saved job state |
| `Program.cs` | Entry point |

## Notes and limits
- **Arabic order is a hypothesis to verify.** The app reverses both passes when Arabic is
  chosen. Run the test print and adjust the "Reverse page order" checkbox until the
  back sides line up. The checkbox is per job, so you can flip it without rebuilding.
- **Flip direction** is assumed to be long edge. The app does not detect the printer's
  tray orientation; the test print shows whether the loaded stack is correct.
- **Pausing** stops at the next page boundary.
- **Resume** reprints the pass that was interrupted. Completed passes are not reprinted.
- The UI is English only. Arabic text in the UI is not included.
- Page count can only be lowered below the detected total, not raised.
- Saved progress is stored in `%LOCALAPPDATA%\ManualDuplexPrinter\job-state.json`.
