using Microsoft.Data.Sqlite;

namespace Szufladka.Core;

/// <summary>Baza SQLite z elementami. Wszystkie elementy są też trzymane w pamięci,
/// dzięki czemu filtrowanie i sortowanie nie wymaga zapytań przy każdej zmianie filtra.</summary>
public sealed class Database : IDisposable
{
    private readonly SqliteConnection _conn;
    public string Path { get; }

    private const string Columns =
        "nazwa, wartosc, obudowa, typ, kategoria, jednostka, ilosc, cena, stan_minimalny, " +
        "lokalizacja, dokumentacja, komentarz, wlasny_status, zamiennik, widoczny";

    public Database(string path)
    {
        Path = path;
        _conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        _conn.Open();
        Exec("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;");
        Exec(@"CREATE TABLE IF NOT EXISTS elementy (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nazwa TEXT NOT NULL DEFAULT '',
                wartosc TEXT NOT NULL DEFAULT '',
                obudowa TEXT NOT NULL DEFAULT '',
                typ TEXT NOT NULL DEFAULT '',
                kategoria TEXT NOT NULL DEFAULT '',
                jednostka TEXT NOT NULL DEFAULT 'szt',
                ilosc TEXT NOT NULL DEFAULT '0',
                cena TEXT NOT NULL DEFAULT '0',
                stan_minimalny TEXT NOT NULL DEFAULT '0',
                lokalizacja TEXT NOT NULL DEFAULT '',
                dokumentacja TEXT NOT NULL DEFAULT '',
                komentarz TEXT NOT NULL DEFAULT '',
                wlasny_status TEXT NOT NULL DEFAULT '',
                zamiennik TEXT NOT NULL DEFAULT '',
                widoczny INTEGER NOT NULL DEFAULT 1);
              CREATE INDEX IF NOT EXISTS ix_el_wartosc ON elementy(wartosc);
              CREATE INDEX IF NOT EXISTS ix_el_kategoria ON elementy(kategoria);
              CREATE TABLE IF NOT EXISTS meta (klucz TEXT PRIMARY KEY, wartosc TEXT);
              INSERT OR IGNORE INTO meta VALUES ('wersja_schematu','1');");
    }

    private void Exec(string sql)
    {
        using var c = _conn.CreateCommand();
        c.CommandText = sql;
        c.ExecuteNonQuery();
    }

    // Liczby trzymamy jako tekst w formacie niezależnym od języka, żeby nie tracić precyzji decimal.
    private static string D(decimal v) => Num.Format(v);

    public List<Element> LoadAll()
    {
        var list = new List<Element>();
        using var c = _conn.CreateCommand();
        c.CommandText = $"SELECT id, {Columns} FROM elementy ORDER BY id";
        using var r = c.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Element
            {
                Id = r.GetInt64(0),
                Nazwa = r.GetString(1), Wartosc = r.GetString(2), Obudowa = r.GetString(3),
                Typ = r.GetString(4), Kategoria = r.GetString(5), Jednostka = r.GetString(6),
                Ilosc = Num.Parse(r.GetString(7)), Cena = Num.Parse(r.GetString(8)),
                StanMinimalny = Num.Parse(r.GetString(9)),
                Lokalizacja = r.GetString(10), Dokumentacja = r.GetString(11), Komentarz = r.GetString(12),
                WlasnyStatus = r.GetString(13), Zamiennik = r.GetString(14), Widoczny = r.GetInt64(15) != 0,
            });
        }
        return list;
    }

    private static void Bind(SqliteCommand c, Element e)
    {
        c.Parameters.Clear();
        c.Parameters.AddWithValue("$nazwa", e.Nazwa ?? "");
        c.Parameters.AddWithValue("$wartosc", e.Wartosc ?? "");
        c.Parameters.AddWithValue("$obudowa", e.Obudowa ?? "");
        c.Parameters.AddWithValue("$typ", e.Typ ?? "");
        c.Parameters.AddWithValue("$kategoria", e.Kategoria ?? "");
        c.Parameters.AddWithValue("$jednostka", e.Jednostka ?? "");
        c.Parameters.AddWithValue("$ilosc", D(e.Ilosc));
        c.Parameters.AddWithValue("$cena", D(e.Cena));
        c.Parameters.AddWithValue("$stan", D(e.StanMinimalny));
        c.Parameters.AddWithValue("$lok", e.Lokalizacja ?? "");
        c.Parameters.AddWithValue("$dok", e.Dokumentacja ?? "");
        c.Parameters.AddWithValue("$kom", e.Komentarz ?? "");
        c.Parameters.AddWithValue("$ws", e.WlasnyStatus ?? "");
        c.Parameters.AddWithValue("$zam", e.Zamiennik ?? "");
        c.Parameters.AddWithValue("$wid", e.Widoczny ? 1 : 0);
    }

    private const string Values = "$nazwa,$wartosc,$obudowa,$typ,$kategoria,$jednostka,$ilosc,$cena,$stan,$lok,$dok,$kom,$ws,$zam,$wid";

    /// <summary>Dodaje element. Jeśli e.Id &gt; 0 i takie id jest wolne, zostaje zachowane.</summary>
    public void Insert(Element e, SqliteTransaction? tx = null)
    {
        using var c = _conn.CreateCommand();
        c.Transaction = tx;
        Bind(c, e);
        if (e.Id > 0)
        {
            c.CommandText = $"INSERT OR IGNORE INTO elementy (id, {Columns}) VALUES ($id, {Values})";
            c.Parameters.AddWithValue("$id", e.Id);
            if (c.ExecuteNonQuery() == 1) return;
            c.Parameters.Remove(c.Parameters["$id"]);
        }
        c.CommandText = $"INSERT INTO elementy ({Columns}) VALUES ({Values}) RETURNING id";
        e.Id = (long)c.ExecuteScalar()!;
    }

    public void Update(Element e)
    {
        using var c = _conn.CreateCommand();
        Bind(c, e);
        c.CommandText = @"UPDATE elementy SET nazwa=$nazwa, wartosc=$wartosc, obudowa=$obudowa, typ=$typ,
            kategoria=$kategoria, jednostka=$jednostka, ilosc=$ilosc, cena=$cena, stan_minimalny=$stan,
            lokalizacja=$lok, dokumentacja=$dok, komentarz=$kom, wlasny_status=$ws, zamiennik=$zam, widoczny=$wid
            WHERE id=$id";
        c.Parameters.AddWithValue("$id", e.Id);
        c.ExecuteNonQuery();
    }

    public void Delete(IEnumerable<long> ids)
    {
        using var tx = _conn.BeginTransaction();
        using var c = _conn.CreateCommand();
        c.Transaction = tx;
        c.CommandText = "DELETE FROM elementy WHERE id=$id";
        var p = c.Parameters.Add("$id", SqliteType.Integer);
        foreach (var id in ids) { p.Value = id; c.ExecuteNonQuery(); }
        tx.Commit();
    }

    /// <summary>Dodaje wiele elementów w jednej transakcji. replaceAll usuwa wcześniej całą zawartość.</summary>
    public void InsertMany(IEnumerable<Element> items, bool replaceAll)
    {
        using var tx = _conn.BeginTransaction();
        if (replaceAll)
        {
            using var d = _conn.CreateCommand();
            d.Transaction = tx;
            d.CommandText = "DELETE FROM elementy; DELETE FROM sqlite_sequence WHERE name='elementy';";
            d.ExecuteNonQuery();
        }
        foreach (var e in items)
        {
            if (!replaceAll) e.Id = 0; // dopisywanie: zawsze nowe id
            Insert(e, tx);
        }
        tx.Commit();
    }

    /// <summary>Kopia zapasowa całej bazy (bezpieczna także przy otwartym połączeniu).</summary>
    public void BackupTo(string file)
    {
        if (File.Exists(file)) File.Delete(file);
        using var dst = new SqliteConnection($"Data Source={file};Pooling=False");
        dst.Open();
        _conn.BackupDatabase(dst);
    }

    public void Dispose() => _conn.Dispose();
}
