using Szufladka.Core;

namespace Szufladka;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowError(e.ExceptionObject as Exception);

        string dataDir;
        Database db;
        try
        {
            dataDir = Paths.DataDir();
            db = new Database(Path.Combine(dataDir, Paths.DbFileName));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Nie udało się otworzyć bazy danych:\n\n" + ex.Message, Paths.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (db)
        {
            var settings = AppSettings.Load(dataDir);
            Theme.SetMode(Theme.Parse(settings.Motyw));
            if (settings.KopiaPrzyStarcie)
                try { Paths.Backup(db, settings.BackupDir(dataDir), settings.KopiaDni); } catch { /* kopia nie może blokować startu */ }
            var form = new MainForm(db, dataDir, settings);
            Application.Run(form);
            settings.Save(dataDir);
            if (form.RestartRequested)
            {
                db.Dispose();
                var exe = Environment.ProcessPath;
                if (exe != null) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true });
            }
        }
    }

    private static void ShowError(Exception? ex)
    {
        MessageBox.Show("Wystąpił nieoczekiwany błąd:\n\n" + ex?.Message, Paths.AppName,
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static Icon? AppIcon()
    {
        using var s = typeof(Program).Assembly.GetManifestResourceStream("Szufladka.szufladka.ico");
        return s == null ? null : new Icon(s);
    }
}
