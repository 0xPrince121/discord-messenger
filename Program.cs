namespace DiscordMessenger;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        try
        {
            ApplicationConfiguration.Initialize();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowFatal(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex) ShowFatal(ex);
            };

            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            ShowFatal(ex);
        }
    }

    private static void ShowFatal(Exception ex)
    {
        try
        {
            string msg = ex.ToString();
            try
            {
                string log = Path.Combine(Path.GetTempPath(), "DiscordMessenger_error.txt");
                File.WriteAllText(log, msg);
            }
            catch { }
            if (msg.Length > 2000) msg = msg.Substring(0, 2000) + "...";
            MessageBox.Show(msg, "Discord Messenger - Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch { }
    }
}
