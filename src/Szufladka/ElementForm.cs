using System.Globalization;
using Szufladka.Core;

namespace Szufladka;

/// <summary>Okno „Nowy element” / „Edycja elementu”.</summary>
public sealed class ElementForm : Form
{
    private static readonly CultureInfo Pl = CultureInfo.GetCultureInfo("pl-PL");
    private static readonly StringComparer PlCmp = StringComparer.Create(Pl, CompareOptions.IgnoreCase);

    private readonly bool _isEdit;

    private readonly ComboBox _nazwa = Combo();
    private readonly ComboBox _wartosc = Combo();
    private readonly ComboBox _obudowa = Combo();
    private readonly ComboBox _typ = Combo();
    private readonly ComboBox _kategoria = Combo();
    private readonly ComboBox _jednostka = Combo(140);
    private readonly TextBox _ilosc = new() { Width = 140, TextAlign = HorizontalAlignment.Right };
    private readonly Label _iloscJedn = new() { AutoSize = true, Anchor = AnchorStyles.Left, Text = "szt" };
    private readonly TextBox _cena = new() { Width = 140, TextAlign = HorizontalAlignment.Right };
    private readonly ComboBox _lokalizacja = Combo();
    private readonly TextBox _dokumentacja = new() { Dock = DockStyle.Fill };
    private readonly TextBox _stanMin = new() { Width = 140, TextAlign = HorizontalAlignment.Right };
    private readonly CheckBox _widoczny = new() { Checked = true, AutoSize = true, Text = "" };
    private readonly ComboBox _status = Combo();
    private readonly ComboBox _zamiennik = Combo();
    private readonly TextBox _komentarz = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = true };

    private readonly Button _btnAddClose = new() { AutoSize = true, Padding = new Padding(8, 2, 8, 2) };
    private readonly Button _btnAdd = new() { AutoSize = true, Padding = new Padding(8, 2, 8, 2) };
    private readonly Label _info = new() { AutoSize = true, ForeColor = Color.SeaGreen, Anchor = AnchorStyles.None, Tag = "ok" };

    /// <summary>Wywoływane przy każdym zapisie (dodaniu lub edycji).</summary>
    public event Action<Element>? ElementSaved;

    private static ComboBox Combo(int width = 0)
    {
        var c = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
            IntegralHeight = false,
            MaxDropDownItems = 20,
        };
        if (width > 0) c.Width = width; else c.Dock = DockStyle.Fill;
        return c;
    }

    public ElementForm(IReadOnlyList<Element> all, Element? source, bool isEdit)
    {
        _isEdit = isEdit;
        Text = isEdit ? "Edycja elementu" : "Nowy element";
        Icon = Program.AppIcon();
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9f);
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        Size = new Size(900, 470);
        MinimumSize = new Size(760, 440);

        Fill(_nazwa, all.Select(e => e.Nazwa));
        Fill(_wartosc, all.Select(e => e.Wartosc));
        Fill(_obudowa, all.Select(e => e.Obudowa));
        Fill(_typ, all.Select(e => e.Typ));
        Fill(_kategoria, all.Select(e => e.Kategoria));
        Fill(_jednostka, new[] { "szt", "m", "cm", "kg", "g", "op.", "kpl.", "rolka", "arkusz" }.Concat(all.Select(e => e.Jednostka)));
        Fill(_lokalizacja, all.Select(e => e.Lokalizacja));
        Fill(_status, new[] { "Zamówione", "Do zamówienia", "Uszkodzone", "Rezerwacja" }.Concat(all.Select(e => e.WlasnyStatus)));
        Fill(_zamiennik, all.Select(e => e.Zamiennik).Concat(all.Select(e => e.Wartosc)));

        BuildLayout();

        var src = source ?? new Element();
        _nazwa.Text = src.Nazwa;
        _wartosc.Text = src.Wartosc;
        _obudowa.Text = src.Obudowa;
        _typ.Text = src.Typ;
        _kategoria.Text = src.Kategoria;
        _jednostka.Text = string.IsNullOrEmpty(src.Jednostka) ? "szt" : src.Jednostka;
        _ilosc.Text = src.Ilosc.ToString("0.###", Pl);
        _cena.Text = src.Cena.ToString("0.00", Pl);
        _lokalizacja.Text = src.Lokalizacja;
        _dokumentacja.Text = src.Dokumentacja;
        _stanMin.Text = src.StanMinimalny.ToString("0.###", Pl);
        _widoczny.Checked = src.Widoczny;
        _status.Text = src.WlasnyStatus;
        _zamiennik.Text = src.Zamiennik;
        _komentarz.Text = src.Komentarz;
        _iloscJedn.Text = _jednostka.Text;

        _jednostka.TextChanged += (_, _) => _iloscJedn.Text = _jednostka.Text;
        _nazwa.TextChanged += (_, _) => UpdateButtons();
        _wartosc.TextChanged += (_, _) => UpdateButtons();
        UpdateButtons();
        Theme.Apply(this);
    }

    private static void Fill(ComboBox c, IEnumerable<string> values)
    {
        c.BeginUpdate();
        foreach (var v in values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(PlCmp).OrderBy(v => v, PlCmp))
            c.Items.Add(v);
        c.EndUpdate();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(12, 12, 12, 8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // lewa kolumna
        var left = Grid();
        AddRow(left, "Element", _nazwa);
        AddRow(left, "Wartość", _wartosc);
        AddRow(left, "Obudowa", _obudowa);
        AddRow(left, "Typ", _typ);
        AddRow(left, "Kategoria", _kategoria);
        AddRow(left, "Jednostka", _jednostka);
        AddRow(left, "Ilość", Flow(_ilosc, _iloscJedn));
        AddRow(left, "Cena", _cena);
        AddRow(left, "Lokalizacja", _lokalizacja);
        var openDoc = new Button { Text = "…", Width = 32, Height = _dokumentacja.Height + 2, Margin = new Padding(3, 0, 0, 0) };
        openDoc.Click += (_, _) => OpenDocLink();
        new ToolTip().SetToolTip(openDoc, "Otwórz link");
        var docPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, AutoSize = true, Margin = Padding.Empty };
        docPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        docPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        docPanel.Controls.Add(_dokumentacja, 0, 0);
        docPanel.Controls.Add(openDoc, 1, 0);
        AddRow(left, "Dokumentacja (link)", docPanel);
        AddRow(left, "Stan minimalny", _stanMin);
        AddRow(left, "Widoczny", _widoczny);

        // prawa kolumna
        var right = Grid();
        AddRow(right, "Własny status", _status);
        AddRow(right, "Zamiennik", _zamiennik);
        var lblKom = new Label { Text = "Komentarz", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 10, 3, 3) };
        right.Controls.Add(lblKom);
        right.SetColumnSpan(lblKom, 2);
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(_komentarz);
        right.SetColumnSpan(_komentarz, 2);
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.Padding = new Padding(16, 0, 0, 0);

        root.Controls.Add(left, 0, 0);
        root.Controls.Add(right, 1, 0);

        // przyciski
        var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        if (_isEdit)
        {
            _btnAddClose.Text = "Anuluj";
            _btnAddClose.DialogResult = DialogResult.Cancel;
            _btnAdd.Text = "Zapisz zmiany";
            _btnAdd.Click += (_, _) => { if (Save()) { DialogResult = DialogResult.OK; Close(); } };
            AcceptButton = _btnAdd;
        }
        else
        {
            _btnAddClose.Text = "Dodaj element i zamknij okno";
            _btnAddClose.Click += (_, _) => { if (Save()) { DialogResult = DialogResult.OK; Close(); } };
            _btnAdd.Text = "Dodaj element";
            _btnAdd.Click += (_, _) => { if (Save()) AfterAdd(); };
        }
        buttons.Controls.Add(_btnAddClose, 0, 0);
        buttons.Controls.Add(_info, 1, 0);
        buttons.Controls.Add(_btnAdd, 2, 0);
        root.Controls.Add(buttons, 0, 1);
        root.SetColumnSpan(buttons, 2);

        Controls.Add(root);
    }

    private static TableLayoutPanel Grid()
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Margin = Padding.Empty };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return t;
    }

    private void AddRow(TableLayoutPanel t, string label, Control c)
    {
        var l = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 6, 12, 6) };
        c.Margin = new Padding(3, 3, 3, 3);
        if (c.Dock == DockStyle.None && c is not CheckBox && c is not FlowLayoutPanel) c.Anchor = AnchorStyles.Left;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(l);
        t.Controls.Add(c);
    }

    private static FlowLayoutPanel Flow(params Control[] cs)
    {
        var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Anchor = AnchorStyles.Left };
        foreach (var c in cs) { c.Margin = new Padding(0, 0, 8, 0); f.Controls.Add(c); }
        return f;
    }

    private void UpdateButtons()
    {
        bool ok = _nazwa.Text.Trim().Length > 0 || _wartosc.Text.Trim().Length > 0;
        _btnAdd.Enabled = ok;
        if (!_isEdit) _btnAddClose.Enabled = ok;
    }

    private bool ReadNumber(TextBox tb, string name, out decimal value)
    {
        if (Num.TryParse(tb.Text, out value) && value >= 0) return true;
        MessageBox.Show(this, $"Pole „{name}” musi być liczbą nieujemną.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        tb.Focus();
        tb.SelectAll();
        return false;
    }

    private bool Save()
    {
        if (!ReadNumber(_ilosc, "Ilość", out var ilosc)) return false;
        if (!ReadNumber(_cena, "Cena", out var cena)) return false;
        if (!ReadNumber(_stanMin, "Stan minimalny", out var stan)) return false;

        var e = new Element
        {
            Nazwa = _nazwa.Text.Trim(),
            Wartosc = _wartosc.Text.Trim(),
            Obudowa = _obudowa.Text.Trim(),
            Typ = _typ.Text.Trim(),
            Kategoria = _kategoria.Text.Trim(),
            Jednostka = _jednostka.Text.Trim(),
            Ilosc = ilosc,
            Cena = cena,
            StanMinimalny = stan,
            Lokalizacja = _lokalizacja.Text.Trim(),
            Dokumentacja = _dokumentacja.Text.Trim(),
            Komentarz = _komentarz.Text.Trim(),
            WlasnyStatus = _status.Text.Trim(),
            Zamiennik = _zamiennik.Text.Trim(),
            Widoczny = _widoczny.Checked,
        };
        try
        {
            ElementSaved?.Invoke(e);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nie udało się zapisać elementu:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        // nowe wartości od razu trafiają do podpowiedzi
        foreach (var (c, v) in new[] { (_nazwa, e.Nazwa), (_wartosc, e.Wartosc), (_obudowa, e.Obudowa), (_typ, e.Typ),
                     (_kategoria, e.Kategoria), (_lokalizacja, e.Lokalizacja), (_status, e.WlasnyStatus) })
            if (v.Length > 0 && !c.Items.Cast<string>().Contains(v, PlCmp)) c.Items.Add(v);
        return true;
    }

    /// <summary>Po „Dodaj element” okno zostaje otwarte z tymi samymi danymi,
    /// żeby łatwo dodać serię podobnych elementów – czyścimy tylko wartość.</summary>
    private void AfterAdd()
    {
        _info.Text = $"Dodano: {_nazwa.Text} {_wartosc.Text}".Trim();
        _wartosc.Text = "";
        _wartosc.Focus();
    }

    private void OpenDocLink()
    {
        var link = _dokumentacja.Text.Trim();
        if (link.Length == 0) return;
        if (!link.Contains("://") && !File.Exists(link)) link = "http://" + link;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            // Esc najpierw zamyka rozwiniętą listę, dopiero potem okno
            if (ActiveControl is ComboBox { DroppedDown: true } cb) { cb.DroppedDown = false; return true; }
            DialogResult = DialogResult.Cancel;
            Close();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        (_isEdit ? (Control)_wartosc : _nazwa).Focus();
    }
}
