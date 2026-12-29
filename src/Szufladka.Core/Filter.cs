namespace Szufladka.Core;

public enum StatusFilter { Wszystkie, NaStanie, Brak, PonizejMinimum, WlasnyStatus }

public sealed class Filter
{
    public string Kategoria = "";
    public string Typ = "";
    public StatusFilter Status = StatusFilter.Wszystkie;
    public string WlasnyStatus = "";
    public string Szukaj = "";
    public string Wartosc = "";
    public string Obudowa = "";
    public bool PokazUkryte;

    public bool IsEmpty => Kategoria == "" && Typ == "" && Status == StatusFilter.Wszystkie
        && Szukaj.Trim() == "" && Wartosc.Trim() == "" && Obudowa.Trim() == "";

    /// <summary>Filtruje listę w pamięci. Dla dziesiątek tysięcy elementów trwa to milisekundy.</summary>
    public List<Element> Apply(IReadOnlyList<Element> all)
    {
        string[] words = Szukaj.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string war = Wartosc.Trim(), obu = Obudowa.Trim();
        var result = new List<Element>(all.Count);
        foreach (var e in all)
        {
            if (!PokazUkryte && !e.Widoczny) continue;
            if (Kategoria != "" && !string.Equals(e.Kategoria, Kategoria, StringComparison.CurrentCultureIgnoreCase)) continue;
            if (Typ != "" && !string.Equals(e.Typ, Typ, StringComparison.CurrentCultureIgnoreCase)) continue;
            switch (Status)
            {
                case StatusFilter.NaStanie: if (e.Ilosc <= 0) continue; break;
                case StatusFilter.Brak: if (e.Ilosc > 0) continue; break;
                case StatusFilter.PonizejMinimum: if (!e.PonizejMinimum) continue; break;
                case StatusFilter.WlasnyStatus:
                    if (!string.Equals(e.WlasnyStatus, WlasnyStatus, StringComparison.CurrentCultureIgnoreCase)) continue; break;
            }
            if (war != "" && e.Wartosc.IndexOf(war, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (obu != "" && e.Obudowa.IndexOf(obu, StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (words.Length > 0)
            {
                var st = e.SearchText;
                bool ok = true;
                foreach (var wd in words) if (!st.Contains(wd, StringComparison.Ordinal)) { ok = false; break; }
                if (!ok) continue;
            }
            result.Add(e);
        }
        return result;
    }
}
