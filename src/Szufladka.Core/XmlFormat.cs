using System.Text;
using System.Xml;

namespace Szufladka.Core;

/// <summary>
/// Import i eksport XML w formacie plików „BazaElementow_*.xml”:
/// &lt;KatalogElektronika&gt;&lt;BazaElementow_dd.MM.yyyy_HH_mm_ss&gt;&lt;ELEMENT&gt;...&lt;/ELEMENT&gt;...
/// Puste pola są zapisywane jako &lt;POLE /&gt;; przy imporcie brak pola i pole puste znaczą to samo.
/// </summary>
public static class XmlFormat
{
    public sealed class ImportResult
    {
        public List<Element> Elements { get; } = new();
        /// <summary>Nazwy znaczników, których program nie rozpoznał (z liczbą wystąpień).</summary>
        public Dictionary<string, int> UnknownTags { get; } = new();
        public List<string> Warnings { get; } = new();
    }

    public static ImportResult Import(string path)
    {
        using var fs = File.OpenRead(path);
        return Import(fs);
    }

    public static ImportResult Import(Stream stream)
    {
        var res = new ImportResult();
        var doc = new XmlDocument { PreserveWhitespace = false, XmlResolver = null };
        using (var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            doc.Load(reader);

        var nodes = doc.GetElementsByTagName("ELEMENT");
        int idx = 0;
        foreach (XmlElement node in nodes)
        {
            idx++;
            var e = new Element { Jednostka = "" };
            foreach (XmlNode child in node.ChildNodes)
            {
                if (child is not XmlElement f) continue;
                string v = f.InnerText;
                switch (f.Name)
                {
                    case "ID_BAZY":
                        if (long.TryParse(v.Trim(), out var id)) e.Id = id;
                        else res.Warnings.Add($"Element {idx}: nieprawidłowe ID_BAZY „{v}”.");
                        break;
                    case "NAZWA": e.Nazwa = v; break;
                    case "WARTOSC": e.Wartosc = v; break;
                    case "OBUDOWA": e.Obudowa = v; break;
                    case "TYP_NAZWA": e.Typ = v; break;
                    case "KATEGORIA_NAZWA": e.Kategoria = v; break;
                    case "JEDNOSTKA": e.Jednostka = v; break;
                    case "ILOSC": e.Ilosc = Number(v, "ILOSC", idx, res); break;
                    case "CENA": e.Cena = Number(v, "CENA", idx, res); break;
                    case "STAN_MINIMALNY": e.StanMinimalny = Number(v, "STAN_MINIMALNY", idx, res); break;
                    case "LOKALIZACJA_NAZWA": e.Lokalizacja = v; break;
                    case "DOKUMENTACJA_LINK": e.Dokumentacja = v; break;
                    case "KOMENTARZ": e.Komentarz = v; break;
                    // Pola dodatkowe tego programu (w oryginalnych plikach ich nie ma):
                    case "WLASNY_STATUS": e.WlasnyStatus = v; break;
                    case "ZAMIENNIK": e.Zamiennik = v; break;
                    case "WIDOCZNY": e.Widoczny = !(v.Trim().Equals("false", StringComparison.OrdinalIgnoreCase) || v.Trim() == "0"); break;
                    default:
                        res.UnknownTags[f.Name] = res.UnknownTags.GetValueOrDefault(f.Name) + 1;
                        break;
                }
            }
            res.Elements.Add(e);
        }
        return res;
    }

    private static decimal Number(string v, string field, int idx, ImportResult res)
    {
        if (Num.TryParse(v, out var d)) return d;
        res.Warnings.Add($"Element {idx}: pole {field} „{v}” nie jest liczbą, przyjęto 0.");
        return 0;
    }

    public static void Export(string path, IEnumerable<Element> elements, DateTime? when = null)
    {
        using var fs = File.Create(path);
        Export(fs, elements, when);
    }

    public static void Export(Stream stream, IEnumerable<Element> elements, DateTime? when = null)
    {
        var t = when ?? DateTime.Now;
        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(true),
            Indent = true,
            IndentChars = "  ",
            NewLineChars = "\r\n",
            NewLineHandling = NewLineHandling.Replace,
        };
        using var w = XmlWriter.Create(stream, settings);
        w.WriteStartDocument();
        w.WriteStartElement("KatalogElektronika");
        w.WriteStartElement($"BazaElementow_{t:dd.MM.yyyy_HH_mm_ss}");
        foreach (var e in elements)
        {
            w.WriteStartElement("ELEMENT");
            w.WriteElementString("ID_BAZY", e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Std(w, "NAZWA", e.Nazwa);
            Std(w, "WARTOSC", e.Wartosc);
            Std(w, "OBUDOWA", e.Obudowa);
            Std(w, "TYP_NAZWA", e.Typ);
            Std(w, "KATEGORIA_NAZWA", e.Kategoria);
            Std(w, "JEDNOSTKA", e.Jednostka);
            w.WriteElementString("ILOSC", Num.Format(e.Ilosc));
            w.WriteElementString("CENA", Num.Format(e.Cena));
            w.WriteElementString("STAN_MINIMALNY", Num.Format(e.StanMinimalny));
            Std(w, "LOKALIZACJA_NAZWA", e.Lokalizacja);
            Std(w, "DOKUMENTACJA_LINK", e.Dokumentacja);
            Std(w, "KOMENTARZ", e.Komentarz);
            Opt(w, "WLASNY_STATUS", e.WlasnyStatus);
            Opt(w, "ZAMIENNIK", e.Zamiennik);
            if (!e.Widoczny) w.WriteElementString("WIDOCZNY", "false");
            w.WriteEndElement();
        }
        w.WriteEndElement();
        w.WriteEndElement();
        w.WriteEndDocument();
    }

    /// <summary>Pole z oryginalnego formatu: zawsze zapisywane, puste jako &lt;POLE /&gt;.</summary>
    private static void Std(XmlWriter w, string name, string? value) => w.WriteElementString(name, value ?? "");

    /// <summary>Pole dodatkowe: zapisywane tylko, gdy ma wartość.</summary>
    private static void Opt(XmlWriter w, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value)) w.WriteElementString(name, value);
    }
}
