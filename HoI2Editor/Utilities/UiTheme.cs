using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HoI2Editor.Utilities
{
    /// <summary>
    ///     Modern UI theme, typography, double-buffering, and Windows 10/11 styling helper.
    /// </summary>
    public static class UiTheme
    {
        private static readonly PropertyInfo DoubleBufferedProperty =
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly ConditionalWeakTable<Control, object> HookedForeColorControls = new();
        private static readonly ConditionalWeakTable<Control, object> HookedThemeControls = new();
        private static readonly ConditionalWeakTable<TabControl, object> HookedTabControls = new();
        private static readonly ConditionalWeakTable<ListView, object> HookedListViews = new();

        /// <summary>
        ///     Whether Dark Mode is enabled.
        /// </summary>
        public static bool IsDarkMode { get; set; }

        // Light palette (Windows 11 inspired)
        private static readonly Color LightWindowBg = Color.FromArgb(243, 243, 243);
        private static readonly Color LightSurfaceBg = Color.FromArgb(255, 255, 255);
        private static readonly Color LightGroupBg = Color.FromArgb(249, 249, 249);
        private static readonly Color LightButtonBg = Color.FromArgb(251, 251, 251);
        private static readonly Color LightButtonHover = Color.FromArgb(229, 241, 251);
        private static readonly Color LightBorder = Color.FromArgb(209, 209, 209);
        private static readonly Color LightText = Color.FromArgb(27, 27, 27);
        private static readonly Color LightMutedText = Color.FromArgb(92, 92, 92);

        // Dark palette (Modern Dark)
        private static readonly Color DarkWindowBg = Color.FromArgb(30, 30, 30);
        private static readonly Color DarkSurfaceBg = Color.FromArgb(24, 24, 24);
        private static readonly Color DarkGroupBg = Color.FromArgb(37, 37, 38);
        private static readonly Color DarkButtonBg = Color.FromArgb(51, 51, 55);
        private static readonly Color DarkButtonHover = Color.FromArgb(62, 62, 66);
        private static readonly Color DarkBorder = Color.FromArgb(67, 67, 70);
        private static readonly Color DarkText = Color.FromArgb(241, 241, 241);
        private static readonly Color DarkMutedText = Color.FromArgb(160, 160, 160);
        private static readonly Color DarkDirtyRed = Color.FromArgb(255, 110, 110);

        private static readonly Color AccentColor = Color.FromArgb(0, 120, 212);

        /// <summary>
        ///     Primary text color for owner-drawn items in the current theme.
        /// </summary>
        public static Color TextColor => IsDarkMode ? DarkText : SystemColors.WindowText;

        /// <summary>
        ///     Applies modern typography, double-buffering, and color palette to a Form and its controls.
        /// </summary>
        public static void Apply(Form form)
        {
            if (form == null || form.IsDisposed)
            {
                return;
            }

            form.SuspendLayout();
            try
            {
                if (IsDarkMode)
                {
                    ApplyImmersiveDarkTitleBar(form.Handle, true);
                    form.BackColor = DarkWindowBg;
                    form.ForeColor = DarkText;
                }
                else
                {
                    ApplyImmersiveDarkTitleBar(form.Handle, false);
                    form.BackColor = LightWindowBg;
                    form.ForeColor = LightText;
                }

                ApplyFontIfLegacy(form);
                ApplyToChildren(form);

                if (HookedThemeControls.TryGetValue(form, out _))
                {
                    EnsureItemHeights(form);
                }
                else
                {
                    HookedThemeControls.Add(form, new object());
                    form.Load += (_, _) => EnsureItemHeights(form);
                    if (form.IsHandleCreated)
                    {
                        EnsureItemHeights(form);
                    }
                }
            }
            finally
            {
                form.ResumeLayout(true);
            }
        }

        private static void EnsureItemHeights(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is ListBox lb)
                {
                    int minHeight = lb.Font.Height + 4;
                    if (lb.ItemHeight < minHeight)
                    {
                        lb.ItemHeight = minHeight;
                    }
                }
                else if (control is ComboBox cb && cb.DrawMode == DrawMode.OwnerDrawFixed)
                {
                    int minHeight = cb.Font.Height + 4;
                    if (cb.ItemHeight < minHeight)
                    {
                        cb.ItemHeight = minHeight;
                    }
                }

                if (control.HasChildren)
                {
                    EnsureItemHeights(control);
                }
            }
        }

        private static void ApplyToChildren(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                EnableDoubleBuffering(control);
                ApplyFontIfLegacy(control);
                StyleControl(control);

                if (control.HasChildren)
                {
                    ApplyToChildren(control);
                }
            }
        }

        private static void StyleControl(Control control)
        {
            bool dark = IsDarkMode;

            switch (control)
            {
                case Button btn:
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.BorderColor = dark ? DarkBorder : LightBorder;
                    btn.FlatAppearance.MouseOverBackColor = dark ? DarkButtonHover : LightButtonHover;
                    btn.FlatAppearance.MouseDownBackColor = AccentColor;
                    btn.BackColor = dark ? DarkButtonBg : LightButtonBg;
                    btn.ForeColor = dark ? DarkText : LightText;
                    break;

                case TextBox tb:
                    tb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    tb.ForeColor = MapForeColor(tb.ForeColor, dark);
                    HookForeColorInterceptor(tb);
                    ApplyDarkScrollbars(tb);
                    break;

                case ComboBox cb:
                    cb.BackColor = dark ? DarkButtonBg : LightSurfaceBg;
                    cb.ForeColor = MapForeColor(cb.ForeColor, dark);
                    HookForeColorInterceptor(cb);
                    ApplyDarkScrollbars(cb);
                    if (cb.DrawMode == DrawMode.OwnerDrawFixed)
                    {
                        int minComboHeight = cb.Font.Height + 4;
                        if (cb.ItemHeight < minComboHeight)
                        {
                            cb.ItemHeight = minComboHeight;
                        }
                    }
                    break;

                case ListBox lb:
                    lb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    lb.ForeColor = MapForeColor(lb.ForeColor, dark);
                    HookForeColorInterceptor(lb);
                    ApplyDarkScrollbars(lb);
                    int minListHeight = lb.Font.Height + 4;
                    if (lb.ItemHeight < minListHeight)
                    {
                        lb.ItemHeight = minListHeight;
                    }
                    break;

                case ListView lv:
                    lv.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    lv.ForeColor = dark ? DarkText : LightText;
                    ApplyDarkScrollbars(lv);
                    StyleListViewHeaders(lv, dark);
                    break;

                case TreeView tv:
                    tv.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    tv.ForeColor = dark ? DarkText : LightText;
                    ApplyDarkScrollbars(tv);
                    break;

                case DataGridView dgv:
                    dgv.BackgroundColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    dgv.GridColor = dark ? DarkBorder : LightBorder;
                    dgv.DefaultCellStyle.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    dgv.DefaultCellStyle.ForeColor = dark ? DarkText : LightText;
                    dgv.EnableHeadersVisualStyles = false;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = dark ? DarkGroupBg : LightWindowBg;
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = dark ? DarkText : LightText;
                    break;

                case GroupBox gb:
                    gb.BackColor = dark ? DarkGroupBg : LightGroupBg;
                    gb.ForeColor = dark ? DarkText : LightText;
                    break;

                case TabControl tc:
                    StyleTabControl(tc, dark);
                    break;

                case TabPage tp:
                    tp.BackColor = dark ? DarkGroupBg : LightWindowBg;
                    tp.ForeColor = dark ? DarkText : LightText;
                    break;

                case Label lbl:
                    if (lbl.BackColor != Color.Transparent)
                    {
                        lbl.ForeColor = dark ? DarkText : LightText;
                    }
                    break;

                case CheckBox chk:
                    chk.ForeColor = dark ? DarkText : LightText;
                    break;

                case RadioButton rb:
                    rb.ForeColor = dark ? DarkText : LightText;
                    break;

                case NumericUpDown nud:
                    nud.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    nud.ForeColor = MapForeColor(nud.ForeColor, dark);
                    HookForeColorInterceptor(nud);
                    foreach (Control child in nud.Controls)
                    {
                        child.BackColor = nud.BackColor;
                        child.ForeColor = nud.ForeColor;
                    }
                    break;

                case RichTextBox rtb:
                    rtb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    rtb.ForeColor = MapForeColor(rtb.ForeColor, dark);
                    HookForeColorInterceptor(rtb);
                    ApplyDarkScrollbars(rtb);
                    break;

                case StatusStrip ss:
                    ss.BackColor = dark ? DarkGroupBg : LightWindowBg;
                    ss.ForeColor = dark ? DarkMutedText : LightMutedText;
                    break;

                case MenuStrip ms:
                    ms.BackColor = dark ? DarkGroupBg : LightWindowBg;
                    ms.ForeColor = dark ? DarkText : LightText;
                    break;
            }
        }

        private static Color MapForeColor(Color current, bool dark)
        {
            if (dark)
            {
                if (current == SystemColors.WindowText || current == Color.Black || current == LightText)
                {
                    return DarkText;
                }
                if (current == Color.Red)
                {
                    return DarkDirtyRed;
                }
            }
            else
            {
                if (current == DarkText)
                {
                    return SystemColors.WindowText;
                }
                if (current == DarkDirtyRed)
                {
                    return Color.Red;
                }
            }
            return current;
        }

        private static void HookForeColorInterceptor(Control control)
        {
            if (HookedForeColorControls.TryGetValue(control, out _))
            {
                return;
            }
            HookedForeColorControls.Add(control, new object());
            control.ForeColorChanged += (sender, _) =>
            {
                if (!IsDarkMode || sender is not Control c)
                {
                    return;
                }
                Color mapped = MapForeColor(c.ForeColor, true);
                if (mapped != c.ForeColor)
                {
                    c.ForeColor = mapped;
                }
                if (c is NumericUpDown nud)
                {
                    foreach (Control child in nud.Controls)
                    {
                        child.ForeColor = mapped;
                    }
                }
            };
        }

        private static void StyleTabControl(TabControl tc, bool dark)
        {
            if (dark)
            {
                tc.DrawMode = TabDrawMode.OwnerDrawFixed;
                if (!HookedTabControls.TryGetValue(tc, out _))
                {
                    HookedTabControls.Add(tc, new object());
                    tc.DrawItem += OnTabControlDrawItem;
                }
            }
            else
            {
                tc.DrawMode = TabDrawMode.Normal;
            }
            tc.Invalidate();
        }

        private static void OnTabControlDrawItem(object sender, DrawItemEventArgs e)
        {
            if (sender is not TabControl tc || e.Index < 0 || e.Index >= tc.TabPages.Count)
            {
                return;
            }

            bool dark = IsDarkMode;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color bg = dark
                ? (selected ? DarkButtonHover : DarkGroupBg)
                : (selected ? LightSurfaceBg : LightWindowBg);
            Color fg = dark ? DarkText : LightText;

            using (Brush bgBrush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            if (selected)
            {
                using Pen accentPen = new Pen(AccentColor, 2);
                e.Graphics.DrawLine(accentPen, e.Bounds.Left, e.Bounds.Top + 1, e.Bounds.Right, e.Bounds.Top + 1);
            }

            TextRenderer.DrawText(
                e.Graphics,
                tc.TabPages[e.Index].Text,
                tc.Font,
                e.Bounds,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private static void StyleListViewHeaders(ListView lv, bool dark)
        {
            if (dark)
            {
                lv.OwnerDraw = true;
                if (!HookedListViews.TryGetValue(lv, out _))
                {
                    HookedListViews.Add(lv, new object());
                    lv.DrawColumnHeader += OnListViewDrawColumnHeader;
                    lv.DrawItem += (_, e) => e.DrawDefault = true;
                    lv.DrawSubItem += (_, e) => e.DrawDefault = true;
                }
            }
            else
            {
                lv.OwnerDraw = false;
            }
            lv.Invalidate();
        }

        private static void OnListViewDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            bool dark = IsDarkMode;
            Color bg = dark ? DarkGroupBg : LightWindowBg;
            Color fg = dark ? DarkText : LightText;
            Color border = dark ? DarkBorder : LightBorder;

            using (Brush bgBrush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }
            using (Pen borderPen = new Pen(border))
            {
                e.Graphics.DrawLine(borderPen, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom);
                e.Graphics.DrawLine(borderPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            Rectangle textRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(1, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                e.Header?.Text ?? string.Empty,
                e.Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static void ApplyDarkScrollbars(Control control)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                return;
            }

            void ApplyTheme()
            {
                try
                {
                    NativeMethods.SetWindowTheme(control.Handle, IsDarkMode ? "DarkMode_Explorer" : "Explorer", null);
                }
                catch
                {
                    // Ignore on unsupported Windows builds
                }
            }

            if (control.IsHandleCreated)
            {
                ApplyTheme();
            }
            else if (!HookedThemeControls.TryGetValue(control, out _))
            {
                HookedThemeControls.Add(control, new object());
                control.HandleCreated += (_, _) => ApplyTheme();
            }
        }

        private static void ApplyFontIfLegacy(Control control)
        {
            Font current = control.Font;
            if (current == null)
            {
                return;
            }

            string name = current.FontFamily.Name;
            if (name.Equals("Microsoft Sans Serif", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("MS UI Gothic", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Tahoma", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    control.Font = new Font("Segoe UI", current.Size, current.Style, current.Unit);
                }
                catch
                {
                    // Fallback silently if font is unavailable
                }
            }
        }

        private static void EnableDoubleBuffering(Control control)
        {
            if (control is ListView || control is DataGridView || control is TreeView ||
                control is Panel || control is TableLayoutPanel || control is FlowLayoutPanel)
            {
                try
                {
                    DoubleBufferedProperty?.SetValue(control, true, null);
                }
                catch
                {
                    // Ignore if reflection is restricted
                }
            }
        }

        private static void ApplyImmersiveDarkTitleBar(IntPtr handle, bool enabled)
        {
            if (handle == IntPtr.Zero || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                return;
            }

            try
            {
                int useImmersiveDarkMode = enabled ? 1 : 0;
                const int dwmwaUseImmersiveDarkMode = 20;
                const int dwmwaUseImmersiveDarkModeBefore20H1 = 19;

                if (NativeMethods.DwmSetWindowAttribute(handle, dwmwaUseImmersiveDarkMode, ref useImmersiveDarkMode, sizeof(int)) != 0)
                {
                    NativeMethods.DwmSetWindowAttribute(handle, dwmwaUseImmersiveDarkModeBefore20H1, ref useImmersiveDarkMode, sizeof(int));
                }
            }
            catch
            {
                // Ignore on older Windows versions
            }
        }

        private static class NativeMethods
        {
            [DllImport("dwmapi.dll")]
            public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

            [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
            public static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);
        }
    }
}
