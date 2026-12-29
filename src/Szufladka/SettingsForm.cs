using Szufladka.Core;

namespace Szufladka;

/// <summary>Okno Opcje → Ustawienia.</summary>
public sealed class SettingsForm : Form
{
    public sealed class ColumnOption
    {
        public required string Key { get; init; }
        public required string Header { get; init; }
        public bool Visible { get; set; }
    }

    private readonly AppSettings _s;
    private readonly string _dataDir;
    private readonly List<ColumnOption> _columns;
    private readonly List<CheckBox> _colChecks = new();

    /// <summary>Nowy katalog domowy wybrany przez użytkownika (null = bez zmian, "" = domyślny).</summary>
    public string? NewDataDir { get; private set; }

    private readonly Label _homeDir = new() { AutoSize = true, MaximumSize = new Size(330, 0), Margin = new Padding(3, 2, 3, 8) };
    private readonly CheckBox _kopiaStart = new() { AutoSize = true, Text = "Automatyczna kopia bazy podczas uruchamiania programu" };
    private readonly CheckBox _kopiaCzas = new() { AutoSize = true, Text = "Kopia czasowa podczas pracy programu" };
    private readonly ComboBox _kopiaCo = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 80 };
    private readonly NumericUpDown _kopiaDni = new() { Minimum = 1, Maximum = 3650, Width = 80 };
    private readonly TextBox _folderKopii = new() { Width = 250 };
    private readonly TextBox _folderEksportu = new() { Width = 250 };
    private readonly CheckBox _pytaj = new() { AutoSize = true, Text = "Przy eksporcie pytaj, gdzie zapisać plik" };
    private readonly CheckBox _autoEksport = new() { AutoSize = true, Text = "Eksportuj XML automatycznie przy zamykaniu" };
    private readonly CheckBox _pamietajOkno = new() { AutoSize = true, Text = "Zapamiętaj ostatni stan okna" };
    private readonly CheckBox _pamietajFiltry = new() { AutoSize = true, Text = "Zapamiętaj ostatni stan wyszukiwarki" };
    private readonly ComboBox _motyw = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };

    private static readonly (ThemeMode Mode, string Label)[] Modes =
    {
        (ThemeMode.Systemowy, "Jak w Windows"), (ThemeMode.Jasny, "Jasny"), (ThemeMode.Ciemny, "Ciemny"),
    };

    public SettingsForm(AppSettings s, string dataDir, List<ColumnOption> columns)
    {
        _s = s;
        _dataDir = dataDir;
        _columns = columns;
        Text = "Ustawienia";
        Icon = Program.AppIcon();
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9f);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        // wartości
        _homeDir.Text = dataDir;
        _kopiaStart.Checked = s.KopiaPrzyStarcie;
        _kopiaCzas.Checked = s.KopiaCzasowa;
        foreach (var m in new[] { "1", "3", "5", "10", "15", "30", "60", "120" }) _kopiaCo.Items.Add(m);
        _kopiaCo.Text = Math.Max(1, s.KopiaCoMin).ToString();
        _kopiaDni.Value = Math.Clamp(s.KopiaDni, 1, 3650);
        _folderKopii.Text = s.FolderKopii;
        _folderKopii.PlaceholderText = "domyślnie: katalog domowy\\Kopie";
        _folderEksportu.Text = s.FolderEksportu;
        _folderEksportu.PlaceholderText = "domyślnie: Dokumenty";
        _pytaj.Checked = s.PytajGdzieEksportowac;
        _autoEksport.Checked = s.EksportPrzyZamknieciu;
        _pamietajOkno.Checked = s.PamietajOkno;
        _pamietajFiltry.Checked = s.PamietajFiltry;
        foreach (var m in Modes) _motyw.Items.Add(m.Label);
        _motyw.SelectedIndex = Array.FindIndex(Modes, m => m.Mode == Theme.Parse(s.Motyw));
        _kopiaCzas.CheckedChanged += (_, _) => _kopiaCo.Enabled = _kopiaCzas.Checked;
        _kopiaCo.Enabled = _kopiaCzas.Checked;

        var root = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 2, Padding = new Padding(10), Dock = DockStyle.Fill };
        root.Controls.Add(BuildColumnsGroup(), 0, 0);

        var right = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        right.Controls.Add(BuildHomeGroup());
        right.Controls.Add(BuildDbGroup());
        right.Controls.Add(BuildExportGroup());
        right.Controls.Add(BuildWindowGroup());
        root.Controls.Add(right, 1, 0);

        var ok = new Button { Text = "Zapisz", AutoSize = true, Padding = new Padding(14, 2, 14, 2) };
        var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel, Padding = new Padding(10, 2, 10, 2) };
        ok.Click += (_, _) => { if (Commit()) { DialogResult = DialogResult.OK; Close(); } };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 0) };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 1);
        root.SetColumnSpan(buttons, 2);

        Controls.Add(root);
        AcceptButton = ok;
        CancelButton = cancel;
        Theme.Apply(this);
    }

    private static GroupBox Group(string text, Control content)
    {
        var g = new GroupBox { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 6, 10, 8), Margin = new Padding(6), MinimumSize = new Size(380, 0) };
        content.Dock = DockStyle.Fill;
        g.Controls.Add(content);
        return g;
    }

    private static TableLayoutPanel Table(int cols)
    {
        var t = new TableLayoutPanel { AutoSize = true, ColumnCount = cols, Margin = Padding.Empty };
        for (int i = 0; i < cols; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return t;
    }

    private static Label L(string text, AnchorStyles anchor = AnchorStyles.Left, int left = 3) =>
        new() { Text = text, AutoSize = true, Anchor = anchor, Margin = new Padding(left, 6, 6, 6) };

    private Control BuildColumnsGroup()
    {
        var t = Table(2);
        foreach (var c in _columns)
        {
            t.Controls.Add(L("Kolumna " + c.Header, AnchorStyles.Right, 12));
            var cb = new CheckBox { Text = "widoczna", AutoSize = true, Checked = c.Visible, Anchor = AnchorStyles.Left, Tag = c };
            _colChecks.Add(cb);
            t.Controls.Add(cb);
        }
        var g = Group("Widoczność kolumn", t);
        g.MinimumSize = new Size(300, 0);
        g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        return g;
    }

    private Control BuildHomeGroup()
    {
        var t = Table(1);
        t.Controls.Add(new Label { Text = "Aktualny katalog:", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 4, 3, 2) });
        t.Controls.Add(_homeDir);
        var hint = new Label { Text = "Tu są baza, ustawienia i kopie zapasowe.", AutoSize = true, Tag = "dim", ForeColor = Theme.ForeDim };
        t.Controls.Add(hint);

        var choose = new Button { Text = "Wybierz katalog", AutoSize = true };
        choose.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { Description = "Wybierz katalog domowy programu (baza, ustawienia, kopie)", UseDescriptionForTitle = true, ShowNewFolderButton = true };
            if (Directory.Exists(_homeDir.Text)) d.InitialDirectory = _homeDir.Text;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (!Paths.CanWrite(d.SelectedPath))
            {
                MessageBox.Show(this, "Do tego katalogu nie można zapisywać.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            NewDataDir = d.SelectedPath;
            _homeDir.Text = d.SelectedPath + "   (po zapisaniu program uruchomi się ponownie)";
        };
        var reset = new Button { Text = "Domyślny", AutoSize = true };
        reset.Click += (_, _) =>
        {
            NewDataDir = "";
            _homeDir.Text = Paths.DefaultDataDir() + "   (po zapisaniu program uruchomi się ponownie)";
        };
        var bt = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = Padding.Empty };
        bt.Controls.Add(choose);
        bt.Controls.Add(reset);
        t.Controls.Add(bt);
        bt.Anchor = AnchorStyles.Right;
        return Group("Katalog domowy aplikacji", t);
    }

    private Control BuildDbGroup()
    {
        var t = Table(3);
        Span(t, _kopiaStart);
        Span(t, _kopiaCzas);
        t.Controls.Add(L("Automatyczna kopia co", left: 22));
        t.Controls.Add(_kopiaCo);
        t.Controls.Add(L("min"));
        t.Controls.Add(L("Przechowuj kopie", left: 22));
        t.Controls.Add(_kopiaDni);
        t.Controls.Add(L("dni"));
        t.Controls.Add(L("Folder kopii", left: 3));
        t.Controls.Add(_folderKopii);
        t.Controls.Add(Browse(_folderKopii, "Wybierz folder na kopie zapasowe bazy"));
        var hint = new Label
        {
            Text = "Kopia czasowa robi się tylko wtedy, gdy od ostatniej kopii coś się zmieniło. Zawsze zostają co najmniej 3 najnowsze kopie.",
            AutoSize = true, MaximumSize = new Size(380, 0), Tag = "dim", ForeColor = Theme.ForeDim, Margin = new Padding(3, 6, 3, 0),
        };
        Span(t, hint);
        return Group("Baza danych", t);
    }

    private Control BuildExportGroup()
    {
        var t = Table(3);
        t.Controls.Add(L("Folder eksportu"));
        t.Controls.Add(_folderEksportu);
        t.Controls.Add(Browse(_folderEksportu, "Wybierz folder na pliki eksportu XML"));
        Span(t, _pytaj);
        Span(t, _autoEksport);
        var hint = new Label
        {
            Text = $"Nazwa pliku: BazaElementow_{DateTime.Now:dd.MM.yyyy_HH_mm_ss}.xml",
            AutoSize = true, Tag = "dim", ForeColor = Theme.ForeDim, Margin = new Padding(3, 6, 3, 0),
        };
        Span(t, hint);
        return Group("Eksport XML", t);
    }

    private Control BuildWindowGroup()
    {
        var t = Table(2);
        Span(t, _pamietajOkno);
        Span(t, _pamietajFiltry);
        t.Controls.Add(L("Motyw"));
        t.Controls.Add(_motyw);
        return Group("Ustawienia głównego okna programu", t);
    }

    private static void Span(TableLayoutPanel t, Control c)
    {
        c.Margin = new Padding(3, 4, 3, 2);
        t.Controls.Add(c);
        t.SetColumnSpan(c, t.ColumnCount);
    }

    private Button Browse(TextBox target, string description)
    {
        var b = new Button { Text = "…", Width = 32, Margin = new Padding(4, 2, 0, 2) };
        b.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { Description = description, UseDescriptionForTitle = true, ShowNewFolderButton = true };
            if (Directory.Exists(target.Text)) d.InitialDirectory = target.Text;
            if (d.ShowDialog(this) == DialogResult.OK) target.Text = d.SelectedPath;
        };
        return b;
    }

    private bool Commit()
    {
        if (!int.TryParse(_kopiaCo.Text.Trim(), out var co) || co < 1 || co > 1440)
        {
            MessageBox.Show(this, "„Automatyczna kopia co” musi być liczbą minut od 1 do 1440.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _kopiaCo.Focus();
            return false;
        }
        foreach (var (tb, name) in new[] { (_folderKopii, "Folder kopii"), (_folderEksportu, "Folder eksportu") })
        {
            var path = tb.Text.Trim();
            if (path.Length == 0) continue;
            if (!Paths.CanWrite(path))
            {
                MessageBox.Show(this, $"{name}: nie można zapisywać w folderze\n{path}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tb.Focus();
                return false;
            }
        }
        _s.KopiaPrzyStarcie = _kopiaStart.Checked;
        _s.KopiaCzasowa = _kopiaCzas.Checked;
        _s.KopiaCoMin = co;
        _s.KopiaDni = (int)_kopiaDni.Value;
        _s.FolderKopii = _folderKopii.Text.Trim();
        _s.FolderEksportu = _folderEksportu.Text.Trim();
        _s.PytajGdzieEksportowac = _pytaj.Checked;
        _s.EksportPrzyZamknieciu = _autoEksport.Checked;
        _s.PamietajOkno = _pamietajOkno.Checked;
        _s.PamietajFiltry = _pamietajFiltry.Checked;
        _s.Motyw = Modes[Math.Max(0, _motyw.SelectedIndex)].Mode.ToString();
        foreach (var cb in _colChecks) ((ColumnOption)cb.Tag!).Visible = cb.Checked;
        return true;
    }
}
