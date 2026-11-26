using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using YMH219.NotepadApp.Interfaces;

namespace YMH219.NotepadApp.Theming;

/// <summary>
/// Bir formdaki tüm kontrollere <see cref="ThemePalette"/> renklerini özyinelemeli uygular
/// ve pencere çerçevesini (başlık çubuğu, köşeler, kaydırma çubukları) Windows 11'e uyumlar.
/// </summary>
/// <remarks>
/// Özel kontroller <see cref="IThemeable"/> arayüzü üzerinden kendilerini boyar (çok biçimlilik).
/// Standart kontrollerde <c>Tag</c> basit bir stil ipucudur: <c>"muted"</c> = soluk metin,
/// <c>"heading"</c> = arka planla kaynaşan başlık kutusu.
/// </remarks>
public static class ThemeManager
{
    private const int DwmaUseImmersiveDarkMode = 20;
    private const int DwmaUseImmersiveDarkModeLegacy = 19;
    private const int DwmaWindowCornerPreference = 33;
    private const int DwmaBorderColor = 34;
    private const int DwmaCaptionColor = 35;
    private const int DwmaTextColor = 36;
    private const int DwmcpRoundSmall = 3;

    private static bool _darkScrollbars;

    /// <summary>Temayı forma ve tüm alt kontrollerine uygular.</summary>
    public static void Apply(Form form, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(palette);

        _darkScrollbars = palette.IsDark;
        form.SuspendLayout();
        form.BackColor = palette.Background;
        form.ForeColor = palette.Text;
        ApplyRecursive(form.Controls, palette);
        form.ResumeLayout(true);

        ApplyWindowFrame(form, palette);
    }

    /// <summary>
    /// Formun kontrol ağacında olmayan bir kontrolü (ör. açılır paneldeki içerik) ve
    /// alt kontrollerini temalandırır.
    /// </summary>
    public static void ApplyTree(Control root, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(palette);
        StyleControl(root, palette);
        if (root.HasChildren)
        {
            ApplyRecursive(root.Controls, palette);
        }
    }

    /// <summary>Bağımsız bir menüyü (sağ tık menüsü, açılır panel) temalandırır ve köşelerini yuvarlatır.</summary>
    public static void ApplyToToolStrip(ToolStrip strip, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(palette);
        StyleToolStrip(strip, palette);
        if (strip is ToolStripDropDown dropDown)
        {
            dropDown.BackColor = palette.Surface;
            dropDown.HandleCreated -= OnDropDownHandleCreated;
            dropDown.HandleCreated += OnDropDownHandleCreated;
            if (dropDown.IsHandleCreated)
            {
                RoundPopup(dropDown.Handle);
            }
        }
    }

    private static void ApplyRecursive(Control.ControlCollection controls, ThemePalette p)
    {
        foreach (Control control in controls)
        {
            StyleControl(control, p);
            if (control.HasChildren)
            {
                ApplyRecursive(control.Controls, p);
            }
        }
    }

    private static void StyleControl(Control control, ThemePalette p)
    {
        {
            string? hint = control.Tag as string;

            switch (control)
            {
                case IThemeable themeable:
                    themeable.ApplyPalette(p);
                    break;
                case ToolStrip strip: // MenuStrip ve StatusStrip de ToolStrip'ten türer.
                    StyleToolStrip(strip, p);
                    break;
                case TextBoxBase textBox:
                    textBox.BackColor = hint == "heading" ? p.Background : p.Surface;
                    textBox.ForeColor = p.Text;
                    ApplyScrollbarTheme(textBox);
                    break;
                case Label label:
                    label.BackColor = Color.Transparent;
                    label.ForeColor = hint == "muted" ? p.TextMuted : p.Text;
                    break;
                default:
                    control.BackColor = p.Background;
                    control.ForeColor = p.Text;
                    break;
            }
        }
    }

    private static void StyleToolStrip(ToolStrip strip, ThemePalette p)
    {
        var renderer = new PaletteRenderer(p);
        strip.Renderer = renderer;
        strip.BackColor = p.Background;
        strip.ForeColor = p.Text;
        foreach (ToolStripItem item in strip.Items)
        {
            StyleItem(item, p, renderer);
        }
    }

    private static void StyleItem(ToolStripItem item, ThemePalette p, ToolStripRenderer renderer)
    {
        item.ForeColor = p.Text;
        if (item is not ToolStripDropDownItem dropDownItem)
        {
            return;
        }

        ToolStripDropDown dropDown = dropDownItem.DropDown;
        dropDown.Renderer = renderer;
        dropDown.BackColor = p.Surface;
        dropDown.Padding = new Padding(2, 4, 2, 4);
        dropDown.HandleCreated -= OnDropDownHandleCreated;
        dropDown.HandleCreated += OnDropDownHandleCreated;
        if (dropDown.IsHandleCreated)
        {
            RoundPopup(dropDown.Handle);
        }

        foreach (ToolStripItem child in dropDownItem.DropDownItems)
        {
            if (child is ToolStripMenuItem)
            {
                child.Padding = new Padding(4, 5, 4, 5);
            }

            StyleItem(child, p, renderer);
        }
    }

    private static void OnDropDownHandleCreated(object? sender, EventArgs e)
    {
        if (sender is Control popup)
        {
            RoundPopup(popup.Handle);
        }
    }

    /// <summary>Windows 11'de açılır menülerin köşelerini yuvarlatır.</summary>
    private static void RoundPopup(IntPtr handle)
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            SetDwmInt(handle, DwmaWindowCornerPreference, DwmcpRoundSmall);
        }
    }

    /// <summary>Çok satırlı kutularda koyu temada koyu kaydırma çubukları (Explorer koyu teması).</summary>
    private static void ApplyScrollbarTheme(TextBoxBase textBox)
    {
        if (!textBox.Multiline)
        {
            return;
        }

        textBox.HandleCreated -= OnTextBoxHandleCreated;
        textBox.HandleCreated += OnTextBoxHandleCreated;
        if (textBox.IsHandleCreated)
        {
            SetControlTheme(textBox.Handle, _darkScrollbars);
        }
    }

    private static void OnTextBoxHandleCreated(object? sender, EventArgs e)
    {
        if (sender is Control control)
        {
            SetControlTheme(control.Handle, _darkScrollbars);
        }
    }

    private static void SetControlTheme(IntPtr handle, bool dark)
    {
        try
        {
            SetWindowTheme(handle, dark ? "DarkMode_Explorer" : "Explorer", null);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Eski sistemlerde varsayılan kaydırma çubuğu kalır.
        }
    }

    /// <summary>
    /// Başlık çubuğunu uygulama arka planıyla aynı renge boyar (Windows 11 Not Defteri'ndeki
    /// "tek parça pencere" görünümü). Windows 10'da yalnızca koyu/açık mod uygulanır.
    /// </summary>
    private static void ApplyWindowFrame(Form form, ThemePalette p)
    {
        if (!form.IsHandleCreated || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            return;
        }

        IntPtr handle = form.Handle;
        if (!SetDwmInt(handle, DwmaUseImmersiveDarkMode, p.IsDark ? 1 : 0))
        {
            SetDwmInt(handle, DwmaUseImmersiveDarkModeLegacy, p.IsDark ? 1 : 0);
        }

        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            SetDwmInt(handle, DwmaCaptionColor, ToColorRef(p.Background));
            SetDwmInt(handle, DwmaTextColor, ToColorRef(p.Text));
            SetDwmInt(handle, DwmaBorderColor, ToColorRef(p.Border));
        }
    }

    private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    private static bool SetDwmInt(IntPtr handle, int attribute, int value)
    {
        try
        {
            return DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)) == 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);

    /// <summary>
    /// Menü, buton ve durum çubuğunu paletle çizen renderer: yuvarlatılmış hover/basılı
    /// durumları, ince ayırıcılar, Fluent onay işareti.
    /// </summary>
    private sealed class PaletteRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette _p;

        public PaletteRenderer(ThemePalette palette) : base(new PaletteColorTable(palette))
        {
            _p = palette;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(e.ToolStrip is ToolStripDropDown ? _p.Surface : _p.Background);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(_p.Border);
            if (e.ToolStrip is ToolStripDropDown)
            {
                Rectangle r = e.AffectedBounds;
                e.Graphics.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
            else if (e.ToolStrip is StatusStrip)
            {
                e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
            }
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(_p.Surface);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            if (!item.Enabled || !(item.Selected || item.Pressed))
            {
                return;
            }

            bool inDropDown = item.IsOnDropDown;
            Color baseColor = inDropDown ? _p.Surface : _p.Background;
            var rect = new Rectangle(Point.Empty, item.Size);
            rect = inDropDown ? Rectangle.Inflate(rect, -4, -1) : Rectangle.Inflate(rect, -1, -3);
            double amount = item.Pressed && !inDropDown ? 0.12 : 0.08;
            FillRounded(e.Graphics, Gfx.Blend(baseColor, _p.Text, amount), rect);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            bool active = item.Selected || item.Pressed || (item is ToolStripButton { Checked: true });
            if (!item.Enabled || !active)
            {
                return;
            }

            var rect = Rectangle.Inflate(new Rectangle(Point.Empty, item.Size), -1, -3);
            FillRounded(e.Graphics, Gfx.Blend(_p.Background, _p.Text, item.Pressed ? 0.14 : 0.08), rect);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var r = new Rectangle(Point.Empty, e.Item.Size);
            using var pen = new Pen(_p.Border);
            if (e.Vertical)
            {
                int x = r.Width / 2;
                e.Graphics.DrawLine(pen, x, r.Top + 7, x, r.Bottom - 7);
            }
            else
            {
                int y = r.Height / 2;
                e.Graphics.DrawLine(pen, r.Left + 8, y, r.Right - 8, y);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            using var font = new Font(FluentIcons.FontName, 9F);
            FluentIcons.Draw(e.Graphics, FluentIcons.CheckMark, font, e.ImageRectangle, _p.Accent);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Image is null)
            {
                return;
            }

            if (e.Item.Enabled)
            {
                e.Graphics.DrawImage(e.Image, e.ImageRectangle);
                return;
            }

            using var attributes = new ImageAttributes();
            attributes.SetColorMatrix(new ColorMatrix { Matrix33 = 0.35f });
            Rectangle r = e.ImageRectangle;
            e.Graphics.DrawImage(e.Image, r, 0, 0, e.Image.Width, e.Image.Height, GraphicsUnit.Pixel, attributes);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = _p.TextMuted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? _p.TextMuted : e.Item.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripStatusLabelBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item is ToolStripStatusLabel label && label.BorderSides.HasFlag(ToolStripStatusLabelBorderSides.Left))
            {
                using var pen = new Pen(_p.Border);
                e.Graphics.DrawLine(pen, 0, 6, 0, label.Height - 6);
            }
        }

        private static void FillRounded(Graphics g, Color color, Rectangle rect)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.FillRounded(g, color, rect, 4);
            g.SmoothingMode = old;
        }
    }

    /// <summary>Renderer'ın dokunmadığı yerler için paletten türetilmiş renk tablosu.</summary>
    private sealed class PaletteColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette _p;

        public PaletteColorTable(ThemePalette palette)
        {
            _p = palette;
            UseSystemColors = false;
        }

        public override Color ToolStripDropDownBackground => _p.Surface;
        public override Color MenuBorder => _p.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => Gfx.Blend(_p.Surface, _p.Text, 0.08);
        public override Color SeparatorDark => _p.Border;
        public override Color SeparatorLight => _p.Border;
        public override Color ImageMarginGradientBegin => _p.Surface;
        public override Color ImageMarginGradientMiddle => _p.Surface;
        public override Color ImageMarginGradientEnd => _p.Surface;
    }
}
