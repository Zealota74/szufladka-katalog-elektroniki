namespace Szufladka.Core;

/// <summary>Jeden komponent w bazie.</summary>
public sealed class Element
{
    public long Id { get; set; }
    public string Nazwa { get; set; } = "";
    public string Wartosc { get; set; } = "";
    public string Obudowa { get; set; } = "";
    public string Typ { get; set; } = "";
    public string Kategoria { get; set; } = "";
    public string Jednostka { get; set; } = "szt";
    public decimal Ilosc { get; set; }
    public decimal Cena { get; set; }
    public decimal StanMinimalny { get; set; }
    public string Lokalizacja { get; set; } = "";
    public string Dokumentacja { get; set; } = "";
    public string Komentarz { get; set; } = "";
    public string WlasnyStatus { get; set; } = "";
    public string Zamiennik { get; set; } = "";
    public bool Widoczny { get; set; } = true;

    /// <summary>Tekst do szybkiego wyszukiwania (małe litery, wszystkie pola tekstowe).</summary>
    internal string? SearchCache;

    public string SearchText => SearchCache ??= string.Join('\u0001',
        Nazwa, Wartosc, Obudowa, Typ, Kategoria, Lokalizacja, Dokumentacja, Komentarz, WlasnyStatus, Zamiennik)
        .ToLowerInvariant();

    public void InvalidateCache() => SearchCache = null;

    public Element Clone()
    {
        var e = (Element)MemberwiseClone();
        e.SearchCache = null;
        return e;
    }

    public void CopyFrom(Element o)
    {
        Nazwa = o.Nazwa; Wartosc = o.Wartosc; Obudowa = o.Obudowa; Typ = o.Typ; Kategoria = o.Kategoria;
        Jednostka = o.Jednostka; Ilosc = o.Ilosc; Cena = o.Cena; StanMinimalny = o.StanMinimalny;
        Lokalizacja = o.Lokalizacja; Dokumentacja = o.Dokumentacja; Komentarz = o.Komentarz;
        WlasnyStatus = o.WlasnyStatus; Zamiennik = o.Zamiennik; Widoczny = o.Widoczny;
        InvalidateCache();
    }

    public bool PonizejMinimum => StanMinimalny > 0 && Ilosc < StanMinimalny;
}
