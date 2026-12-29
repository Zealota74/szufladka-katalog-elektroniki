namespace Szufladka.Core;

public static class Paths
{
    public const string AppName = "Szufladka";
    public const string DbFileName = "baza.db";

    /// <summary>Plik w %AppData%\Szufladka wskazujący katalog domowy wybrany przez użytkownika.</summary>
    private static string PointerFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName, "katalog_domowy.txt");

    /// <summary>Katalog domowy (baza, ustawienia, kopie):
    /// 1) wybrany w ustawieniach, 2) folder „Dane” obok programu, jeśli da się tam pisać, 3) %AppData%\Szufladka.</summary>
    public static string DataDir()
    {
        try
        {
            if (File.Exists(PointerFile))
            {
                var chosen = File.ReadAllText(PointerFile).Trim();
                if (chosen.Length > 0 && CanWrite(chosen)) return chosen;
            }
        }
        catch { }
        return DefaultDataDir();
    }

    public static string DefaultDataDir()
    {
        string local = Path.Combine(AppContext.BaseDirectory, "Dane");
        if (CanWrite(local)) return local;
        string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
        Directory.CreateDirectory(app);
        return app;
    }

    /// <summary>Zapamiętuje nowy katalog domowy (pusty tekst = domyślny).</summary>
    public static void SetDataDir(string? dir)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PointerFile)!);
        if (string.IsNullOrWhiteSpace(dir)) { if (File.Exists(PointerFile)) File.Delete(PointerFile); }
        else File.WriteAllText(PointerFile, dir.Trim());
    }

    public static bool CanWrite(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            string probe = Path.Combine(dir, ".zapis_test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch { return false; }
    }

    /// <summary>Robi kopię zapasową bazy. Usuwa kopie starsze niż <paramref name="keepDays"/> dni,
    /// ale zawsze zostawia co najmniej 3 najnowsze.</summary>
    public static string Backup(Database db, string dir, int keepDays = 7)
    {
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, $"baza_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db");
        db.BackupTo(file);
        var limit = DateTime.Now.AddDays(-Math.Max(1, keepDays));
        foreach (var old in new DirectoryInfo(dir).GetFiles("baza_*.db").OrderByDescending(f => f.Name).Skip(3))
            if (old.LastWriteTime < limit)
                try { old.Delete(); } catch { }
        return file;
    }
}
