using System.Text.Json;

namespace Szufladka;

public sealed class ColumnState
{
    public bool Visible { get; set; } = true;
    public int Width { get; set; }
    public int Order { get; set; } = -1;
}

public sealed class FilterState
{
    public string Kategoria { get; set; } = "";
    public string Typ { get; set; } = "";
    public string Status { get; set; } = "";
    public string Szukaj { get; set; } = "";
    public string Wartosc { get; set; } = "";
    public string Obudowa { get; set; } = "";
}

/// <summary>Ustawienia zapisywane w pliku ustawienia.json obok bazy.</summary>
public sealed class AppSettings
{
    public int X { get; set; } = -1;
    public int Y { get; set; } = -1;
    public int Width { get; set; } = 1300;
    public int Height { get; set; } = 800;
    public bool Maximized { get; set; }
    public float FontSize { get; set; } = 9f;
    public bool PokazUkryte { get; set; }
    public bool KopiaPrzyStarcie { get; set; } = true;
    public bool KopiaCzasowa { get; set; } = true;
    public int KopiaCoMin { get; set; } = 10;
    public int KopiaDni { get; set; } = 7;
    public bool PamietajOkno { get; set; } = true;
    public bool PamietajFiltry { get; set; }
    public FilterState Filtry { get; set; } = new();
    public string Motyw { get; set; } = "Systemowy";
    /// <summary>Folder kopii zapasowych bazy; pusty = Dane\Kopie.</summary>
    public string FolderKopii { get; set; } = "";
    /// <summary>Folder eksportu XML; pusty = Dokumenty.</summary>
    public string FolderEksportu { get; set; } = "";
    public bool PytajGdzieEksportowac { get; set; } = true;
    public bool EksportPrzyZamknieciu { get; set; }

    public string BackupDir(string dataDir) =>
        string.IsNullOrWhiteSpace(FolderKopii) ? Path.Combine(dataDir, "Kopie") : FolderKopii;

    public string ExportDir() =>
        string.IsNullOrWhiteSpace(FolderEksportu)
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : FolderEksportu;
    public string SortColumn { get; set; } = "";
    public bool SortDescending { get; set; }
    public Dictionary<string, ColumnState> Columns { get; set; } = new();

    private const string FileName = "ustawienia.json";

    public static AppSettings Load(string dir)
    {
        try
        {
            var f = Path.Combine(dir, FileName);
            if (File.Exists(f))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(f)) ?? new AppSettings();
        }
        catch { }
        return new AppSettings();
    }

    public void Save(string dir)
    {
        try
        {
            File.WriteAllText(Path.Combine(dir, FileName),
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
