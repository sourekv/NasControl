using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NasControl.UI;

public enum ThemeMode
{
    System,
    Light,
    Dark,
}

/// <summary>Colours of one theme.</summary>
public sealed record Palette(
    bool IsDark,
    Color Window,     // form and strip background
    Color Surface,    // input fields, list, drop-down menus
    Color Text,
    Color GrayText,
    Color Border,
    Color Hover);

/// <summary>
/// Light / dark theme for the WinForms UI. WinForms on .NET 8 has no dark mode of its own,
/// so colours are applied to the controls, strips use a custom renderer, and the title bar and
/// list scroll bars use the Windows dark mode where available.
/// Standard message boxes are drawn by Windows and stay in the system style.
/// </summary>
public static class Theme
{
    /// <summary>Tag for labels that should use the secondary (gray) text colour.</summary>
    public const string HintTag = "hint";

    private static readonly Palette LightPalette = new(
        IsDark: false,
        Window: SystemColors.Control,
        Surface: SystemColors.Window,
        Text: SystemColors.ControlText,
        GrayText: SystemColors.GrayText,
        Border: SystemColors.ControlDark,
        Hover: SystemColors.Highlight);

    private static readonly Palette DarkPalette = new(
        IsDark: true,
        Window: Color.FromArgb(32, 32, 32),
        Surface: Color.FromArgb(43, 43, 43),
        Text: Color.FromArgb(240, 240, 240),
        GrayText: Color.FromArgb(160, 160, 160),
        Border: Color.FromArgb(70, 70, 70),
        Hover: Color.FromArgb(62, 62, 62));

    public static ThemeMode Mode { get; set; } = ThemeMode.System;

    public static ThemeMode FromCode(string? code) => code switch
    {
        "light" => ThemeMode.Light,
        "dark" => ThemeMode.Dark,
        _ => ThemeMode.System,
    };

    /// <summary>Config value; null for System (the default, so it is not written).</summary>
    public static string? ToCode(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        _ => null,
    };

    /// <summary>Windows "app mode" setting (Settings → Personalization → Colors).</summary>
    public static bool SystemUsesDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }

    public static Palette Current =>
        Mode == ThemeMode.Dark || (Mode == ThemeMode.System && SystemUsesDark()) ? DarkPalette : LightPalette;

    /// <summary>Applies the current theme to a form and everything on it.</summary>
    public static void Apply(Form form)
    {
        var p = Current;
        ToolStripManager.Renderer = p.IsDark ? new DarkRenderer(p) : new ToolStripProfessionalRenderer();
        SetDarkTitleBar(form, p.IsDark);
        form.BackColor = p.Window;
        form.ForeColor = p.Text;
        foreach (Control child in form.Controls)
            ApplyControl(child, p);
        form.Invalidate(true);
    }

    private static void ApplyControl(Control c, Palette p)
    {
        switch (c)
        {
            case TextBoxBase or NumericUpDown:
                c.BackColor = p.Surface;
                c.ForeColor = p.Text;
                break;

            case Button b:
                if (p.IsDark)
                {
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderColor = p.Border;
                    b.FlatAppearance.MouseOverBackColor = p.Hover;
                    b.BackColor = p.Surface;
                }
                else
                {
                    b.FlatStyle = FlatStyle.Standard;
                    b.BackColor = SystemColors.Control;
                    b.UseVisualStyleBackColor = true;
                }
                b.ForeColor = p.Text;
                break;

            case CheckBox cb:
                cb.FlatStyle = p.IsDark ? FlatStyle.Flat : FlatStyle.Standard;
                cb.BackColor = p.Window;
                cb.ForeColor = p.Text;
                break;

            case Label l:
                l.BackColor = p.Window;
                l.ForeColor = Equals(l.Tag, HintTag) ? p.GrayText : p.Text;
                break;

            case ListView lv:
                lv.BackColor = p.Surface;
                lv.ForeColor = p.Text;
                // The list borders stay light in dark mode, so there it has none.
                var border = p.IsDark ? BorderStyle.None : BorderStyle.Fixed3D;
                if (lv.BorderStyle != border)
                    lv.BorderStyle = border;
                // Dark rows and scroll bars. "DarkMode_CFD" (not "DarkMode_Explorer") because the
                // Explorer themes draw column separator lines through the whole list.
                // null restores the control's default look in the light theme.
                SetWindowTheme(lv.Handle, p.IsDark ? "DarkMode_CFD" : null, null);
                if (lv.ContextMenuStrip is { } menu)
                    ApplyStrip(menu, p);
                break;

            case ToolStrip ts:
                ApplyStrip(ts, p);
                break;

            default:
                c.BackColor = p.Window;
                c.ForeColor = p.Text;
                break;
        }

        foreach (Control child in c.Controls)
            ApplyControl(child, p);
    }

    private static void ApplyStrip(ToolStrip strip, Palette p)
    {
        strip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
        strip.BackColor = p.Window;
        strip.ForeColor = p.Text;
        strip.Invalidate();
    }

    // ------------------------------------------------------------ Windows interop

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    /// <summary>Dark title bar on Windows 10 20H1+ (attribute 20) and older Windows 10 builds (19).</summary>
    private static void SetDarkTitleBar(Form form, bool dark)
    {
        var value = dark ? 1 : 0;
        if (DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int)) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
    }

    // ------------------------------------------------------------ dark strip renderer

    private sealed class DarkRenderer : ToolStripProfessionalRenderer
    {
        private readonly Palette _p;

        public DarkRenderer(Palette p) : base(new DarkColors(p))
        {
            _p = p;
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? _p.Text : _p.GrayText;
            base.OnRenderItemText(e);
        }

        /// <summary>The stock status bar draws a light top line; use the theme border colour.</summary>
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is StatusStrip)
            {
                using var pen = new Pen(_p.Border);
                e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
                return;
            }
            base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = _p.Text;
            base.OnRenderArrow(e);
        }

        /// <summary>The stock check mark is black; draw a light one.</summary>
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            using (var back = new SolidBrush(_p.Hover))
                e.Graphics.FillRectangle(back, r);
            TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, r, _p.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private readonly Palette _p;

        public DarkColors(Palette p)
        {
            _p = p;
            UseSystemColors = false;
        }

        public override Color MenuStripGradientBegin => _p.Window;
        public override Color MenuStripGradientEnd => _p.Window;
        public override Color ToolStripGradientBegin => _p.Window;
        public override Color ToolStripGradientMiddle => _p.Window;
        public override Color ToolStripGradientEnd => _p.Window;
        public override Color ToolStripBorder => _p.Window;
        public override Color StatusStripGradientBegin => _p.Window;
        public override Color StatusStripGradientEnd => _p.Window;
        public override Color ToolStripDropDownBackground => _p.Surface;
        public override Color ImageMarginGradientBegin => _p.Surface;
        public override Color ImageMarginGradientMiddle => _p.Surface;
        public override Color ImageMarginGradientEnd => _p.Surface;
        public override Color MenuBorder => _p.Border;
        public override Color MenuItemBorder => _p.Border;
        public override Color MenuItemSelected => _p.Hover;
        public override Color MenuItemSelectedGradientBegin => _p.Hover;
        public override Color MenuItemSelectedGradientEnd => _p.Hover;
        public override Color MenuItemPressedGradientBegin => _p.Surface;
        public override Color MenuItemPressedGradientMiddle => _p.Surface;
        public override Color MenuItemPressedGradientEnd => _p.Surface;
        public override Color ButtonSelectedHighlight => _p.Hover;
        public override Color ButtonSelectedHighlightBorder => _p.Border;
        public override Color ButtonSelectedBorder => _p.Border;
        public override Color ButtonSelectedGradientBegin => _p.Hover;
        public override Color ButtonSelectedGradientMiddle => _p.Hover;
        public override Color ButtonSelectedGradientEnd => _p.Hover;
        public override Color ButtonPressedHighlight => _p.Border;
        public override Color ButtonPressedBorder => _p.Border;
        public override Color ButtonPressedGradientBegin => _p.Border;
        public override Color ButtonPressedGradientMiddle => _p.Border;
        public override Color ButtonPressedGradientEnd => _p.Border;
        public override Color ButtonCheckedGradientBegin => _p.Hover;
        public override Color ButtonCheckedGradientMiddle => _p.Hover;
        public override Color ButtonCheckedGradientEnd => _p.Hover;
        public override Color CheckBackground => _p.Hover;
        public override Color CheckSelectedBackground => _p.Hover;
        public override Color CheckPressedBackground => _p.Hover;
        public override Color SeparatorDark => _p.Border;
        public override Color SeparatorLight => _p.Border;
        public override Color GripDark => _p.Border;
        public override Color GripLight => _p.Window;
    }
}
