using System.Drawing.Drawing2D;

namespace MyLifeCamController.Ui;

/// <summary>A CheckBox drawn as an on/off switch, with its text on the right.</summary>
internal sealed class ToggleSwitch : CheckBox
{
    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        ForeColor = Theme.Text;
        Font = Theme.BaseFont;
        AutoSize = true;
    }

    private Size SwitchSize => new(LogicalToDeviceUnits(34), LogicalToDeviceUnits(18));

    private int Gap => LogicalToDeviceUnits(8);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = SwitchSize;
        int textWidth = string.IsNullOrEmpty(Text) ? 0 : Gap + TextRenderer.MeasureText(Text, Font).Width;
        return new Size(size.Width + textWidth + 2, Math.Max(size.Height + LogicalToDeviceUnits(6), Font.Height + LogicalToDeviceUnits(6)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var size = SwitchSize;
        var rect = new RectangleF(1, (Height - size.Height) / 2f, size.Width, size.Height);
        bool on = Checked;
        Color track = !Enabled ? Theme.Track : on ? Theme.Accent : Theme.ControlBack;

        using (var path = Theme.RoundedRect(rect, size.Height / 2f))
        {
            using var fill = new SolidBrush(track);
            g.FillPath(fill, path);
            if (!on)
            {
                using var border = new Pen(Theme.Border);
                g.DrawPath(border, path);
            }
        }

        float pad = LogicalToDeviceUnits(3);
        float knob = size.Height - pad * 2;
        float knobX = on ? rect.Right - knob - pad : rect.X + pad;
        Color knobColor = on ? Theme.Background : Enabled ? Theme.TextSecondary : Theme.TextDisabled;
        using (var brush = new SolidBrush(knobColor))
        {
            g.FillEllipse(brush, knobX, rect.Y + pad, knob, knob);
        }

        if (!string.IsNullOrEmpty(Text))
        {
            int textX = size.Width + Gap;
            var textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? ForeColor : Theme.TextDisabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (Focused && ShowFocusCues)
        {
            using var ring = new Pen(Theme.Accent);
            using var path = Theme.RoundedRect(RectangleF.Inflate(rect, 2, 2), size.Height / 2f + 2);
            g.DrawPath(ring, path);
        }
    }
}
