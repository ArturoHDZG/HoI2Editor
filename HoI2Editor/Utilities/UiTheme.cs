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
        private static readonly ConditionalWeakTable<TabControl, DarkTabControlPainter> HookedTabControls = new();
        private static readonly ConditionalWeakTable<ListView, object> HookedListViews = new();
        private static readonly ConditionalWeakTable<Button, object> HookedButtons = new();
        private static readonly ConditionalWeakTable<Label, object> HookedLabels = new();
        private static readonly ConditionalWeakTable<Control, DarkChromePainter> HookedChromeControls = new();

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

        // Dark palette (Soft, low-glare Modern Dark)
        private static readonly Color DarkWindowBg = Color.FromArgb(30, 30, 32);
        private static readonly Color DarkSurfaceBg = Color.FromArgb(24, 24, 26);
        private static readonly Color DarkGroupBg = Color.FromArgb(37, 37, 40);
        private static readonly Color DarkButtonBg = Color.FromArgb(52, 52, 56);
        private static readonly Color DarkButtonDisabledBg = Color.FromArgb(32, 32, 35);
        private static readonly Color DarkButtonHover = Color.FromArgb(66, 66, 72);
        private static readonly Color DarkBorder = Color.FromArgb(58, 58, 62);
        private static readonly Color DarkText = Color.FromArgb(204, 208, 214);
        private static readonly Color DarkMutedText = Color.FromArgb(128, 132, 138);
        private static readonly Color DarkSelectionBg = Color.FromArgb(38, 79, 120);
        private static readonly Color DarkDirtyRed = Color.FromArgb(235, 110, 110);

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
                    btn.BackColor = dark ? (btn.Enabled ? DarkButtonBg : DarkButtonDisabledBg) : LightButtonBg;
                    btn.ForeColor = dark ? DarkText : LightText;
                    HookButtonDisabledPainter(btn);
                    break;

                case TextBox tb:
                    tb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    tb.ForeColor = MapForeColor(tb.ForeColor, dark);
                    HookForeColorInterceptor(tb);
                    ApplyWinTheme(tb, dark ? "DarkMode_Explorer" : "Explorer");
                    AttachChromePainter(tb, dark);
                    break;

                case ComboBox cb:
                    cb.BackColor = dark ? DarkButtonBg : LightSurfaceBg;
                    cb.ForeColor = MapForeColor(cb.ForeColor, dark);
                    HookForeColorInterceptor(cb);
                    ApplyWinTheme(cb, dark ? "DarkMode_CFD" : "Explorer");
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
                    ApplyWinTheme(lb, dark ? "DarkMode_Explorer" : "Explorer");
                    AttachChromePainter(lb, dark);
                    int minListHeight = lb.Font.Height + 4;
                    if (lb.ItemHeight < minListHeight)
                    {
                        lb.ItemHeight = minListHeight;
                    }
                    break;

                case ListView lv:
                    lv.BackColor = dark ? (lv.Enabled ? DarkSurfaceBg : DarkButtonDisabledBg) : LightSurfaceBg;
                    lv.ForeColor = dark ? DarkText : LightText;
                    ApplyWinTheme(lv, dark ? "DarkMode_ItemsView" : "Explorer");
                    StyleListView(lv, dark);
                    AttachChromePainter(lv, dark);
                    break;

                case TreeView tv:
                    tv.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    tv.ForeColor = dark ? DarkText : LightText;
                    ApplyWinTheme(tv, dark ? "DarkMode_Explorer" : "Explorer");
                    AttachChromePainter(tv, dark);
                    break;

                case DataGridView dgv:
                    dgv.BackgroundColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    dgv.GridColor = dark ? DarkBorder : LightBorder;
                    dgv.DefaultCellStyle.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    dgv.DefaultCellStyle.ForeColor = dark ? DarkText : LightText;
                    dgv.DefaultCellStyle.SelectionBackColor = dark ? DarkSelectionBg : SystemColors.Highlight;
                    dgv.DefaultCellStyle.SelectionForeColor = dark ? DarkText : SystemColors.HighlightText;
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
                        HookLabelDisabledPainter(lbl);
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
                    AttachChromePainter(nud, dark);
                    foreach (Control child in nud.Controls)
                    {
                        child.BackColor = nud.BackColor;
                        child.ForeColor = nud.ForeColor;
                        ApplyWinTheme(child, dark ? "DarkMode_Explorer" : "Explorer");
                    }
                    break;

                case RichTextBox rtb:
                    rtb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    rtb.ForeColor = MapForeColor(rtb.ForeColor, dark);
                    HookForeColorInterceptor(rtb);
                    ApplyWinTheme(rtb, dark ? "DarkMode_Explorer" : "Explorer");
                    AttachChromePainter(rtb, dark);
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

        private static void HookLabelDisabledPainter(Label lbl)
        {
            if (HookedLabels.TryGetValue(lbl, out _))
            {
                return;
            }
            HookedLabels.Add(lbl, new object());
            lbl.EnabledChanged += (_, _) =>
            {
                if (IsDarkMode)
                {
                    lbl.Invalidate();
                }
            };
            lbl.Paint += (sender, e) =>
            {
                if (!IsDarkMode || sender is not Label l || l.Enabled)
                {
                    return;
                }
                using (Brush bg = new SolidBrush(l.BackColor))
                {
                    e.Graphics.FillRectangle(bg, l.ClientRectangle);
                }
                TextRenderer.DrawText(
                    e.Graphics,
                    l.Text,
                    l.Font,
                    l.ClientRectangle,
                    DarkMutedText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
        }

        private static void HookButtonDisabledPainter(Button btn)
        {
            if (HookedButtons.TryGetValue(btn, out _))
            {
                return;
            }
            HookedButtons.Add(btn, new object());
            btn.EnabledChanged += (_, _) =>
            {
                if (IsDarkMode)
                {
                    btn.BackColor = btn.Enabled ? DarkButtonBg : DarkButtonDisabledBg;
                    btn.Invalidate();
                }
            };
            btn.Paint += (sender, e) =>
            {
                if (!IsDarkMode || sender is not Button b || b.Enabled)
                {
                    return;
                }
                using (Brush bg = new SolidBrush(DarkButtonDisabledBg))
                {
                    e.Graphics.FillRectangle(bg, 1, 1, Math.Max(0, b.Width - 2), Math.Max(0, b.Height - 2));
                }
                TextRenderer.DrawText(
                    e.Graphics,
                    b.Text,
                    b.Font,
                    b.ClientRectangle,
                    DarkMutedText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
        }

        private static void AttachChromePainter(Control control, bool dark)
        {
            if (!HookedChromeControls.TryGetValue(control, out DarkChromePainter painter))
            {
                painter = new DarkChromePainter(control);
                HookedChromeControls.Add(control, painter);
                if (control is ListView lv)
                {
                    lv.EnabledChanged += (_, _) =>
                    {
                        if (IsDarkMode)
                        {
                            lv.BackColor = lv.Enabled ? DarkSurfaceBg : DarkButtonDisabledBg;
                            lv.Invalidate();
                        }
                    };
                }
            }
            painter.UpdateTheme(dark);
        }

        private static void StyleTabControl(TabControl tc, bool dark)
        {
            if (!HookedTabControls.TryGetValue(tc, out DarkTabControlPainter painter))
            {
                painter = new DarkTabControlPainter(tc);
                HookedTabControls.Add(tc, painter);
                tc.DrawItem += OnTabControlDrawItem;
            }

            tc.DrawMode = dark ? TabDrawMode.OwnerDrawFixed : TabDrawMode.Normal;
            painter.UpdateTheme(dark);
            tc.Invalidate(true);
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

            if (dark)
            {
                using Pen borderPen = new Pen(DarkBorder);
                e.Graphics.DrawRectangle(borderPen, e.Bounds.X, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 1), Math.Max(0, e.Bounds.Height - 1));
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

        private static void StyleListView(ListView lv, bool dark)
        {
            if (dark)
            {
                lv.OwnerDraw = true;
                if (!HookedListViews.TryGetValue(lv, out _))
                {
                    HookedListViews.Add(lv, new object());
                    lv.DrawColumnHeader += OnListViewDrawColumnHeader;
                    lv.DrawItem += OnListViewDrawItem;
                    lv.DrawSubItem += OnListViewDrawSubItem;
                }
            }
            else
            {
                lv.OwnerDraw = false;
            }

            ApplyListViewHeaderTheme(lv, dark);
            lv.Invalidate();
        }

        private static void ApplyListViewHeaderTheme(ListView lv, bool dark)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) || !lv.IsHandleCreated)
            {
                return;
            }
            try
            {
                const int lvmGetHeader = 0x101F;
                IntPtr headerHandle = NativeMethods.SendMessage(lv.Handle, lvmGetHeader, IntPtr.Zero, IntPtr.Zero);
                if (headerHandle != IntPtr.Zero)
                {
                    NativeMethods.SetWindowTheme(headerHandle, dark ? "DarkMode_ItemsView" : "Explorer", null);
                }
            }
            catch
            {
                // Ignore on unsupported systems
            }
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

        private static void OnListViewDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            if (sender is ListView lv && lv.View != View.Details)
            {
                bool selected = e.Item.Selected;
                using (Brush bg = new SolidBrush(selected ? DarkSelectionBg : (lv.Enabled ? DarkSurfaceBg : DarkButtonDisabledBg)))
                {
                    e.Graphics.FillRectangle(bg, e.Bounds);
                }
                TextRenderer.DrawText(
                    e.Graphics,
                    e.Item.Text,
                    e.Item.Font,
                    e.Bounds,
                    lv.Enabled ? DarkText : DarkMutedText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void OnListViewDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            bool enabled = sender is not ListView lv || lv.Enabled;
            bool selected = enabled && e.Item != null && e.Item.Selected;
            Color bgColor = selected ? DarkSelectionBg : (enabled ? DarkSurfaceBg : DarkButtonDisabledBg);
            Color fgColor = !enabled
                ? DarkMutedText
                : ((e.Item != null && e.Item.ForeColor == Color.Red) ? DarkDirtyRed : DarkText);

            using (Brush bg = new SolidBrush(bgColor))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            Rectangle textRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, Math.Max(1, e.Bounds.Width - 6), e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                e.SubItem?.Text ?? string.Empty,
                e.SubItem?.Font ?? e.Item?.Font ?? Control.DefaultFont,
                textRect,
                fgColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static void ApplyWinTheme(Control control, string themeName)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                return;
            }

            void ApplyTheme()
            {
                try
                {
                    string currentTheme = themeName;
                    if (control is ListView)
                    {
                        currentTheme = IsDarkMode ? "DarkMode_ItemsView" : "Explorer";
                        ApplyListViewHeaderTheme((ListView)control, IsDarkMode);
                    }
                    else if (control is ComboBox)
                    {
                        currentTheme = IsDarkMode ? "DarkMode_CFD" : "Explorer";
                    }
                    else
                    {
                        currentTheme = IsDarkMode ? "DarkMode_Explorer" : "Explorer";
                    }
                    NativeMethods.SetWindowTheme(control.Handle, currentTheme, null);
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

        /// <summary>
        ///     NativeWindow subclass to replace harsh white borders and disabled ListView white backgrounds in Dark Mode.
        /// </summary>
        private sealed class DarkChromePainter : NativeWindow
        {
            private readonly Control _control;
            private bool _dark;

            public DarkChromePainter(Control control)
            {
                _control = control;
                if (_control.IsHandleCreated)
                {
                    AssignHandle(_control.Handle);
                }
                _control.HandleCreated += (_, _) =>
                {
                    if (Handle == IntPtr.Zero)
                    {
                        AssignHandle(_control.Handle);
                    }
                };
                _control.HandleDestroyed += (_, _) => ReleaseHandle();
            }

            public void UpdateTheme(bool dark)
            {
                _dark = dark;
                if (_control.IsHandleCreated)
                {
                    NativeMethods.RedrawWindow(_control.Handle, IntPtr.Zero, IntPtr.Zero, 0x0401 /* RDW_FRAME | RDW_INVALIDATE */);
                }
            }

            protected override void WndProc(ref Message m)
            {
                const int wmEraseBkgnd = 0x0014;
                const int wmNcPaint = 0x0085;

                if (_dark && m.Msg == wmEraseBkgnd && _control is ListView lv && !lv.Enabled)
                {
                    using Graphics g = Graphics.FromHdc(m.WParam);
                    using Brush bg = new SolidBrush(DarkButtonDisabledBg);
                    g.FillRectangle(bg, lv.ClientRectangle);
                    m.Result = (IntPtr)1;
                    return;
                }

                base.WndProc(ref m);

                if (_dark && m.Msg == wmNcPaint)
                {
                    IntPtr hdc = NativeMethods.GetWindowDC(_control.Handle);
                    if (hdc != IntPtr.Zero)
                    {
                        try
                        {
                            using Graphics g = Graphics.FromHdc(hdc);
                            using Pen borderPen = new Pen(DarkBorder);
                            g.DrawRectangle(borderPen, 0, 0, _control.Width - 1, _control.Height - 1);
                            if (_control.Width > 3 && _control.Height > 3)
                            {
                                Color inner = _control.Enabled ? DarkSurfaceBg : DarkButtonDisabledBg;
                                using Pen innerPen = new Pen(inner);
                                g.DrawRectangle(innerPen, 1, 1, _control.Width - 3, _control.Height - 3);
                            }
                        }
                        finally
                        {
                            NativeMethods.ReleaseDC(_control.Handle, hdc);
                        }
                    }
                }
            }
        }

        /// <summary>
        ///     NativeWindow subclass for TabControl to eliminate the white background strip and 3D white border in Dark Mode.
        /// </summary>
        private sealed class DarkTabControlPainter : NativeWindow
        {
            private readonly TabControl _tabControl;
            private bool _dark;

            public DarkTabControlPainter(TabControl tabControl)
            {
                _tabControl = tabControl;
                if (_tabControl.IsHandleCreated)
                {
                    AssignHandle(_tabControl.Handle);
                }
                _tabControl.HandleCreated += (_, _) =>
                {
                    if (Handle == IntPtr.Zero)
                    {
                        AssignHandle(_tabControl.Handle);
                    }
                };
                _tabControl.HandleDestroyed += (_, _) => ReleaseHandle();
            }

            public void UpdateTheme(bool dark)
            {
                _dark = dark;
            }

            protected override void WndProc(ref Message m)
            {
                const int wmEraseBkgnd = 0x0014;
                const int wmPaint = 0x000F;

                if (_dark && m.Msg == wmEraseBkgnd)
                {
                    using Graphics g = Graphics.FromHdc(m.WParam);
                    using Brush bg = new SolidBrush(DarkWindowBg);
                    g.FillRectangle(bg, _tabControl.ClientRectangle);
                    m.Result = (IntPtr)1;
                    return;
                }

                base.WndProc(ref m);

                if (_dark && m.Msg == wmPaint)
                {
                    using Graphics g = Graphics.FromHwnd(_tabControl.Handle);
                    Rectangle display = _tabControl.DisplayRectangle;
                    Rectangle outer = _tabControl.ClientRectangle;

                    using Pen borderPen = new Pen(DarkBorder, 2);
                    g.DrawRectangle(borderPen, display.X - 2, display.Y - 2, display.Width + 3, display.Height + 3);

                    if (_tabControl.TabCount > 0)
                    {
                        Rectangle lastTab = _tabControl.GetTabRect(_tabControl.TabCount - 1);
                        int stripRightX = lastTab.Right + 1;
                        if (stripRightX < outer.Width)
                        {
                            using Brush stripBg = new SolidBrush(DarkWindowBg);
                            g.FillRectangle(stripBg, stripRightX, 0, outer.Width - stripRightX, display.Y - 2);
                        }
                    }
                }
            }
        }

        private static class NativeMethods
        {
            [DllImport("dwmapi.dll")]
            public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

            [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
            public static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

            [DllImport("user32.dll")]
            public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            public static extern IntPtr GetWindowDC(IntPtr hWnd);

            [DllImport("user32.dll")]
            public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

            [DllImport("user32.dll")]
            public static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);
        }
    }
}
