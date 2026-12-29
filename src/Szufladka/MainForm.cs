using System.Diagnostics;
using System.Globalization;
using Szufladka.Core;

namespace Szufladka;

/// <summary>
/// Okno główne. Siatka działa w trybie wirtualnym: komórki są pobierane tylko dla
/// widocznych wierszy, a filtrowanie i sortowanie odbywa się na liście w pamięci.
/// Dzięki temu odświeżanie nie zwalnia wraz ze wzrostem bazy.
/// </summary>
public sealed class MainForm : Form
{
    private readonly Database _db;
    private readonly string _dataDir;
    private readonly AppSettings _settings;

    private List<Element> _all = new();
    private List<Element> _view = new();
    private readonly Filter _filter = new();

    private string _sortColumn = "";
    private bool _sortDesc;

    private static readonly CultureInfo Pl = CultureInfo.GetCultureInfo("pl-PL");
    private static readonly StringComparer PlCmp = StringComparer.Create(Pl, CompareOptions.IgnoreCase);

    // --- kontrolki ---
    private readonly DataGridView _grid = new BufferedGrid();
    private readonly ToolStripLabel _lblStats = new() { Alignment = ToolStripItemAlignment.Right };
    private readonly ToolStripTextBox _txtPos = new() { AutoSize = false, Width = 50, TextBoxTextAlign = HorizontalAlignment.Center };
    private readonly ToolStripLabel _lblOf = new("z 0");
    private readonly ToolStripComboBox _cbKategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 180, FlatStyle = FlatStyle.System };
    private readonly ToolStripComboBox _cbTyp = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 150, FlatStyle = FlatStyle.System };
    private readonly ToolStripComboBox _cbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 150, FlatStyle = FlatStyle.System };
    private readonly ToolStripTextBox _txtSzukaj = new() { AutoSize = false, Width = 220 };
    private readonly ToolStripTextBox _txtWartosc = new() { AutoSize = false, Width = 120 };
    private readonly ToolStripTextBox _txtObudowa = new() { AutoSize = false, Width = 100 };
    private readonly ToolStripMenuItem _miColumns = new("&Kolumny");
    private readonly ToolStripMenuItem _miShowHidden = new("Pokaż elementy &ukryte") { CheckOnClick = true };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 180 };
    private readonly System.Windows.Forms.Timer _backupTimer = new();
    private bool _dirty; // zmiany od ostatniej kopii czasowej

    /// <summary>Ustawiane, gdy zmieniono katalog domowy i program ma się uruchomić ponownie.</summary>
    public bool RestartRequested { get; private set; }
    private bool _suppressFilter;

    private const string AllKategorie = "— kategoria —";
    private const string AllTypy = "— typ —";

    private sealed record Col(string Key, string Header, int Width, Func<Element, object?> Get,
        DataGridViewContentAlignment Align = DataGridViewContentAlignment.MiddleCenter, bool DefaultVisible = true, bool Numeric = false);

    private readonly List<Col> _cols = new()
    {
        new("lp", "Lp", 50, _ => null),
        new("kategoria", "Kategoria", 170, e => e.Kategoria),
        new("typ", "Typ", 130, e => e.Typ),
        new("obudowa", "Obudowa", 95, e => e.Obudowa),
        new("nazwa", "Element", 120, e => e.Nazwa),
        new("wartosc", "Wartość", 170, e => e.Wartosc),
        new("ilosc", "Ilość", 55, e => e.Ilosc, Numeric: true),
        new("jednostka", "Jedn.", 45, e => e.Jednostka),
        new("cena", "Cena", 65, e => e.Cena, DataGridViewContentAlignment.MiddleRight, false, true),
        new("stanmin", "Stan min.", 65, e => e.StanMinimalny, DefaultVisible: false, Numeric: true),
        new("lokalizacja", "Lokalizacja", 200, e => e.Lokalizacja),
        new("dokumentacja", "Dok. link", 320, e => e.Dokumentacja),
        new("status", "Status", 90, e => e.WlasnyStatus),
        new("zamiennik", "Zamiennik", 120, e => e.Zamiennik),
        new("komentarz", "Komentarz", 250, e => e.Komentarz, DataGridViewContentAlignment.MiddleLeft, false),
    };

    public MainForm(Database db, string dataDir, AppSettings settings)
    {
        _db = db;
        _dataDir = dataDir;
        _settings = settings;

        Text = "Szufladka – katalog elektroniki";
        Icon = Program.AppIcon();
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        Font = new Font("Segoe UI", Math.Clamp(settings.FontSize, 7f, 20f));
        StartPosition = FormStartPosition.Manual;

        BuildGrid();
        var menu = BuildMenu();
        var tools = BuildToolbar();

        Controls.Add(_grid);
        Controls.Add(tools);
        Controls.Add(menu);
        MainMenuStrip = menu;

        _debounce.Tick += (_, _) => { _debounce.Stop(); ApplyFilter(); };
        _backupTimer.Tick += (_, _) => TimedBackup();
        ConfigureBackupTimer();
        RestoreWindow();
        ApplyTheme();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _grid.RowTemplate.Height = (int)(Font.Height * 1.5);
        _all = _db.LoadAll();
        RefreshFilterLists();
        if (_settings.PamietajFiltry) RestoreFilters();
        ApplyFilter();
    }

    private void RestoreFilters()
    {
        var f = _settings.Filtry;
        _suppressFilter = true;
        try
        {
            int i = _cbKategoria.Items.IndexOf(f.Kategoria); if (i > 0) _cbKategoria.SelectedIndex = i;
            i = _cbTyp.Items.IndexOf(f.Typ); if (i > 0) _cbTyp.SelectedIndex = i;
            for (i = 0; i < _cbStatus.Items.Count; i++)
                if (_cbStatus.Items[i]!.ToString() == f.Status) { _cbStatus.SelectedIndex = i; break; }
            _txtSzukaj.Text = f.Szukaj;
            _txtWartosc.Text = f.Wartosc;
            _txtObudowa.Text = f.Obudowa;
        }
        finally { _suppressFilter = false; }
    }

    private void ConfigureBackupTimer()
    {
        _backupTimer.Stop();
        if (!_settings.KopiaCzasowa) return;
        _backupTimer.Interval = Math.Clamp(_settings.KopiaCoMin, 1, 1440) * 60_000;
        _backupTimer.Start();
    }

    private void TimedBackup()
    {
        if (!_dirty) return;
        try
        {
            Paths.Backup(_db, _settings.BackupDir(_dataDir), _settings.KopiaDni);
            _dirty = false;
        }
        catch { /* spróbujemy przy następnym cyklu */ }
    }

    // ===================================================================== budowa UI

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip { Padding = new Padding(6, 2, 0, 2) };

        var plik = new ToolStripMenuItem("&Plik");
        plik.DropDownItems.Add(new ToolStripMenuItem("&Importuj z XML…", null, (_, _) => ImportXml(), Keys.Control | Keys.I));
        plik.DropDownItems.Add(new ToolStripMenuItem("&Eksportuj do XML…", null, (_, _) => ExportXml(), Keys.Control | Keys.E));
        plik.DropDownItems.Add(new ToolStripSeparator());
        plik.DropDownItems.Add(new ToolStripMenuItem("Zrób &kopię zapasową teraz", null, (_, _) => BackupNow()));
        plik.DropDownItems.Add(new ToolStripMenuItem("Otwórz &folder z danymi", null, (_, _) => OpenPath(_dataDir)));
        plik.DropDownItems.Add(new ToolStripSeparator());
        plik.DropDownItems.Add(new ToolStripMenuItem("&Zakończ", null, (_, _) => Close(), Keys.Alt | Keys.F4));

        var el = new ToolStripMenuItem("&Elementy");
        el.DropDownItems.Add(new ToolStripMenuItem("&Nowy element…", null, (_, _) => NewElement(), Keys.Control | Keys.N));
        el.DropDownItems.Add(new ToolStripMenuItem("&Edytuj…", null, (_, _) => EditSelected()) { ShortcutKeyDisplayString = "Enter" });
        el.DropDownItems.Add(new ToolStripMenuItem("&Duplikuj…", null, (_, _) => DuplicateSelected(), Keys.Control | Keys.D));
        el.DropDownItems.Add(new ToolStripMenuItem("&Usuń", null, (_, _) => DeleteSelected()) { ShortcutKeyDisplayString = "Del" });
        el.DropDownItems.Add(new ToolStripSeparator());
        el.DropDownItems.Add(new ToolStripMenuItem("Ilość &+1", null, (_, _) => ChangeQty(+1)) { ShortcutKeyDisplayString = "+" });
        el.DropDownItems.Add(new ToolStripMenuItem("Ilość &−1", null, (_, _) => ChangeQty(-1)) { ShortcutKeyDisplayString = "−" });
        el.DropDownItems.Add(new ToolStripSeparator());
        el.DropDownItems.Add(new ToolStripMenuItem("Otwórz &dokumentację", null, (_, _) => OpenDoc(), Keys.F4));

        var widok = new ToolStripMenuItem("&Widok");
        widok.DropDownItems.Add(_miColumns);
        _miShowHidden.Checked = _settings.PokazUkryte;
        _miShowHidden.CheckedChanged += (_, _) => { _settings.PokazUkryte = _miShowHidden.Checked; ApplyFilter(); };
        widok.DropDownItems.Add(_miShowHidden);
        widok.DropDownItems.Add(new ToolStripSeparator());
        widok.DropDownItems.Add(new ToolStripMenuItem("&Większa czcionka", null, (_, _) => ChangeFont(+1), Keys.Control | Keys.Oemplus));
        widok.DropDownItems.Add(new ToolStripMenuItem("&Mniejsza czcionka", null, (_, _) => ChangeFont(-1), Keys.Control | Keys.OemMinus));
        widok.DropDownItems.Add(new ToolStripMenuItem("&Wyczyść filtry", null, (_, _) => ClearFilters()) { ShortcutKeyDisplayString = "Esc" });

        var opcje = new ToolStripMenuItem("&Opcje");
        opcje.DropDownItems.Add(new ToolStripMenuItem("&Ustawienia…", null, (_, _) => ShowSettings(), Keys.Control | Keys.Oemcomma));
        var motyw = new ToolStripMenuItem("&Motyw");
        foreach (var (mode, label) in new[] { (ThemeMode.Systemowy, "Jak w &Windows"), (ThemeMode.Jasny, "&Jasny"), (ThemeMode.Ciemny, "&Ciemny") })
        {
            var mi = new ToolStripMenuItem(label) { Tag = mode };
            mi.Click += (_, _) => { _settings.Motyw = mode.ToString(); ApplyTheme(); };
            motyw.DropDownItems.Add(mi);
        }
        motyw.DropDownOpening += (_, _) =>
        {
            foreach (ToolStripMenuItem mi in motyw.DropDownItems) mi.Checked = (ThemeMode)mi.Tag! == Theme.Parse(_settings.Motyw);
        };
        opcje.DropDownItems.Add(motyw);

        var pomoc = new ToolStripMenuItem("Pomo&c");
        pomoc.DropDownItems.Add(new ToolStripMenuItem("&Pomoc i o programie", null, (_, _) => ShowHelp(), Keys.F1));

        menu.Items.AddRange(new ToolStripItem[] { plik, el, widok, opcje, pomoc, _lblStats });
        return menu;
    }

    private ToolStrip BuildToolbar()
    {
        var ts = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 3, 6, 3), CanOverflow = true };

        ToolStripButton Nav(string text, string tip, Action a)
        {
            var b = new ToolStripButton(text) { ToolTipText = tip, Font = new Font("Segoe UI Symbol", Font.Size + 1) };
            b.Click += (_, _) => a();
            return b;
        }

        ts.Items.Add(Nav("⏮", "Pierwszy", () => GoTo(0)));
        ts.Items.Add(Nav("◀", "Poprzedni", () => GoTo(CurrentIndex - 1)));
        ts.Items.Add(_txtPos);
        ts.Items.Add(_lblOf);
        ts.Items.Add(Nav("▶", "Następny", () => GoTo(CurrentIndex + 1)));
        ts.Items.Add(Nav("⏭", "Ostatni", () => GoTo(_view.Count - 1)));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(_cbKategoria);
        ts.Items.Add(_cbTyp);
        ts.Items.Add(_cbStatus);
        ts.Items.Add(_txtSzukaj);
        ts.Items.Add(_txtWartosc);
        ts.Items.Add(_txtObudowa);
        var clear = new ToolStripButton("Czyść") { ToolTipText = "Wyczyść wszystkie filtry (Esc)", Margin = new Padding(6, 1, 0, 2) };
        clear.Click += (_, _) => ClearFilters();
        ts.Items.Add(clear);
        ts.Items.Add(new ToolStripSeparator());
        var add = new ToolStripButton("＋ Nowy element") { ToolTipText = "Dodaj nowy element (Ctrl+N)" };
        add.Click += (_, _) => NewElement();
        ts.Items.Add(add);

        _txtSzukaj.TextBox.PlaceholderText = "szukaj wszędzie…";
        _txtWartosc.TextBox.PlaceholderText = "wartość";
        _txtObudowa.TextBox.PlaceholderText = "obudowa";
        _txtPos.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (int.TryParse(_txtPos.Text, out var n)) GoTo(n - 1);
        };

        foreach (var t in new[] { _txtSzukaj, _txtWartosc, _txtObudowa })
        {
            t.TextChanged += (_, _) => { if (!_suppressFilter) { _debounce.Stop(); _debounce.Start(); } };
            t.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter) { _grid.Focus(); e.SuppressKeyPress = true; }
            };
        }
        foreach (var c in new[] { _cbKategoria, _cbTyp, _cbStatus })
            c.SelectedIndexChanged += (_, _) => { if (!_suppressFilter) ApplyFilter(); };

        return ts;
    }

    private void BuildGrid()
    {
        var g = _grid;
        g.Dock = DockStyle.Fill;
        g.VirtualMode = true;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.AllowUserToOrderColumns = true;
        g.RowHeadersVisible = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = true;
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = SystemColors.Window;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        g.EnableHeadersVisualStyles = true;
        g.StandardTab = true;
        g.ShowCellToolTips = true;

        foreach (var c in _cols)
        {
            var st = _settings.Columns.GetValueOrDefault(c.Key);
            var col = new DataGridViewTextBoxColumn
            {
                Name = c.Key,
                HeaderText = c.Header,
                Width = st?.Width > 10 ? st.Width : c.Width,
                Visible = st?.Visible ?? c.DefaultVisible,
                SortMode = DataGridViewColumnSortMode.Programmatic,
                DefaultCellStyle = { Alignment = c.Align },
            };
            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            if (c.Key == "wartosc") col.DefaultCellStyle.Font = new Font(g.Font.FontFamily, g.Font.Size + 0.5f, FontStyle.Bold);
            g.Columns.Add(col);

            var mi = new ToolStripMenuItem(c.Header) { Checked = col.Visible, CheckOnClick = true, Tag = col };
            mi.CheckedChanged += (_, _) => col.Visible = mi.Checked;
            _miColumns.DropDownItems.Add(mi);
        }
        // kolejność kolumn zapamiętana przez użytkownika
        foreach (var c in _cols)
            if (_settings.Columns.TryGetValue(c.Key, out var st) && st.Order >= 0 && st.Order < g.Columns.Count)
                g.Columns[c.Key]!.DisplayIndex = st.Order;

        g.CellValueNeeded += Grid_CellValueNeeded;
        g.CellFormatting += Grid_CellFormatting;
        g.ColumnHeaderMouseClick += (_, e) => SortBy(_cols[e.ColumnIndex].Key, toggle: true);
        g.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_cols[e.ColumnIndex].Key == "dokumentacja" && !string.IsNullOrWhiteSpace(_view[e.RowIndex].Dokumentacja)) OpenDoc();
            else EditSelected();
        };
        g.SelectionChanged += (_, _) => UpdatePosition();
        g.KeyDown += Grid_KeyDown;
        g.CellMouseDown += (_, e) =>
        {
            // prawy klik zaznacza wiersz, jeśli nie był zaznaczony
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && !g.Rows[e.RowIndex].Selected)
            {
                g.ClearSelection();
                g.CurrentCell = g.Rows[e.RowIndex].Cells[FirstVisibleColumn()];
            }
        };

        var cm = new ContextMenuStrip();
        cm.Items.Add("Edytuj…", null, (_, _) => EditSelected());
        cm.Items.Add("Duplikuj…", null, (_, _) => DuplicateSelected());
        cm.Items.Add("Otwórz dokumentację", null, (_, _) => OpenDoc());
        cm.Items.Add("Kopiuj wartość", null, (_, _) => { if (Current is { } e) Clipboard.SetText(e.Wartosc.Length > 0 ? e.Wartosc : " "); });
        cm.Items.Add(new ToolStripSeparator());
        cm.Items.Add("Ilość +1", null, (_, _) => ChangeQty(+1));
        cm.Items.Add("Ilość −1", null, (_, _) => ChangeQty(-1));
        cm.Items.Add(new ToolStripSeparator());
        cm.Items.Add("Nowy element…", null, (_, _) => NewElement());
        cm.Items.Add("Usuń", null, (_, _) => DeleteSelected());
        g.ContextMenuStrip = cm;

        var hm = new ContextMenuStrip();
        hm.Opening += (_, _) =>
        {
            hm.Items.Clear();
            Theme.StyleContextMenu(hm);
            foreach (ToolStripMenuItem mi in _miColumns.DropDownItems)
            {
                var col = (DataGridViewColumn)mi.Tag!;
                var copy = new ToolStripMenuItem(mi.Text) { Checked = col.Visible, CheckOnClick = true };
                copy.CheckedChanged += (_, _) => mi.Checked = copy.Checked;
                copy.ForeColor = Theme.Fore;
                hm.Items.Add(copy);
            }
        };
        foreach (DataGridViewColumn col in g.Columns) col.HeaderCell.ContextMenuStrip = hm;

        _sortColumn = _settings.SortColumn;
        _sortDesc = _settings.SortDescending;
    }

    private int FirstVisibleColumn()
    {
        foreach (DataGridViewColumn c in _grid.Columns) if (c.Visible) return c.Index;
        _grid.Columns["wartosc"]!.Visible = true; // nie pozwalamy ukryć wszystkich kolumn
        return _grid.Columns["wartosc"]!.Index;
    }

    // ===================================================================== dane i filtrowanie

    private void ReloadAll()
    {
        _all = _db.LoadAll();
        RefreshFilterLists();
        ApplyFilter();
    }

    private void RefreshFilterLists()
    {
        _suppressFilter = true;
        try
        {
            FillCombo(_cbKategoria, AllKategorie, _all.Select(e => e.Kategoria));
            FillCombo(_cbTyp, AllTypy, _all.Select(e => e.Typ));

            var prev = _cbStatus.SelectedItem as StatusItem;
            _cbStatus.Items.Clear();
            _cbStatus.Items.Add(new StatusItem("— status —", StatusFilter.Wszystkie, ""));
            _cbStatus.Items.Add(new StatusItem("na stanie", StatusFilter.NaStanie, ""));
            _cbStatus.Items.Add(new StatusItem("brak (ilość 0)", StatusFilter.Brak, ""));
            _cbStatus.Items.Add(new StatusItem("poniżej minimum", StatusFilter.PonizejMinimum, ""));
            foreach (var s in Distinct(_all.Select(e => e.WlasnyStatus)))
                _cbStatus.Items.Add(new StatusItem("status: " + s, StatusFilter.WlasnyStatus, s));
            int idx = 0;
            if (prev != null)
                for (int i = 0; i < _cbStatus.Items.Count; i++)
                    if (_cbStatus.Items[i] is StatusItem si && si.Kind == prev.Kind && si.Value == prev.Value) { idx = i; break; }
            _cbStatus.SelectedIndex = idx;
        }
        finally { _suppressFilter = false; }
    }

    private static IEnumerable<string> Distinct(IEnumerable<string> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(PlCmp).OrderBy(v => v, PlCmp);

    private static void FillCombo(ToolStripComboBox cb, string allText, IEnumerable<string> values)
    {
        var prev = cb.SelectedIndex > 0 ? cb.SelectedItem as string : null;
        cb.BeginUpdate();
        cb.Items.Clear();
        cb.Items.Add(allText);
        foreach (var v in Distinct(values)) cb.Items.Add(v);
        int idx = prev == null ? 0 : cb.Items.IndexOf(prev);
        cb.SelectedIndex = idx < 0 ? 0 : idx;
        cb.EndUpdate();
    }

    private sealed record StatusItem(string Text, StatusFilter Kind, string Value)
    {
        public override string ToString() => Text;
    }

    private void ApplyFilter(long? selectId = null)
    {
        var keep = selectId ?? Current?.Id;

        _filter.Kategoria = _cbKategoria.SelectedIndex > 0 ? (string)_cbKategoria.SelectedItem! : "";
        _filter.Typ = _cbTyp.SelectedIndex > 0 ? (string)_cbTyp.SelectedItem! : "";
        var st = _cbStatus.SelectedItem as StatusItem;
        _filter.Status = st?.Kind ?? StatusFilter.Wszystkie;
        _filter.WlasnyStatus = st?.Value ?? "";
        _filter.Szukaj = _txtSzukaj.Text;
        _filter.Wartosc = _txtWartosc.Text;
        _filter.Obudowa = _txtObudowa.Text;
        _filter.PokazUkryte = _miShowHidden.Checked;

        _view = _filter.Apply(_all);
        SortView();

        _grid.SuspendLayout();
        _grid.RowCount = 0;           // szybkie wyczyszczenie
        _grid.RowCount = _view.Count; // siatka wirtualna: tylko liczba wierszy
        _grid.ResumeLayout();

        if (_view.Count > 0)
        {
            int i = keep is long id ? _view.FindIndex(e => e.Id == id) : -1;
            GoTo(i >= 0 ? i : 0);
        }
        UpdateStats();
        UpdatePosition();
        UpdateSortGlyph();
    }

    private void SortBy(string key, bool toggle)
    {
        if (key == "lp") { _sortColumn = ""; _sortDesc = false; }
        else if (toggle && _sortColumn == key) _sortDesc = !_sortDesc;
        else { _sortColumn = key; _sortDesc = false; }
        _settings.SortColumn = _sortColumn;
        _settings.SortDescending = _sortDesc;
        var keep = Current?.Id;
        _view = _filter.Apply(_all);
        SortView();
        _grid.Invalidate();
        if (keep is long id) GoTo(_view.FindIndex(e => e.Id == id));
        UpdateSortGlyph();
    }

    private void SortView()
    {
        var col = _cols.FirstOrDefault(c => c.Key == _sortColumn);
        if (col == null || col.Key == "lp") return; // kolejność dodania
        Comparison<Element> cmp = col.Numeric
            ? (a, b) => Comparer<decimal>.Default.Compare((decimal)col.Get(a)!, (decimal)col.Get(b)!)
            : (a, b) => PlCmp.Compare((string?)col.Get(a) ?? "", (string?)col.Get(b) ?? "");
        // sortowanie stabilne: przy równych wartościach zachowujemy kolejność id
        var keyed = _view.Select((e, i) => (e, i)).ToList();
        keyed.Sort((x, y) =>
        {
            int r = cmp(x.e, y.e);
            if (_sortDesc) r = -r;
            return r != 0 ? r : x.i.CompareTo(y.i);
        });
        _view = keyed.Select(k => k.e).ToList();
    }

    private void UpdateSortGlyph()
    {
        foreach (DataGridViewColumn c in _grid.Columns)
            c.HeaderCell.SortGlyphDirection = c.Name == _sortColumn
                ? (_sortDesc ? SortOrder.Descending : SortOrder.Ascending) : SortOrder.None;
    }

    private void UpdateStats()
    {
        decimal szt = 0;
        foreach (var e in _all) if (e.Jednostka == "szt") szt += e.Ilosc;
        string txt = $"W bazie: {_all.Count} elementów ({szt.ToString("0.##", Pl)} szt)";
        if (_view.Count != _all.Count) txt += $"   •   pokazano: {_view.Count}";
        _lblStats.Text = txt;
        _lblOf.Text = $"z {_view.Count}";
    }

    // ===================================================================== siatka

    private void Grid_CellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _view.Count) return;
        var col = _cols[e.ColumnIndex];
        if (col.Key == "lp") { e.Value = e.RowIndex + 1; return; }
        var v = col.Get(_view[e.RowIndex]);
        e.Value = v is decimal d ? d.ToString(col.Key == "cena" ? "0.00" : "0.###", Pl) : v;
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _view.Count) return;
        var el = _view[e.RowIndex];
        var key = _cols[e.ColumnIndex].Key;
        if (key == "dokumentacja") e.CellStyle!.ForeColor = Theme.Link;
        if (!el.Widoczny) e.CellStyle!.ForeColor = Theme.ForeDim;
        if (el.PonizejMinimum && key == "ilosc")
        {
            e.CellStyle!.BackColor = Theme.WarnBack;
            e.CellStyle.ForeColor = Theme.WarnFore;
        }
        else if (el.Ilosc <= 0 && key == "ilosc")
            e.CellStyle!.ForeColor = Theme.ForeDim;
    }

    private void Grid_KeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter: EditSelected(); e.Handled = e.SuppressKeyPress = true; break;
            case Keys.Delete: DeleteSelected(); e.Handled = true; break;
            case Keys.Insert: NewElement(); e.Handled = true; break;
            case Keys.Add or Keys.Oemplus when e.Modifiers == Keys.None: ChangeQty(+1); e.Handled = e.SuppressKeyPress = true; break;
            case Keys.Subtract or Keys.OemMinus when e.Modifiers == Keys.None: ChangeQty(-1); e.Handled = e.SuppressKeyPress = true; break;
        }
    }

    private int CurrentIndex => _grid.CurrentCell?.RowIndex ?? -1;

    private Element? Current => CurrentIndex >= 0 && CurrentIndex < _view.Count ? _view[CurrentIndex] : null;

    private List<Element> Selected()
    {
        var rows = _grid.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Index)
            .Where(i => i >= 0 && i < _view.Count).OrderBy(i => i).Select(i => _view[i]).ToList();
        if (rows.Count == 0 && Current is { } c) rows.Add(c);
        return rows;
    }

    private void GoTo(int index)
    {
        if (_view.Count == 0) return;
        index = Math.Clamp(index, 0, _view.Count - 1);
        _grid.ClearSelection();
        _grid.CurrentCell = _grid.Rows[index].Cells[FirstVisibleColumn()];
        _grid.Rows[index].Selected = true;
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (!_txtPos.Focused) _txtPos.Text = _view.Count == 0 ? "0" : (CurrentIndex + 1).ToString();
    }

    // ===================================================================== akcje

    private void NewElement(Element? template = null)
    {
        using var f = new ElementForm(_all, template, isEdit: false);
        long? last = null;
        f.ElementSaved += el =>
        {
            _db.Insert(el);
            _all.Add(el);
            last = el.Id;
        };
        f.ShowDialog(this);
        if (last != null) AfterDataChange(last);
    }

    private void EditSelected()
    {
        if (Current is not { } el) return;
        using var f = new ElementForm(_all, el, isEdit: true);
        f.ElementSaved += edited =>
        {
            var tmp = el.Clone();
            tmp.CopyFrom(edited);
            _db.Update(tmp);      // najpierw baza – przy błędzie nic się nie zmienia
            el.CopyFrom(edited);
        };
        if (f.ShowDialog(this) == DialogResult.OK) AfterDataChange(el.Id);
    }

    private void DuplicateSelected()
    {
        if (Current is { } el) NewElement(el);
    }

    private void DeleteSelected()
    {
        var sel = Selected();
        if (sel.Count == 0) return;
        string what = sel.Count == 1
            ? $"element „{sel[0].Nazwa} {sel[0].Wartosc}”".Replace("  ", " ")
            : $"{sel.Count} zaznaczonych elementów";
        if (MessageBox.Show(this, $"Usunąć {what}?", "Usuwanie", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        int idx = CurrentIndex;
        _db.Delete(sel.Select(e => e.Id));
        var ids = sel.Select(e => e.Id).ToHashSet();
        _all.RemoveAll(e => ids.Contains(e.Id));
        AfterDataChange(null);
        GoTo(idx);
    }

    private void ChangeQty(int delta)
    {
        var sel = Selected();
        foreach (var e in sel)
        {
            var n = Math.Max(0, e.Ilosc + delta);
            if (n == e.Ilosc) continue;
            var tmp = e.Clone();
            tmp.Ilosc = n;
            _db.Update(tmp);
            e.Ilosc = n;
        }
        _dirty = true;
        _grid.Invalidate();
        UpdateStats();
    }

    private void AfterDataChange(long? selectId)
    {
        _dirty = true;
        RefreshFilterLists();
        ApplyFilter(selectId);
    }

    private void OpenDoc()
    {
        var link = Current?.Dokumentacja?.Trim();
        if (string.IsNullOrEmpty(link)) return;
        if (!link.Contains("://") && !File.Exists(link)) link = "http://" + link;
        OpenPath(link);
    }

    private void OpenPath(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, "Nie udało się otworzyć:\n" + path + "\n\n" + ex.Message, Text); }
    }

    private void ClearFilters()
    {
        _suppressFilter = true;
        _txtSzukaj.Text = _txtWartosc.Text = _txtObudowa.Text = "";
        if (_cbKategoria.Items.Count > 0) _cbKategoria.SelectedIndex = 0;
        if (_cbTyp.Items.Count > 0) _cbTyp.SelectedIndex = 0;
        if (_cbStatus.Items.Count > 0) _cbStatus.SelectedIndex = 0;
        _suppressFilter = false;
        _debounce.Stop();
        ApplyFilter();
    }

    private void ChangeFont(int delta)
    {
        _settings.FontSize = Math.Clamp(_settings.FontSize + delta, 7f, 20f);
        Font = new Font(Font.FontFamily, _settings.FontSize);
        var wcol = _grid.Columns["wartosc"]!;
        wcol.DefaultCellStyle.Font = new Font(Font.FontFamily, _settings.FontSize + 0.5f, FontStyle.Bold);
        _grid.RowTemplate.Height = (int)(Font.Height * 1.5);
        ApplyFilter(); // odtworzenie wierszy z nową wysokością
    }

    private void BackupNow()
    {
        try
        {
            var file = Paths.Backup(_db, _settings.BackupDir(_dataDir), _settings.KopiaDni);
            MessageBox.Show(this, "Kopia zapisana:\n" + file, "Kopia zapasowa", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, "Nie udało się zrobić kopii:\n" + ex.Message, "Kopia zapasowa"); }
    }

    // ===================================================================== XML

    private void ImportXml()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Importuj elementy z pliku XML",
            Filter = "Pliki XML (*.xml)|*.xml|Wszystkie pliki (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        XmlFormat.ImportResult res;
        try
        {
            Cursor = Cursors.WaitCursor;
            res = XmlFormat.Import(dlg.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się odczytać pliku:\n\n" + ex.Message, "Import XML", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        finally { Cursor = Cursors.Default; }

        if (res.Elements.Count == 0)
        {
            MessageBox.Show(this, "W pliku nie znaleziono żadnych elementów (znaczników <ELEMENT>).", "Import XML",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool replace = true;
        if (_all.Count > 0)
        {
            var btnReplace = new TaskDialogButton("Zastąp całą bazę");
            var btnAppend = new TaskDialogButton("Dopisz do bazy");
            var page = new TaskDialogPage
            {
                Caption = "Import XML",
                Heading = $"W pliku jest {res.Elements.Count} elementów.",
                Text = $"W bazie jest już {_all.Count} elementów. Co zrobić?\n\n" +
                       "• Zastąp – baza będzie zawierać tylko elementy z pliku (numery ID_BAZY zostaną zachowane).\n" +
                       "• Dopisz – elementy z pliku zostaną dodane jako nowe.\n\n" +
                       "Przed importem zostanie zrobiona kopia zapasowa bazy.",
                Icon = TaskDialogIcon.Information,
                Buttons = { btnReplace, btnAppend, TaskDialogButton.Cancel },
                DefaultButton = btnAppend,
            };
            var r = TaskDialog.ShowDialog(this, page);
            if (r == btnReplace) replace = true;
            else if (r == btnAppend) replace = false;
            else return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            try { Paths.Backup(_db, _settings.BackupDir(_dataDir), _settings.KopiaDni); } catch { }
            _db.InsertMany(res.Elements, replace);
            _dirty = true;
            ReloadAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Import nie powiódł się, baza nie została zmieniona:\n\n" + ex.Message, "Import XML",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        finally { Cursor = Cursors.Default; }

        var msg = $"Zaimportowano {res.Elements.Count} elementów" + (replace ? " (baza zastąpiona)." : " (dopisane).");
        if (res.UnknownTags.Count > 0)
            msg += "\n\nPominięto nieznane pola: " + string.Join(", ", res.UnknownTags.Select(k => $"{k.Key} ({k.Value}×)"));
        if (res.Warnings.Count > 0)
            msg += "\n\nUwagi:\n" + string.Join("\n", res.Warnings.Take(15)) + (res.Warnings.Count > 15 ? $"\n… i {res.Warnings.Count - 15} więcej" : "");
        MessageBox.Show(this, msg, "Import XML", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ExportXml()
    {
        IEnumerable<Element> items = _all;
        if (_view.Count != _all.Count)
        {
            var btnAll = new TaskDialogButton($"Wszystkie ({_all.Count})");
            var btnView = new TaskDialogButton($"Tylko pokazane ({_view.Count})");
            var page = new TaskDialogPage
            {
                Caption = "Eksport XML",
                Heading = "Które elementy wyeksportować?",
                Text = "Aktywne są filtry, więc w tabeli widać tylko część bazy.",
                Icon = TaskDialogIcon.Information,
                Buttons = { btnAll, btnView, TaskDialogButton.Cancel },
                DefaultButton = btnAll,
            };
            var r = TaskDialog.ShowDialog(this, page);
            if (r == btnView) items = _view;
            else if (r != btnAll) return;
        }

        var now = DateTime.Now;
        string fileName = ExportFileName(now);
        string dir = _settings.ExportDir();
        string target;
        if (_settings.PytajGdzieEksportowac || !Directory.Exists(dir))
        {
            using var dlg = new SaveFileDialog
            {
                Title = "Eksportuj elementy do pliku XML",
                Filter = "Pliki XML (*.xml)|*.xml",
                FileName = fileName,
                InitialDirectory = Directory.Exists(dir) ? dir : "",
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            target = dlg.FileName;
        }
        else target = Path.Combine(dir, fileName);

        try
        {
            var list = items.OrderBy(e => e.Id).ToList();
            XmlFormat.Export(target, list, now);
            var r = MessageBox.Show(this, $"Zapisano {list.Count} elementów do pliku:\n{target}\n\nOtworzyć folder?", "Eksport XML",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes) OpenPath(Path.GetDirectoryName(target)!);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się zapisać pliku:\n\n" + ex.Message, "Eksport XML", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Nazwa pliku z datą i godziną, jak w plikach BazaElementow_*.xml.</summary>
    private static string ExportFileName(DateTime t) => $"BazaElementow_{t:dd.MM.yyyy_HH_mm_ss}.xml";

    private void AutoExportOnClose()
    {
        if (!_settings.EksportPrzyZamknieciu || _all.Count == 0) return;
        try
        {
            var dir = _settings.ExportDir();
            Directory.CreateDirectory(dir);
            var now = DateTime.Now;
            XmlFormat.Export(Path.Combine(dir, ExportFileName(now)), _all.OrderBy(e => e.Id), now);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Automatyczny eksport XML przy zamykaniu nie powiódł się:\n\n" + ex.Message, "Eksport XML",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ApplyTheme()
    {
        Theme.SetMode(Theme.Parse(_settings.Motyw));
        Theme.Apply(this);
        Theme.StyleContextMenu(_grid.ContextMenuStrip);
        _grid.Invalidate();
    }

    private void ShowSettings()
    {
        var cols = _grid.Columns.Cast<DataGridViewColumn>().OrderBy(c => c.DisplayIndex)
            .Select(c => new SettingsForm.ColumnOption { Key = c.Name, Header = c.HeaderText, Visible = c.Visible }).ToList();
        using var f = new SettingsForm(_settings, _dataDir, cols);
        if (f.ShowDialog(this) != DialogResult.OK) return;

        foreach (ToolStripMenuItem mi in _miColumns.DropDownItems)
        {
            var col = (DataGridViewColumn)mi.Tag!;
            mi.Checked = cols.First(c => c.Key == col.Name).Visible;
        }
        FirstVisibleColumn();
        _settings.Save(_dataDir);
        ApplyTheme();
        ConfigureBackupTimer();

        if (f.NewDataDir != null) ChangeDataDir(f.NewDataDir);
    }

    /// <summary>Przeniesienie katalogu domowego: kopiuje bazę i ustawienia, potem restart programu.</summary>
    private void ChangeDataDir(string newDir)
    {
        string target = newDir.Length == 0 ? Paths.DefaultDataDir() : newDir;
        if (string.Equals(Path.GetFullPath(target).TrimEnd('\\'), Path.GetFullPath(_dataDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            Paths.SetDataDir(newDir);
            return;
        }
        string targetDb = Path.Combine(target, Paths.DbFileName);
        bool copy = true;
        if (File.Exists(targetDb))
        {
            var useExisting = new TaskDialogButton("Użyj bazy z tego katalogu");
            var overwrite = new TaskDialogButton("Zastąp ją obecną bazą");
            var page = new TaskDialogPage
            {
                Caption = "Katalog domowy",
                Heading = "W wybranym katalogu jest już baza.",
                Text = target,
                Icon = TaskDialogIcon.Warning,
                Buttons = { useExisting, overwrite, TaskDialogButton.Cancel },
                DefaultButton = useExisting,
            };
            var r = TaskDialog.ShowDialog(this, page);
            if (r == useExisting) copy = false;
            else if (r != overwrite) return;
        }
        try
        {
            Directory.CreateDirectory(target);
            if (copy)
            {
                if (File.Exists(targetDb))
                    using (var old = new Database(targetDb))
                        Paths.Backup(old, Path.Combine(target, "Kopie"), _settings.KopiaDni); // zabezpieczenie nadpisywanej bazy
                _db.BackupTo(targetDb);
                _settings.Save(target);
            }
            Paths.SetDataDir(newDir);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się przenieść danych:\n\n" + ex.Message, "Katalog domowy", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        MessageBox.Show(this, "Katalog domowy zmieniony na:\n" + target + "\n\nProgram uruchomi się ponownie.", "Katalog domowy",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        RestartRequested = true;
        Close();
    }

    private void ShowHelp()
    {
        using var f = new HelpForm(_dataDir);
        f.ShowDialog(this);
    }

    // ===================================================================== okno

    private void RestoreWindow()
    {
        var s = _settings;
        var rect = new Rectangle(s.X, s.Y, Math.Max(600, s.Width), Math.Max(400, s.Height));
        bool onScreen = s.PamietajOkno && s.X != -1 && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(rect));
        if (onScreen) Bounds = rect;
        else
        {
            var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
            Size = new Size(Math.Min(rect.Width, wa.Width), Math.Min(rect.Height, wa.Height));
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
        }
        if (s.PamietajOkno && s.Maximized) WindowState = FormWindowState.Maximized;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { ClearFilters(); _grid.Focus(); return true; }
        if (keyData == (Keys.Control | Keys.F)) { _txtSzukaj.Focus(); _txtSzukaj.SelectAll(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _grid.Focus();
        if (_all.Count == 0)
        {
            var r = MessageBox.Show(this,
                "Baza jest pusta.\n\nCzy chcesz teraz zaimportować elementy z pliku XML (np. BazaElementow_*.xml)?",
                "Szufladka", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r == DialogResult.Yes) ImportXml();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        AutoExportOnClose();
        var s = _settings;
        s.Maximized = WindowState == FormWindowState.Maximized;
        var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        (s.X, s.Y, s.Width, s.Height) = (b.X, b.Y, b.Width, b.Height);
        var st = _cbStatus.SelectedItem?.ToString() ?? "";
        s.Filtry = new FilterState
        {
            Kategoria = _cbKategoria.SelectedIndex > 0 ? _cbKategoria.SelectedItem!.ToString()! : "",
            Typ = _cbTyp.SelectedIndex > 0 ? _cbTyp.SelectedItem!.ToString()! : "",
            Status = _cbStatus.SelectedIndex > 0 ? st : "",
            Szukaj = _txtSzukaj.Text, Wartosc = _txtWartosc.Text, Obudowa = _txtObudowa.Text,
        };
        if (_dirty && _settings.KopiaCzasowa) TimedBackup();
        s.Columns.Clear();
        foreach (DataGridViewColumn c in _grid.Columns)
            s.Columns[c.Name] = new ColumnState { Visible = c.Visible, Width = c.Width, Order = c.DisplayIndex };
        base.OnFormClosing(e);
    }

    /// <summary>DataGridView z podwójnym buforowaniem – bez migotania przy przewijaniu.</summary>
    private sealed class BufferedGrid : DataGridView
    {
        public BufferedGrid() { DoubleBuffered = true; }
    }
}
