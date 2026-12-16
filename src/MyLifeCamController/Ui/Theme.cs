using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MyLifeCamController.Ui;

/// <summary>Colours, fonts and helpers for the dark look.</summary>
internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(24, 24, 27);
    public static readonly Color Surface = Color.FromArgb(36, 36, 40);
    public static readonly Color ControlBack = Color.FromArgb(50, 50, 56);
    public static readonly Color ControlHover = Color.FromArgb(62, 62, 70);
    public static readonly Color ControlPressed = Color.FromArgb(76, 76, 86);
    public static readonly Color Border = Color.FromArgb(62, 62, 70);
    public static readonly Color Track = Color.FromArgb(72, 72, 80);
    public static readonly Color Text = Color.FromArgb(236, 236, 240);
    public static readonly Color TextSecondary = Color.FromArgb(160, 160, 172);
    public static readonly Color TextDisabled = Color.FromArgb(108, 108, 118);
    public static readonly Color Accent = Color.FromArgb(76, 194, 255);
    public static readonly Color AccentDim = Color.FromArgb(38, 88, 120);
    public static readonly Color Good = Color.FromArgb(94, 214, 140);
    public static readonly Color Warning = Color.FromArgb(255, 107, 107);

    public static readonly Font BaseFont = new("Segoe UI", 9.75f);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 14f);
    public static readonly Font CardTitleFont = new("Segoe UI Semibold", 11f);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 8.5f);

    /// <summary>A rectangle with round corners; the radius shrinks to fit small rectangles.</summary>
    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
        if (r <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }

        float d = r * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Label MakeLabel(string text, bool secondary = false, Font? font = null) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = secondary ? TextSecondary : Text,
        Font = font ?? BaseFont,
        BackColor = Color.Transparent,
    };

    public static void StyleButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = ControlHover;
        button.FlatAppearance.MouseDownBackColor = ControlPressed;
        button.BackColor = ControlBack;
        button.ForeColor = Text;
        button.Font = BaseFont;
        button.Cursor = Cursors.Hand;
        button.AutoSize = true;
        button.Padding = new Padding(10, 3, 10, 3);
        button.UseVisualStyleBackColor = false;
    }

    /// <summary>Dark drop-down list: the closed box and the items are drawn by us.</summary>
    public static void StyleCombo(ComboBox combo)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.FlatStyle = FlatStyle.Flat;
        combo.BackColor = ControlBack;
        combo.ForeColor = Text;
        combo.Font = BaseFont;
        combo.DrawMode = DrawMode.OwnerDrawFixed;
        combo.ItemHeight = combo.Font.Height + 8;
        combo.DrawItem += (_, e) =>
        {
            bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var background = new SolidBrush(selected ? AccentDim : ControlBack))
            {
                e.Graphics.FillRectangle(background, e.Bounds);
            }

            if (e.Index >= 0)
            {
                var bounds = Rectangle.FromLTRB(e.Bounds.Left + 6, e.Bounds.Top, e.Bounds.Right - 2, e.Bounds.Bottom);
                TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font, bounds,
                    combo.Enabled ? Text : TextDisabled,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        };
        combo.HandleCreated += (_, _) => SetWindowTheme(combo.Handle, "DarkMode_CFD", null);
    }

    /// <summary>Dark title bar (Windows 10 20H1 and later; older versions ignore it).</summary>
    public static void UseDarkTitleBar(Form form)
    {
        int on = 1;
        if (DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)) != 0)
        {
            DwmSetWindowAttribute(form.Handle, 19, ref on, sizeof(int)); // Windows 10 before 20H1
        }
    }

    /// <summary>Dark scroll bars for a scrollable control (Windows 10 1809 and later).</summary>
    public static void UseDarkScrollBars(Control control)
    {
        if (control.IsHandleCreated)
        {
            SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
        }

        control.HandleCreated += (_, _) => SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string? appName, string? idList);
}
