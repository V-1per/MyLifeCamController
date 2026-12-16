using MyLifeCamController.Core;
using MyLifeCamController.Core.Audio;
using MyLifeCamController.Core.Settings;
using MyLifeCamController.Ui;

namespace MyLifeCamController;

/// <summary>Microphone card: pick a microphone, set its volume, mute it and see the input level.</summary>
internal sealed class MicrophonePanel : UserControl
{
    private readonly ComboBox _devices = new() { Dock = DockStyle.Fill };
    private readonly ToggleSwitch _mute = new() { Text = Lang.T("Silenciar", "Mute"), Anchor = AnchorStyles.Right };
    private readonly FlatSlider _volume = new() { Minimum = 0, Maximum = 100, SmallChange = 1, LargeChange = 10, Dock = DockStyle.Fill };
    private readonly Label _volumeValue = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
    private readonly LevelMeter _meter = new() { Dock = DockStyle.Fill };
    private readonly Label _message = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly System.Windows.Forms.Timer _meterTimer = new() { Interval = 50 };

    private readonly AppSettings _settings;
    private readonly Action _scheduleSave;
    private MicrophoneSession? _session;
    private bool _updating;
    private bool _active = true;

    public MicrophonePanel(AppSettings settings, Action scheduleSave)
    {
        _settings = settings;
        _scheduleSave = scheduleSave;

        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.BaseFont;
        Dock = DockStyle.Fill;
        Theme.StyleCombo(_devices);
        _message.ForeColor = Theme.TextSecondary;
        _devices.Margin = new Padding(0, LogicalToDeviceUnits(4), 0, LogicalToDeviceUnits(6));
        _volume.Height = LogicalToDeviceUnits(30);
        _meter.Height = LogicalToDeviceUnits(22);
        _message.Height = LogicalToDeviceUnits(22);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 5, BackColor = Theme.Surface };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(64)));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < 5; i++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        var title = Theme.MakeLabel(Lang.T("Microfone", "Microphone"), font: Theme.CardTitleFont);
        title.Anchor = AnchorStyles.Left;
        grid.Controls.Add(title, 0, 0);
        grid.SetColumnSpan(title, 2);
        grid.Controls.Add(_mute, 2, 0);

        grid.Controls.Add(_devices, 0, 1);
        grid.SetColumnSpan(_devices, 3);

        var volumeLabel = Theme.MakeLabel(Lang.T("Volume", "Volume"));
        volumeLabel.Anchor = AnchorStyles.Left;
        grid.Controls.Add(volumeLabel, 0, 2);
        grid.Controls.Add(_volume, 1, 2);
        _volumeValue.MinimumSize = new Size(LogicalToDeviceUnits(52), 0);
        grid.Controls.Add(_volumeValue, 2, 2);

        var levelLabel = Theme.MakeLabel(Lang.T("Nível", "Level"));
        levelLabel.Anchor = AnchorStyles.Left;
        grid.Controls.Add(levelLabel, 0, 3);
        grid.Controls.Add(_meter, 1, 3);
        grid.SetColumnSpan(_meter, 2);

        grid.Controls.Add(_message, 0, 4);
        grid.SetColumnSpan(_message, 3);
        Controls.Add(grid);

        _devices.SelectedIndexChanged += (_, _) => OpenSelected();
        _devices.SelectionChangeCommitted += (_, _) => RememberChoice();
        _volume.ValueChanged += (_, _) => OnVolumeChanged();
        _mute.CheckedChanged += (_, _) => OnMuteChanged();
        _meterTimer.Tick += (_, _) => UpdateMeter();
        UpdateEnabled();
    }

    /// <summary>Lists the microphones and opens the saved one, otherwise the camera's own, otherwise the Windows default.</summary>
    public void LoadDevices(string? cameraName)
    {
        CloseSession();
        _devices.Items.Clear();

        IReadOnlyList<MicrophoneInfo> microphones;
        try
        {
            microphones = MicrophoneInfo.ListActive();
        }
        catch (Exception ex)
        {
            ShowMessage(Lang.T($"Erro a listar microfones: {ex.Message}", $"Error listing microphones: {ex.Message}"));
            microphones = [];
        }

        foreach (var microphone in microphones)
        {
            _devices.Items.Add(microphone);
        }

        if (microphones.Count == 0)
        {
            ShowMessage(Lang.T("Nenhum microfone encontrado.", "No microphone found."));
            UpdateEnabled();
            return;
        }

        string? defaultId = SafeDefaultId();
        var preferred = microphones.FirstOrDefault(m => string.Equals(m.Id, _settings.LastMicrophone, StringComparison.OrdinalIgnoreCase))
                        ?? MicrophoneMatcher.FindForCamera(microphones, cameraName)
                        ?? microphones.FirstOrDefault(m => m.Id == defaultId)
                        ?? microphones[0];
        _devices.SelectedItem = preferred; // triggers OpenSelected
    }

    /// <summary>False while the window is minimized: stops the level meter so the microphone isn't kept open.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        if (active)
        {
            StartMeter();
        }
        else
        {
            StopMeter();
        }
    }

    /// <summary>Reads volume and mute from Windows (they can also be changed in Settings or by other apps).</summary>
    public void RefreshValues()
    {
        if (_session == null)
        {
            return;
        }

        _updating = true;
        try
        {
            if (!_volume.IsDragging)
            {
                _volume.Value = _session.VolumePercent;
            }

            _mute.Checked = _session.Muted;
        }
        catch (Exception)
        {
            CloseSession();
            UpdateEnabled();
            ShowMessage(Lang.T("Perdi a ligação ao microfone. Carrega em \"Atualizar\".", "Lost the connection to the microphone. Click \"Refresh\"."));
            return;
        }
        finally
        {
            _updating = false;
        }

        UpdateValueLabel();
    }

    private void OpenSelected()
    {
        CloseSession();
        if (_devices.SelectedItem is not MicrophoneInfo microphone)
        {
            UpdateEnabled();
            return;
        }

        try
        {
            _session = new MicrophoneSession(microphone);
        }
        catch (Exception ex)
        {
            ShowMessage(Lang.T($"Não foi possível abrir \"{microphone.Name}\": {ex.Message}", $"Could not open \"{microphone.Name}\": {ex.Message}"));
            UpdateEnabled();
            return;
        }

        ShowMessage(null);
        if (_settings.Microphones.TryGetValue(microphone.Id, out var saved))
        {
            saved.Name = microphone.Name;
            try
            {
                _session.Apply(saved);
            }
            catch (Exception ex)
            {
                ShowMessage(Lang.T($"Não consegui aplicar as definições guardadas: {ex.Message}", $"Couldn't apply the saved settings: {ex.Message}"));
            }
        }

        UpdateEnabled();
        RefreshValues();
        StartMeter();
    }

    private void RememberChoice()
    {
        if (_devices.SelectedItem is MicrophoneInfo microphone)
        {
            _settings.LastMicrophone = microphone.Id;
            _scheduleSave();
        }
    }

    private void OnVolumeChanged()
    {
        UpdateValueLabel();
        if (_updating || _session == null)
        {
            return;
        }

        try
        {
            _session.VolumePercent = _volume.Value;
        }
        catch (Exception ex)
        {
            ShowMessage(Lang.T($"O Windows recusou o volume ({ex.Message}).", $"Windows rejected the volume ({ex.Message})."));
            return;
        }

        Saved().Volume = _volume.Value;
        _scheduleSave();
    }

    private void OnMuteChanged()
    {
        UpdateValueLabel();
        if (_updating || _session == null)
        {
            return;
        }

        try
        {
            _session.Muted = _mute.Checked;
        }
        catch (Exception ex)
        {
            ShowMessage(Lang.T($"O Windows recusou silenciar ({ex.Message}).", $"Windows rejected the mute change ({ex.Message})."));
            return;
        }

        Saved().Muted = _mute.Checked;
        _scheduleSave();
    }

    private MicrophoneSetting Saved()
    {
        var device = _session!.Device;
        if (!_settings.Microphones.TryGetValue(device.Id, out var saved))
        {
            saved = new MicrophoneSetting();
            _settings.Microphones[device.Id] = saved;
        }

        saved.Name = device.Name;
        return saved;
    }

    private void StartMeter()
    {
        if (!_active || _session == null || _session.IsMetering)
        {
            return;
        }

        try
        {
            _session.StartMeter();
            _meterTimer.Start();
        }
        catch (UnauthorizedAccessException)
        {
            ShowMessage(Lang.T("O Windows não deixa ver o nível (Privacidade > Microfone). O volume funciona.", "Windows blocks the level meter (Privacy > Microphone). Volume still works."));
        }
        catch (Exception ex)
        {
            ShowMessage(Lang.T($"Medidor de nível indisponível: {ex.Message}", $"Level meter unavailable: {ex.Message}"));
        }
    }

    private void StopMeter()
    {
        _meterTimer.Stop();
        _session?.StopMeter();
        _meter.Clear();
    }

    private void UpdateMeter()
    {
        if (_session == null || !_session.IsMetering)
        {
            _meterTimer.Stop();
            return;
        }

        _meter.Push(_session.ReadPeak());
    }

    private void CloseSession()
    {
        StopMeter();
        _session?.Dispose();
        _session = null;
    }

    private void UpdateEnabled()
    {
        bool open = _session != null;
        _volume.Enabled = open;
        _mute.Enabled = open;
        _meter.Enabled = open;
        if (!open)
        {
            _volumeValue.Text = string.Empty;
        }
    }

    private void UpdateValueLabel()
    {
        if (_session == null)
        {
            return;
        }

        _volumeValue.Text = $"{_volume.Value} %";
        _volumeValue.ForeColor = _mute.Checked ? Theme.TextSecondary : Theme.Text;
    }

    private void ShowMessage(string? text) => _message.Text = text ?? string.Empty;

    private static string? SafeDefaultId()
    {
        try
        {
            return MicrophoneInfo.DefaultId();
        }
        catch (Exception)
        {
            return null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CloseSession();
            _meterTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
