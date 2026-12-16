using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MyLifeCamController.Ui;

/// <summary>A flat slider drawn in the theme colours (replaces the old-looking TrackBar).</summary>
internal sealed class FlatSlider : Control
{
    private int _minimum;
    private int _maximum = 100;
    private int _value;
    private bool _hover;

    public FlatSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Height = LogicalToDeviceUnits(28);
    }

    /// <summary>Raised whenever <see cref="Value"/> changes, by the user or by code.</summary>
    public event EventHandler? ValueChanged;

    [DefaultValue(1)]
    public int SmallChange { get; set; } = 1;
    [DefaultValue(10)]
    public int LargeChange { get; set; } = 10;

    /// <summary>True while the user holds the mouse button on the slider.</summary>
    public bool IsDragging { get; private set; }

    [DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            if (_maximum < value)
            {
                _maximum = value;
            }

            Value = _value;
            Invalidate();
        }
    }

    [DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            _maximum = value;
            if (_minimum > value)
            {
                _minimum = value;
            }

            Value = _value;
            Invalidate();
        }
    }

    [DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            int clamped = Math.Clamp(value, _minimum, _maximum);
            if (clamped == _value)
            {
                return;
            }

            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private int KnobRadius => LogicalToDeviceUnits(8);

    private (int Left, int Right) TrackSpan()
    {
        int margin = KnobRadius + LogicalToDeviceUnits(3);
        return (margin, Math.Max(margin + 1, Width - margin));
    }

    private int XFromValue()
    {
        var (left, right) = TrackSpan();
        if (_maximum == _minimum)
        {
            return left;
        }

        return left + (int)Math.Round((double)(_value - _minimum) / (_maximum - _minimum) * (right - left));
    }

    private int ValueFromX(int x)
    {
        var (left, right) = TrackSpan();
        double fraction = Math.Clamp((double)(x - left) / (right - left), 0, 1);
        return _minimum + (int)Math.Round(fraction * (_maximum - _minimum));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        IsDragging = true;
        Value = ValueFromX(e.X);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (IsDragging)
        {
            Value = ValueFromX(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            IsDragging = false;
            Invalidate();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        IsDragging = false;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int small = Math.Max(1, SmallChange);
        int large = Math.Max(small, LargeChange);
        int? target = e.KeyCode switch
        {
            Keys.Left or Keys.Down => _value - small,
            Keys.Right or Keys.Up => _value + small,
            Keys.PageDown => _value - large,
            Keys.PageUp => _value + large,
            Keys.Home => _minimum,
            Keys.End => _maximum,
            _ => null,
        };

        if (target is int t)
        {
            Value = t;
            e.Handled = true;
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var (left, right) = TrackSpan();
        float cy = Height / 2f;
        float thickness = LogicalToDeviceUnits(4);
        int x = XFromValue();
        Color fillColor = Enabled ? Theme.Accent : Theme.TextDisabled;

        using (var track = new SolidBrush(Theme.Track))
        using (var path = Theme.RoundedRect(new RectangleF(left, cy - thickness / 2, right - left, thickness), thickness / 2))
        {
            g.FillPath(track, path);
        }

        if (x > left)
        {
            using var fill = new SolidBrush(fillColor);
            using var path = Theme.RoundedRect(new RectangleF(left, cy - thickness / 2, x - left, thickness), thickness / 2);
            g.FillPath(fill, path);
        }

        float radius = KnobRadius + (Enabled && (_hover || IsDragging) ? LogicalToDeviceUnits(1) : 0);
        var knob = new RectangleF(x - radius, cy - radius, radius * 2, radius * 2);
        using (var outer = new SolidBrush(Enabled ? Theme.Text : Theme.Track))
        {
            g.FillEllipse(outer, knob);
        }

        float inner = radius * 0.45f;
        using (var center = new SolidBrush(fillColor))
        {
            g.FillEllipse(center, x - inner, cy - inner, inner * 2, inner * 2);
        }

        if (Focused && ShowFocusCues)
        {
            using var ring = new Pen(Theme.Accent);
            g.DrawEllipse(ring, knob.X - 2, knob.Y - 2, knob.Width + 4, knob.Height + 4);
        }
    }
}
