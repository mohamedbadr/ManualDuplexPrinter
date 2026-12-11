using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ManualDuplexPrinter;

public enum QueueState
{
    /// <summary>Still in the queue: waiting, printing, or held up by a problem.</summary>
    Active,
    /// <summary>Windows has finished sending the job to the printer.</summary>
    Done,
    /// <summary>The job is being deleted before it finished.</summary>
    Cancelled,
}

/// <summary>One job in a Windows print queue, as the spooler and driver report it.</summary>
public sealed record QueueJob(QueueState State, string Status, bool HasProblem, int PagesPrinted, int TotalPages);

/// <summary>
/// Reads a printer's Windows print queue. Works with any installed printer, but how much
/// is reported (page counts, paper out, jam) depends on its driver and connection.
/// </summary>
public static class PrintQueue
{
    // JOB_STATUS_* flags
    private const uint JobPaused = 0x1, JobError = 0x2, JobDeleting = 0x4, JobSpooling = 0x8,
        JobPrinting = 0x10, JobOffline = 0x20, JobPaperOut = 0x40, JobPrinted = 0x80,
        JobDeleted = 0x100, JobBlocked = 0x200, JobUserIntervention = 0x400, JobComplete = 0x1000;

    // PRINTER_STATUS_* flags. The text is looked up when used, so it follows the interface language.
    private static readonly (uint Flag, Func<string> Text)[] PrinterProblems =
    {
        (0x8, () => Strings.PaperJam),
        (0x10, () => Strings.OutOfPaper),
        (0x40, () => Strings.PaperProblem),
        (0x20, () => Strings.ManualFeed),
        (0x40000, () => Strings.OutOfToner),
        (0x400000, () => Strings.CoverOpen),
        (0x800, () => Strings.TrayFull),
        (0x80, () => Strings.Offline),
        (0x1000, () => Strings.NotAvailable),
        (0x1, () => Strings.PrinterPaused),
        (0x100000, () => Strings.NeedsAttention),
        (0x2, () => Strings.PrinterError),
    };

    /// <summary>
    /// Finds the job with this document name. Returns null when it is not in the queue.
    /// Throws if the queue cannot be read. Can be slow for network printers.
    /// </summary>
    public static QueueJob Find(string printerName, string documentName)
    {
        if (!OpenPrinter(printerName, out IntPtr printer, IntPtr.Zero))
            throw new Win32Exception();
        try
        {
            EnumJobs(printer, 0, 1000, 1, IntPtr.Zero, 0, out int needed, out _);
            if (needed == 0) return null;

            // Leave room for jobs added between the two calls.
            int size = needed + 4096;
            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (!EnumJobs(printer, 0, 1000, 1, buffer, size, out _, out int count))
                    throw new Win32Exception();

                int step = Marshal.SizeOf<JobInfo1>();
                for (int i = 0; i < count; i++)
                {
                    var job = Marshal.PtrToStructure<JobInfo1>(buffer + i * step);
                    if (Marshal.PtrToStringUni(job.Document) != documentName) continue;

                    var problems = Problems(job.Status, PrinterStatus(printer));
                    return new QueueJob(
                        StateOf(job.Status),
                        problems.Count > 0 ? string.Join(Strings.ListSeparator, problems)
                            : Activity(job.Status, Marshal.PtrToStringUni(job.StatusText)),
                        problems.Count > 0,
                        (int)job.PagesPrinted,
                        (int)job.TotalPages);
                }
                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        finally
        {
            ClosePrinter(printer);
        }
    }

    private static QueueState StateOf(uint status)
    {
        // Checked first: a finished job can also be marked as deleting while it is cleared.
        if ((status & (JobPrinted | JobComplete)) != 0) return QueueState.Done;
        if ((status & (JobDeleting | JobDeleted)) != 0) return QueueState.Cancelled;
        return QueueState.Active;
    }

    /// <summary>What is holding the job up, if anything.</summary>
    private static List<string> Problems(uint job, uint printer)
    {
        var problems = PrinterProblems.Where(p => (printer & p.Flag) != 0).Select(p => p.Text()).ToList();
        if ((job & JobPaperOut) != 0) problems.Add(Strings.OutOfPaper);
        if ((job & JobOffline) != 0) problems.Add(Strings.Offline);
        if ((job & JobPaused) != 0) problems.Add(Strings.JobPaused);
        if ((job & JobUserIntervention) != 0) problems.Add(Strings.NeedsAttention);
        if ((job & JobBlocked) != 0) problems.Add(Strings.JobBlocked);
        if ((job & JobError) != 0) problems.Add(Strings.JobError);
        return problems.Distinct().ToList();
    }

    private static string Activity(uint job, string driverText)
    {
        if (!string.IsNullOrWhiteSpace(driverText)) return driverText.Trim();
        if ((job & JobPrinting) != 0) return Strings.Printing;
        if ((job & JobSpooling) != 0) return Strings.Preparing;
        return Strings.Queued;
    }

    private static uint PrinterStatus(IntPtr printer)
    {
        // PRINTER_INFO_6 is a single status DWORD.
        return GetPrinter(printer, 6, out uint status, sizeof(uint), out _) ? status : 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JobInfo1
    {
        public uint JobId;
        public IntPtr PrinterName, MachineName, UserName, Document, DataType, StatusText;
        public uint Status, Priority, Position, TotalPages, PagesPrinted;
        public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool OpenPrinter(string name, out IntPtr printer, IntPtr defaults);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr printer);

    [DllImport("winspool.drv", EntryPoint = "EnumJobsW", SetLastError = true)]
    private static extern bool EnumJobs(IntPtr printer, int firstJob, int jobCount, int level,
        IntPtr buffer, int size, out int needed, out int returned);

    [DllImport("winspool.drv", EntryPoint = "GetPrinterW", SetLastError = true)]
    private static extern bool GetPrinter(IntPtr printer, int level, out uint status, int size, out int needed);
}
