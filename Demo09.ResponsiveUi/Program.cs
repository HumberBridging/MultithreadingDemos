namespace Demo09ResponsiveUi;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Without this, WinForms catches UI-thread exceptions and shows its
        // "Continue / Quit" dialog. Button 6 (async void) is meant to show the
        // process really going down, so let unhandled exceptions terminate it.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.Run(new MainForm());
    }
}
