using System.Drawing.Drawing2D;

namespace MyLifeCamController.Ui;

/// <summary>A panel with a rounded, slightly lighter background. Children inherit <see cref="Theme.Surface"/>.</summary>
internal sealed class Card : Panel
{
    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Dock = DockStyle.Fill;
        Padding = new Padding(LogicalToDeviceUnits(14), LogicalToDeviceUnits(10), LogicalToDeviceUnits(14), LogicalToDeviceUnits(12));
        Margin = new Padding(LogicalToDeviceUnits(6));
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), LogicalToDeviceUnits(10));
        using (var fill = new SolidBrush(BackColor))
        {
            g.FillPath(fill, path);
        }

        using var pen = new Pen(Theme.Border);
        g.DrawPath(pen, path);
    }
}
