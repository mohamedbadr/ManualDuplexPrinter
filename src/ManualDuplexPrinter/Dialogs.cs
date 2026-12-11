using System.Windows.Forms;

namespace ManualDuplexPrinter;

/// <summary>
/// Message boxes whose buttons and direction follow the interface language.
/// MessageBox cannot do this: its buttons are in the Windows display language.
/// </summary>
public static class Dialogs
{
    /// <summary>Yes or no question. Returns true for Yes.</summary>
    public static bool Ask(IWin32Window owner, string title, string text, bool defaultYes = false)
    {
        var yes = new TaskDialogButton(Strings.Yes);
        var no = new TaskDialogButton(Strings.No);
        return Show(owner, title, text, TaskDialogIcon.None, defaultYes ? yes : no, yes, no) == yes;
    }

    /// <summary>Yes, no or cancel. Returns null for cancel (also Esc and the close button).</summary>
    public static bool? AskOrCancel(IWin32Window owner, string title, string text)
    {
        var yes = new TaskDialogButton(Strings.Yes);
        var no = new TaskDialogButton(Strings.No);
        var cancel = new TaskDialogButton(Strings.Cancel);
        var answer = Show(owner, title, text, TaskDialogIcon.None, yes, yes, no, cancel);
        return answer == yes ? true : answer == no ? false : null;
    }

    public static void Inform(IWin32Window owner, string title, string text)
    {
        var ok = new TaskDialogButton(Strings.Ok);
        Show(owner, title, text, TaskDialogIcon.Information, ok, ok);
    }

    public static void Warn(IWin32Window owner, string title, string text)
    {
        var ok = new TaskDialogButton(Strings.Ok);
        Show(owner, title, text, TaskDialogIcon.Warning, ok, ok);
    }

    private static TaskDialogButton Show(IWin32Window owner, string title, string text, TaskDialogIcon icon,
        TaskDialogButton defaultButton, params TaskDialogButton[] buttons)
    {
        var page = new TaskDialogPage
        {
            Caption = title,
            Text = text,
            Icon = icon,
            DefaultButton = defaultButton,
            AllowCancel = true,
            RightToLeftLayout = Strings.Arabic,
            SizeToContent = true,
        };
        foreach (var button in buttons) page.Buttons.Add(button);
        return TaskDialog.ShowDialog(owner, page);
    }
}
