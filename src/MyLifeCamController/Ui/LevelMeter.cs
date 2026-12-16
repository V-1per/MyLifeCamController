using System.Drawing.Drawing2D;

namespace MyLifeCamController.Ui;

/// <summary>Horizontal input-level bar. Fed with peak values (0–1), shown on a -60…0 dB scale.</summary>
internal sealed class LevelMeter : Control
{
    private float _level; // 0..1 of the bar width

    public LevelMeter()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = LogicalToDeviceUnits(20);
    }

    /// <summary>Adds a new peak. The bar jumps up at once and falls back slowly, like a VU meter.</summary>
    public void Push(float peak)
    {
        float db = peak <= 0.000_001f ? -60f : 20f * MathF.Log10(peak);
        float target = Math.Clamp((db + 60f) / 60f, 0f, 1f);
        _level = target >= _level ? target : Math.Max(target, _level - 0.04f);
        Invalidate();
    }

    public void Clear()
    {
        _level = 0;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float height = LogicalToDeviceUnits(6);
        int margin = LogicalToDeviceUnits(11); // lines up with the slider track above
        var track = new RectangleF(margin, (Height - height) / 2f, Math.Max(1, Width - margin * 2), height);
        using (var brush = new SolidBrush(Theme.Track))
        using (var path = Theme.RoundedRect(track, height / 2))
        {
            g.FillPath(brush, path);
        }

        if (_level > 0.005f && Enabled)
        {
            var fill = track with { Width = track.Width * _level };
            using var brush = new SolidBrush(_level > 0.92f ? Theme.Warning : Theme.Good);
            using var path = Theme.RoundedRect(fill, height / 2);
            g.FillPath(brush, path);
        }
    }
}
