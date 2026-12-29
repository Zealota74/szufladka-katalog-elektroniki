namespace Szufladka;

public sealed class HelpForm : Form
{
    public HelpForm(string dataDir)
    {
        Text = "Pomoc – Szufladka";
        Icon = Program.AppIcon();
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.5f);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        Size = new Size(720, 640);

        var version = typeof(HelpForm).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
        var box = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = SystemColors.Window,
            DetectUrls = true,
            Text = HelpText(version, dataDir),
        };
        box.LinkClicked += (_, e) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.LinkText!) { UseShellExecute = true }); } catch { }
        };
        var ok = new Button { Text = "Zamknij", DialogResult = DialogResult.OK, AutoSize = true, Anchor = AnchorStyles.Right };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(ok);
        var pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 0), BackColor = SystemColors.Window, Tag = "window" };
        pad.Controls.Add(box);
        Controls.Add(pad);
        Controls.Add(bottom);
        AcceptButton = ok;
        CancelButton = ok;
        Theme.Apply(this);
    }

    private static string HelpText(string version, string dataDir) => $@"Szufladka {version} – katalog części elektronicznych

JAK KORZYSTAĆ
• Tabela pokazuje wszystkie elementy. Filtry na górze działają od razu: kategoria, typ, status, „szukaj wszędzie” (kilka słów = wszystkie muszą wystąpić), wartość i obudowa.
• Kliknięcie nagłówka kolumny sortuje (drugie kliknięcie odwraca kolejność, kliknięcie „Lp” przywraca kolejność dodania). Kolumny można przeciągać i zmieniać ich szerokość, a prawy klik na nagłówku pozwala je ukrywać.
• Podwójne kliknięcie wiersza otwiera edycję. Podwójne kliknięcie linku otwiera dokumentację.
• Wiersze z ilością poniżej stanu minimalnego mają czerwone pole „Ilość”.

SKRÓTY KLAWISZOWE
Ctrl+N lub Insert – nowy element      Enter – edycja      Ctrl+D – duplikuj
Delete – usuń zaznaczone              + / − – zmień ilość o 1
Ctrl+F – szukaj                        Esc – wyczyść filtry
Ctrl+I – import XML                    Ctrl+E – eksport XML
Ctrl+plus / Ctrl+minus – wielkość czcionki      F4 – otwórz dokumentację

IMPORT I EKSPORT XML
Program czyta i zapisuje pliki XML w formacie „BazaElementow_*.xml” (znaczniki ELEMENT, ID_BAZY, NAZWA, WARTOSC, OBUDOWA, TYP_NAZWA, KATEGORIA_NAZWA, JEDNOSTKA, ILOSC, CENA, STAN_MINIMALNY, LOKALIZACJA_NAZWA, DOKUMENTACJA_LINK, KOMENTARZ). Pola „Własny status”, „Zamiennik” i ukrycie elementu są zapisywane w dodatkowych znacznikach WLASNY_STATUS, ZAMIENNIK i WIDOCZNY tylko wtedy, gdy są ustawione.
Przy imporcie można zastąpić całą bazę albo dopisać elementy. Przed każdym importem robiona jest kopia zapasowa.

DANE I KOPIE ZAPASOWE
Baza (plik SQLite) i ustawienia są w folderze:
{dataDir}
Program robi kopię bazy przy uruchomieniu, przed każdym importem oraz co ustalony czas podczas pracy (gdy coś się zmieniło). Kopie trafiają domyślnie do podfolderu „Kopie” w katalogu domowym i są przechowywane przez ustaloną liczbę dni. Wszystko to, a także katalog domowy, folder eksportu XML, widoczne kolumny i motyw (jasny/ciemny), ustawisz w menu Opcje → Ustawienia.
Eksportowany plik ma w nazwie datę i godzinę, np. BazaElementow_12.12.2026_02_15_00.xml.

INSPIRACJA
Pomysł, układ okna i zestaw pól wzorowane są na darmowym programie „Katalog Elektronika”. Szufladka jest niezależnym programem napisanym od nowa: nie zawiera kodu, grafik ani innych elementów tamtego programu i nie jest z nim w żaden sposób związana. Dziękujemy jego autorowi za świetny pomysł.

LICENCJA
Szufladka jest wolnym oprogramowaniem na licencji MIT. Można go używać, kopiować, zmieniać i rozpowszechniać, także w celach komercyjnych, pod warunkiem zachowania informacji o licencji. Program jest dostarczany „tak jak jest”, bez żadnej gwarancji.
Wykorzystane biblioteki: .NET (MIT), Microsoft.Data.Sqlite (MIT), SQLite (domena publiczna), SQLitePCLRaw (Apache 2.0).
";
}
