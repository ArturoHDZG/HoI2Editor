using System;
using System.Drawing;
using System.Reflection;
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

        private static readonly Color AccentColor = Color.FromArgb(0, 120, 212);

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
                form.Load += (_, _) => EnsureItemHeights(form);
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
                    tb.ForeColor = dark ? DarkText : LightText;
                    break;

                case ComboBox cb:
                    cb.BackColor = dark ? DarkButtonBg : LightSurfaceBg;
                    cb.ForeColor = dark ? DarkText : LightText;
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
                    lb.ForeColor = dark ? DarkText : LightText;
                    int minListHeight = lb.Font.Height + 4;
                    if (lb.ItemHeight < minListHeight)
                    {
                        lb.ItemHeight = minListHeight;
                    }
                    break;

                case ListView lv:
                    lv.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    lv.ForeColor = dark ? DarkText : LightText;
                    break;

                case TreeView tv:
                    tv.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    tv.ForeColor = dark ? DarkText : LightText;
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

                case TabPage tp:
                    tp.BackColor = dark ? DarkGroupBg : LightWindowBg;
                    tp.ForeColor = dark ? DarkText : LightText;
                    break;

                case Label lbl:
                    lbl.ForeColor = dark ? DarkText : LightText;
                    break;

                case CheckBox chk:
                    chk.ForeColor = dark ? DarkText : LightText;
                    break;

                case RadioButton rb:
                    rb.ForeColor = dark ? DarkText : LightText;
                    break;

                case NumericUpDown nud:
                    nud.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    nud.ForeColor = dark ? DarkText : LightText;
                    break;

                case RichTextBox rtb:
                    rtb.BackColor = dark ? DarkSurfaceBg : LightSurfaceBg;
                    rtb.ForeColor = dark ? DarkText : LightText;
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
        }
    }
}
