using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Szufladka;

public enum ThemeMode { Systemowy, Jasny, Ciemny }

/// <summary>Jasny i ciemny motyw dla wszystkich okien programu.</summary>
public static class Theme
{
    public static bool Dark { get; private set; }

    // --- paleta ---
    public static Color Back => Dark ? Color.FromArgb(30, 30, 30) : SystemColors.Window;
    public static Color Panel => Dark ? Color.FromArgb(37, 37, 38) : SystemColors.Control;
    public static Color Input => Dark ? Color.FromArgb(45, 45, 48) : SystemColors.Window;
    public static Color Border => Dark ? Color.FromArgb(70, 70, 76) : SystemColors.ControlDark;
    public static Color Fore => Dark ? Color.FromArgb(230, 230, 230) : SystemColors.ControlText;
    public static Color ForeDim => Dark ? Color.FromArgb(140, 140, 140) : Color.Gray;
    public static Color AltRow => Dark ? Color.FromArgb(38, 38, 41) : Color.FromArgb(247, 249, 252);
    public static Color Selection => Dark ? Color.FromArgb(9, 71, 113) : Color.FromArgb(204, 228, 247);
    public static Color SelectionFore => Dark ? Color.White : Color.Black;
    public static Color Header => Dark ? Color.FromArgb(45, 45, 48) : SystemColors.Control;
    public static Color Link => Dark ? Color.FromArgb(86, 182, 255) : Color.FromArgb(0, 90, 180);
    public static Color WarnBack => Dark ? Color.FromArgb(110, 30, 30) : Color.FromArgb(255, 214, 214);
    public static Color WarnFore => Dark ? Color.FromArgb(255, 200, 200) : Color.DarkRed;
    public static Color Ok => Dark ? Color.FromArgb(110, 210, 140) : Color.SeaGreen;

    public static void SetMode(ThemeMode mode)
    {
        Dark = mode switch
        {
            ThemeMode.Ciemny => true,
            ThemeMode.Jasny => false,
            _ => WindowsUsesDarkApps(),
        };
    }

    public static ThemeMode Parse(string? s) => Enum.TryParse<ThemeMode>(s, true, out var m) ? m : ThemeMode.Systemowy;

    private static bool WindowsUsesDarkApps()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    /// <summary>Koloruje okno i wszystkie jego kontrolki według bieżącego motywu.</summary>
    public static void Apply(Form f)
    {
        f.BackColor = Panel;
        f.ForeColor = Fore;
        ApplyTitleBar(f);
        foreach (Control c in f.Controls) ApplyTo(c);
    }

    public static void ApplyTo(Control c)
    {
        switch (c)
        {
            case DataGridView g: StyleGrid(g); break;
            case ToolStrip ts: StyleToolStrip(ts); break;
            case TextBoxBase t:
                t.BackColor = t.ReadOnly && t is RichTextBox ? Back : Input;
                t.ForeColor = Fore;
                if (t is TextBox tb) tb.BorderStyle = Dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                DarkScrollbars(t);
                break;
            case ComboBox cb:
                cb.BackColor = Input;
                cb.ForeColor = Fore;
                cb.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                break;
            case NumericUpDown n:
                n.BackColor = Input;
                n.ForeColor = Fore;
                n.BorderStyle = Dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;
            case Button b:
                b.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                b.BackColor = Dark ? Color.FromArgb(55, 55, 60) : SystemColors.Control;
                b.ForeColor = Fore;
                b.UseVisualStyleBackColor = !Dark;
                b.FlatAppearance.BorderColor = Border;
                break;
            case CheckBox or Label or RadioButton or GroupBox:
                if (c is Label l && l.Tag as string == "ok") l.ForeColor = Ok;
                else if (c is Label d && d.Tag as string == "dim") d.ForeColor = ForeDim;
                else c.ForeColor = Fore;
                c.BackColor = Color.Transparent;
                break;
            default:
                c.BackColor = c is Panel { Tag: "window" } ? Back : Panel;
                c.ForeColor = Fore;
                break;
        }
        if (c is not DataGridView && c is not ToolStrip)
            foreach (Control child in c.Controls) ApplyTo(child);
    }

    public static void StyleGrid(DataGridView g)
    {
        g.BackgroundColor = Back;
        g.GridColor = Dark ? Color.FromArgb(55, 55, 58) : SystemColors.ControlLight;
        g.DefaultCellStyle.BackColor = Back;
        g.DefaultCellStyle.ForeColor = Fore;
        g.DefaultCellStyle.SelectionBackColor = Selection;
        g.DefaultCellStyle.SelectionForeColor = SelectionFore;
        g.AlternatingRowsDefaultCellStyle.BackColor = AltRow;
        // nagłówki da się pokolorować tylko bez stylu systemowego
        g.EnableHeadersVisualStyles = !Dark;
        g.ColumnHeadersDefaultCellStyle.BackColor = Header;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Fore;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Header;
        g.ColumnHeadersBorderStyle = Dark ? DataGridViewHeaderBorderStyle.Single : DataGridViewHeaderBorderStyle.Raised;
        DarkScrollbars(g);
        foreach (Control child in g.Controls) DarkScrollbars(child);
        g.Invalidate();
    }

    public static void StyleToolStrip(ToolStrip ts)
    {
        ts.Renderer = Dark ? new DarkRenderer() : new ToolStripProfessionalRenderer();
        ts.BackColor = Dark ? Panel : SystemColors.Control;
        ts.ForeColor = Fore;
        foreach (ToolStripItem item in ts.Items) StyleItem(item);
    }

    private static void StyleItem(ToolStripItem item)
    {
        item.ForeColor = Fore;
        switch (item)
        {
            case ToolStripComboBox cb:
                cb.ComboBox.BackColor = Input;
                cb.ComboBox.ForeColor = Fore;
                cb.ComboBox.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.System;
                break;
            case ToolStripTextBox tb:
                tb.TextBox.BackColor = Input;
                tb.TextBox.ForeColor = Fore;
                tb.BorderStyle = Dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;
            case ToolStripDropDownItem dd:
                dd.DropDown.BackColor = Panel;
                dd.DropDown.ForeColor = Fore;
                if (dd.DropDown is ToolStripDropDownMenu m) m.Renderer = Dark ? new DarkRenderer() : new ToolStripProfessionalRenderer();
                foreach (ToolStripItem sub in dd.DropDownItems) StyleItem(sub);
                break;
        }
    }

    public static void StyleContextMenu(ContextMenuStrip? cm)
    {
        if (cm == null) return;
        cm.Renderer = Dark ? new DarkRenderer() : new ToolStripProfessionalRenderer();
        cm.BackColor = Panel;
        cm.ForeColor = Fore;
        foreach (ToolStripItem i in cm.Items) StyleItem(i);
    }

    // --- natywne elementy Windows: ciemny pasek tytułu i paski przewijania ---

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);

    private static void ApplyTitleBar(Form f)
    {
        void Set()
        {
            try
            {
                int v = Dark ? 1 : 0;
                if (DwmSetWindowAttribute(f.Handle, 20, ref v, sizeof(int)) != 0) // Windows 10 20H1+ / 11
                    DwmSetWindowAttribute(f.Handle, 19, ref v, sizeof(int));     // starsze Windows 10
            }
            catch { }
        }
        if (f.IsHandleCreated) Set(); else f.HandleCreated += (_, _) => Set();
    }

    private static void DarkScrollbars(Control c)
    {
        void Set()
        {
            try { SetWindowTheme(c.Handle, Dark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
        }
        if (c.IsHandleCreated) Set(); else c.HandleCreated += (_, _) => Set();
    }

    // --- renderer menu i paska narzędzi ---

    private sealed class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Fore : ForeDim;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Fore;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            using var b = new SolidBrush(Selection);
            e.Graphics.FillRectangle(b, r);
            using var p = new Pen(Fore, 2);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.DrawLines(p, new[]
            {
                new PointF(r.Left + r.Width * 0.22f, r.Top + r.Height * 0.52f),
                new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.72f),
                new PointF(r.Left + r.Width * 0.78f, r.Top + r.Height * 0.30f),
            });
        }
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private static readonly Color Hover = Color.FromArgb(62, 62, 66);
        private static readonly Color Pressed = Color.FromArgb(0, 122, 204);
        public override Color MenuStripGradientBegin => Panel;
        public override Color MenuStripGradientEnd => Panel;
        public override Color ToolStripGradientBegin => Panel;
        public override Color ToolStripGradientMiddle => Panel;
        public override Color ToolStripGradientEnd => Panel;
        public override Color ToolStripBorder => Panel;
        public override Color ToolStripDropDownBackground => Panel;
        public override Color ImageMarginGradientBegin => Panel;
        public override Color ImageMarginGradientMiddle => Panel;
        public override Color ImageMarginGradientEnd => Panel;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Color.FromArgb(45, 45, 48);
        public override Color MenuItemPressedGradientMiddle => Color.FromArgb(45, 45, 48);
        public override Color MenuItemPressedGradientEnd => Color.FromArgb(45, 45, 48);
        public override Color ButtonSelectedBorder => Hover;
        public override Color ButtonSelectedGradientBegin => Hover;
        public override Color ButtonSelectedGradientMiddle => Hover;
        public override Color ButtonSelectedGradientEnd => Hover;
        public override Color ButtonSelectedHighlight => Hover;
        public override Color ButtonPressedGradientBegin => Pressed;
        public override Color ButtonPressedGradientMiddle => Pressed;
        public override Color ButtonPressedGradientEnd => Pressed;
        public override Color ButtonCheckedGradientBegin => Pressed;
        public override Color ButtonCheckedGradientMiddle => Pressed;
        public override Color ButtonCheckedGradientEnd => Pressed;
        public override Color CheckBackground => Selection;
        public override Color CheckSelectedBackground => Selection;
        public override Color CheckPressedBackground => Selection;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Panel;
        public override Color GripDark => Border;
        public override Color GripLight => Panel;
        public override Color OverflowButtonGradientBegin => Panel;
        public override Color OverflowButtonGradientMiddle => Panel;
        public override Color OverflowButtonGradientEnd => Panel;
        public override Color StatusStripGradientBegin => Panel;
        public override Color StatusStripGradientEnd => Panel;
    }
}
