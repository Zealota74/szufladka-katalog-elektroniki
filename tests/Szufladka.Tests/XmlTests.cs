using System.Diagnostics;
using System.Text;
using System.Xml.Linq;
using Szufladka.Core;
using Xunit;
using Xunit.Abstractions;

namespace Szufladka.Tests;

public class XmlTests
{
    private readonly ITestOutputHelper _out;
    public XmlTests(ITestOutputHelper o) => _out = o;

    public static IEnumerable<object[]> Files() =>
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "data"), "*.xml").Select(f => new object[] { Path.GetFileName(f) });

    private static string FilePath(string name) => Path.Combine(AppContext.BaseDirectory, "data", name);

    /// <summary>Każdy ELEMENT jako słownik znacznik → tekst.</summary>
    private static List<Dictionary<string, string>> Raw(string path) =>
        XDocument.Load(path).Descendants("ELEMENT")
            .Select(e => e.Elements().ToDictionary(c => c.Name.LocalName, c => c.Value))
            .ToList();

    private static string TempFile(string ext) => Path.Combine(Path.GetTempPath(), $"szuf_{Guid.NewGuid():N}{ext}");

    [Theory, MemberData(nameof(Files))]
    public void Import_WczytujeWszystkieElementyIPola(string name)
    {
        var path = FilePath(name);
        var raw = Raw(path);
        var res = XmlFormat.Import(path);

        Assert.Empty(res.UnknownTags);
        Assert.Empty(res.Warnings);
        Assert.Equal(raw.Count, res.Elements.Count);
        _out.WriteLine($"{name}: {res.Elements.Count} elementów");

        // Pole po polu: to, co zaimportowane, musi dać dokładnie te same znaczniki i teksty.
        for (int i = 0; i < raw.Count; i++)
        {
            var e = res.Elements[i];
            var r = raw[i];
            Assert.Equal(long.Parse(r["ID_BAZY"]), e.Id);
            Assert.Equal(r.GetValueOrDefault("NAZWA", ""), e.Nazwa);
            Assert.Equal(r.GetValueOrDefault("WARTOSC", ""), e.Wartosc);
            Assert.Equal(r.GetValueOrDefault("OBUDOWA", ""), e.Obudowa);
            Assert.Equal(r.GetValueOrDefault("TYP_NAZWA", ""), e.Typ);
            Assert.Equal(r.GetValueOrDefault("KATEGORIA_NAZWA", ""), e.Kategoria);
            Assert.Equal(r.GetValueOrDefault("JEDNOSTKA", ""), e.Jednostka);
            Assert.Equal(Num.Parse(r.GetValueOrDefault("ILOSC")), e.Ilosc);
            Assert.Equal(Num.Parse(r.GetValueOrDefault("CENA")), e.Cena);
            Assert.Equal(Num.Parse(r.GetValueOrDefault("STAN_MINIMALNY")), e.StanMinimalny);
            Assert.Equal(r.GetValueOrDefault("LOKALIZACJA_NAZWA", ""), e.Lokalizacja);
            Assert.Equal(r.GetValueOrDefault("DOKUMENTACJA_LINK", ""), e.Dokumentacja);
            Assert.Equal(r.GetValueOrDefault("KOMENTARZ", ""), e.Komentarz);
        }
    }

    [Theory, MemberData(nameof(Files))]
    public void RoundTrip_PrzezBazeSQLite_DajeTeSameDane(string name)
    {
        var path = FilePath(name);
        string dbFile = TempFile(".db"), outFile = TempFile(".xml");
        try
        {
            using (var db = new Database(dbFile))
                db.InsertMany(XmlFormat.Import(path).Elements, replaceAll: true);

            List<Element> loaded;
            using (var db = new Database(dbFile)) loaded = db.LoadAll(); // świeże otwarcie bazy
            XmlFormat.Export(outFile, loaded);

            // Kolejność w pliku nie ma znaczenia; porównujemy elementy o tym samym ID_BAZY.
            var a = Raw(path).OrderBy(d => long.Parse(d["ID_BAZY"])).ToList();
            var b = Raw(outFile).OrderBy(d => long.Parse(d["ID_BAZY"])).ToList();
            Assert.Equal(a.Count, a.Select(d => d["ID_BAZY"]).Distinct().Count());
            Assert.Equal(a.Count, b.Count);
            int pustePola = 0;
            for (int i = 0; i < a.Count; i++)
            {
                // Brak znacznika i pusty znacznik <X /> oznaczają to samo (pusty tekst).
                foreach (var k in a[i].Keys.Union(b[i].Keys))
                {
                    var va = a[i].GetValueOrDefault(k, "");
                    var vb = b[i].GetValueOrDefault(k, "");
                    if (!a[i].ContainsKey(k)) pustePola++;
                    Assert.True(va == vb, $"Element {i + 1}, pole {k}: „{va}” ≠ „{vb}”");
                }
            }
            _out.WriteLine($"{name}: pola nieobecne w oryginale, zapisane jako puste <X />: {pustePola}");

            Assert.True(File.ReadAllBytes(outFile).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));
            _out.WriteLine($"{name}: import → SQLite → eksport identyczny ({a.Count} elementów)");
        }
        finally { foreach (var f in new[] { dbFile, outFile }) try { File.Delete(f); } catch { } }
    }

    [Fact]
    public void Dopisywanie_NadajeNoweId_IZachowujeIstniejace()
    {
        string dbFile = TempFile(".db");
        try
        {
            using var db = new Database(dbFile);
            db.InsertMany(new[] { new Element { Id = 5, Wartosc = "A" } }, replaceAll: true);
            db.InsertMany(new[] { new Element { Id = 5, Wartosc = "B" } }, replaceAll: false);
            var all = db.LoadAll();
            Assert.Equal(2, all.Count);
            Assert.Equal(5, all.Single(e => e.Wartosc == "A").Id);
            Assert.NotEqual(5, all.Single(e => e.Wartosc == "B").Id);
        }
        finally { try { File.Delete(dbFile); } catch { } }
    }

    [Fact]
    public void PolaDodatkowe_PrzechodzaPrzezEksportIImport()
    {
        var e = new Element { Id = 1, Nazwa = "Rezystor", Wartosc = "10k", Ilosc = 2.5m, Cena = 0.12m,
            WlasnyStatus = "Zamówić", Zamiennik = "RC0805", Widoczny = false, Komentarz = "a & b < c" };
        var ms = new MemoryStream();
        XmlFormat.Export(ms, new[] { e });
        ms.Position = 0;
        var back = XmlFormat.Import(ms).Elements.Single();
        Assert.Equal(e.Wartosc, back.Wartosc);
        Assert.Equal(2.5m, back.Ilosc);
        Assert.Equal(0.12m, back.Cena);
        Assert.Equal("Zamówić", back.WlasnyStatus);
        Assert.Equal("RC0805", back.Zamiennik);
        Assert.False(back.Widoczny);
        Assert.Equal("a & b < c", back.Komentarz);
    }

    [Fact]
    public void Liczby_ZPrzecinkiemIKropka()
    {
        Assert.Equal(1.5m, Num.Parse("1,5"));
        Assert.Equal(1.5m, Num.Parse("1.5"));
        Assert.Equal(0m, Num.Parse(""));
        Assert.Equal("1.5", Num.Format(1.50m));
        Assert.Equal("10", Num.Format(10.000m));
    }

    [Fact]
    public void Wydajnosc_100000Elementow()
    {
        var rnd = new Random(1);
        string[] kat = { "Mikrokontroler", "Przetwornica DC/DC", "Wzmacniacz", "I2C", "Rezystor", "Kondensator" };
        var all = Enumerable.Range(1, 100_000).Select(i => new Element
        {
            Id = i, Nazwa = "Układ scalony", Wartosc = $"STM32F{rnd.Next(1000):000}X{i}", Obudowa = "LQFP" + rnd.Next(32, 144),
            Kategoria = kat[rnd.Next(kat.Length)], Typ = rnd.Next(2) == 0 ? "Cyfrowy" : "Analogowy",
            Ilosc = rnd.Next(0, 50), StanMinimalny = 1, Lokalizacja = "Pudełko nr " + rnd.Next(20),
        }).ToList();

        // Pierwsze przejście buduje pamięć podręczną wyszukiwania.
        new Filter { Szukaj = "x" }.Apply(all);

        var sw = Stopwatch.StartNew();
        var r1 = new Filter { Kategoria = "Mikrokontroler" }.Apply(all);
        var r2 = new Filter { Szukaj = "stm32f12 lqfp64" }.Apply(all);
        var r3 = new Filter { Wartosc = "F12", Obudowa = "64", Status = StatusFilter.NaStanie }.Apply(all);
        sw.Stop();
        _out.WriteLine($"3 filtry na 100 000 elementów: {sw.ElapsedMilliseconds} ms (wyniki {r1.Count}, {r2.Count}, {r3.Count})");
        Assert.True(sw.ElapsedMilliseconds < 500);

        string dbFile = TempFile(".db");
        try
        {
            using var db = new Database(dbFile);
            sw.Restart(); db.InsertMany(all, replaceAll: true); var tIns = sw.ElapsedMilliseconds;
            sw.Restart(); var loaded = db.LoadAll(); var tLoad = sw.ElapsedMilliseconds;
            _out.WriteLine($"SQLite: zapis 100 000 = {tIns} ms, odczyt = {tLoad} ms");
            Assert.Equal(100_000, loaded.Count);
        }
        finally { try { File.Delete(dbFile); } catch { } }
    }
}
