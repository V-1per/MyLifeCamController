using MyLifeCamController.Core.Camera;
using MyLifeCamController.Ui;

namespace MyLifeCamController;

/// <summary>One line of the panel: name, slider, value and an "Auto" switch.</summary>
internal sealed class PropertyRow : UserControl
{
    private readonly FlatSlider _slider;
    private readonly Label _value;
    private readonly ToggleSwitch _auto;
    private bool _updating;

    public CameraProperty Property { get; }

    /// <summary>Raised only for changes made by the user, never by <see cref="ShowValue"/>.</summary>
    public event EventHandler<PropertyValue>? UserChanged;

    /// <summary>True while the user is holding the slider, so live refreshes don't fight them.</summary>
    public bool IsInteracting => _slider.IsDragging;

    public bool IsAuto => _auto.Checked;

    public PropertyRow(CameraProperty property)
    {
        Property = property;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.BaseFont;
        Height = LogicalToDeviceUnits(38);
        Margin = new Padding(0);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.Surface,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(130)));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(70)));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(82)));

        var name = new Label
        {
            Text = property.Definition.DisplayName,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            ForeColor = Theme.Text,
        };

        _slider = new FlatSlider
        {
            Dock = DockStyle.Fill,
            Minimum = property.Min,
            Maximum = property.Max,
            SmallChange = property.Step,
            LargeChange = Math.Max(property.Step, (property.Max - property.Min) / 10),
        };
        _slider.ValueChanged += (_, _) => OnSliderChanged();

        _value = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
        };

        _auto = new ToggleSwitch
        {
            Text = "Auto",
            AutoSize = false,
            Dock = DockStyle.Fill,
            Enabled = property.SupportsAuto,
            Visible = property.SupportsAuto,
            Margin = new Padding(LogicalToDeviceUnits(12), 0, 0, 0),
        };
        _auto.CheckedChanged += (_, _) => OnAutoChanged();

        layout.Controls.Add(name, 0, 0);
        layout.Controls.Add(_slider, 1, 0);
        layout.Controls.Add(_value, 2, 0);
        layout.Controls.Add(_auto, 3, 0);
        Controls.Add(layout);
    }

    /// <summary>Displays a value read from the camera without raising <see cref="UserChanged"/>.</summary>
    public void ShowValue(PropertyValue value)
    {
        _updating = true;
        try
        {
            _slider.Value = value.Value;
            _auto.Checked = value.Auto && Property.SupportsAuto;
            UpdateVisuals();
        }
        finally
        {
            _updating = false;
        }
    }

    private void OnSliderChanged()
    {
        int snapped = PropertyMath.Snap(_slider.Value, Property.Min, Property.Max, Property.Step);
        if (snapped != _slider.Value)
        {
            _slider.Value = snapped; // re-enters with the snapped value
            return;
        }

        UpdateVisuals();
        if (!_updating)
        {
            UserChanged?.Invoke(this, new PropertyValue(_slider.Value, false));
        }
    }

    private void OnAutoChanged()
    {
        UpdateVisuals();
        if (!_updating)
        {
            UserChanged?.Invoke(this, new PropertyValue(_slider.Value, _auto.Checked));
        }
    }

    private void UpdateVisuals()
    {
        _value.Text = PropertyMath.Format(Property.Definition, _slider.Value);
        // In auto mode the slider only shows what the camera is doing.
        _slider.Enabled = !_auto.Checked;
        _value.ForeColor = _auto.Checked ? Theme.TextSecondary : Theme.Text;
    }
}
