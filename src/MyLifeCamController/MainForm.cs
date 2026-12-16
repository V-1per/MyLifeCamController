using System.Diagnostics;
using MyLifeCamController.Core;
using MyLifeCamController.Core.Camera;
using MyLifeCamController.Core.Settings;
using MyLifeCamController.Ui;

namespace MyLifeCamController;

internal sealed class MainForm : Form
{
    private readonly ComboBox _devices = new() { Width = 300 };
    private readonly Button _refresh = new() { Text = Lang.T("Atualizar", "Refresh") };
    private readonly Panel _previewHost = new() { Dock = DockStyle.Fill, BackColor = Color.Black };
    private readonly Label _previewStatus = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = Color.Gainsboro,
        BackColor = Color.Black,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 11f),
    };
    private readonly ToggleSwitch _previewToggle = new() { Text = Lang.T("Mostrar", "Show"), Checked = true, Anchor = AnchorStyles.Right };
    private readonly FlowLayoutPanel _rowsPanel = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Theme.Surface,
        Padding = new Padding(0, 0, 4, 0),
    };
    private readonly Button _reset = new() { Text = Lang.T("Repor predefinições", "Reset to defaults") };
    private readonly Button _driverDialog = new() { Text = Lang.T("Definições do driver…", "Driver settings…") };
    private readonly ComboBox _startup = new() { Width = 290 };
    private readonly ComboBox _language = new() { Width = 110, Items = { "Português", "English" } };
    private readonly Label _status = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly MicrophonePanel _microphone;

    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 700 };
    private readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 800 };
    private readonly System.Windows.Forms.Timer _retryTimer = new() { Interval = 3000 };
    private readonly List<PropertyRow> _rows = [];

    private readonly AppSettings _settings = SettingsStore.Load(SettingsStore.DefaultPath);
    private int _retriesLeft;
    private bool _updatingStartup;
    private FormWindowState _lastWindowState;
    private CameraSession? _session;
    private PreviewGraph? _preview;

    public MainForm(bool startMinimized = false)
    {
        _microphone = new MicrophonePanel(_settings, ScheduleSave);

        Text = "My LifeCam Controller";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(LogicalToDeviceUnits(1200), LogicalToDeviceUnits(720));
        MinimumSize = new Size(LogicalToDeviceUnits(960), LogicalToDeviceUnits(600));
        Font = Theme.BaseFont;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;

        Theme.StyleCombo(_devices);
        Theme.StyleCombo(_startup);
        Theme.StyleCombo(_language);
        Theme.StyleButton(_refresh);
        Theme.StyleButton(_reset);
        Theme.StyleButton(_driverDialog);
        _status.ForeColor = Theme.TextSecondary;
        // Same order as StartupMode: Off, ApplySettings, OpenMinimized.
        _startup.Items.AddRange(new object[]
        {
            Lang.T("Não fazer nada", "Do nothing"),
            Lang.T("Aplicar as minhas definições (sem janela)", "Apply my settings (no window)"),
            Lang.T("Abrir esta app (minimizada)", "Open this app (minimized)"),
        });

        BuildLayout();

        _refresh.Click += (_, _) => LoadDevices();
        _devices.SelectedIndexChanged += (_, _) => OpenSelectedDevice();
        _previewToggle.CheckedChanged += (_, _) => RestartPreview();
        _previewHost.Resize += (_, _) => _preview?.Resize(_previewHost.ClientSize.Width, _previewHost.ClientSize.Height);
        _rowsPanel.Resize += (_, _) => LayoutRows();
        _reset.Click += (_, _) => ResetToDefaults();
        _driverDialog.Click += (_, _) => ShowDriverDialog();
        _refreshTimer.Tick += (_, _) => RefreshValues();
        _saveTimer.Tick += (_, _) => SaveNow();
        _retryTimer.Tick += (_, _) =>
        {
            _retryTimer.Stop();
            LoadDevices();
        };

        _updatingStartup = true;
        _startup.SelectedIndex = (int)SafeGetStartupMode();
        _updatingStartup = false;
        _startup.SelectedIndexChanged += (_, _) => ChangeStartup();

        _language.SelectedIndex = Lang.IsPortuguese ? 0 : 1;
        _language.SelectedIndexChanged += (_, _) => ChangeLanguage();

        if (startMinimized)
        {
            // Opened at Windows sign-in: the camera may take a few seconds to appear.
            WindowState = FormWindowState.Minimized;
            _retriesLeft = 10;
            _microphone.SetActive(false);
        }

        _lastWindowState = WindowState;
        Resize += (_, _) => OnWindowStateMaybeChanged();
        Shown += (_, _) => LoadDevices();
        FormClosing += (_, _) => CloseDevice();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.UseDarkTitleBar(this);
    }

    private void BuildLayout()
    {
        int gap = LogicalToDeviceUnits(6);

        // Header: title and camera picker on the left, language on the right.
        var language = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Theme.Background };
        language.Controls.Add(CenteredLabel(Lang.T("Idioma", "Language"), secondary: true));
        language.Controls.Add(_language);

        var picker = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Theme.Background };
        var title = Theme.MakeLabel("My LifeCam Controller", font: Theme.TitleFont);
        title.Margin = new Padding(0, 0, LogicalToDeviceUnits(28), 0);
        picker.Controls.Add(title);
        picker.Controls.Add(CenteredLabel(Lang.T("Câmara", "Camera"), secondary: true));
        picker.Controls.Add(_devices);
        picker.Controls.Add(_refresh);
        _devices.Margin = new Padding(gap, LogicalToDeviceUnits(5), gap, 0);
        _language.Margin = new Padding(gap, LogicalToDeviceUnits(5), 0, 0);
        _refresh.Margin = new Padding(0, LogicalToDeviceUnits(3), 0, 0);

        var header = new Panel { Dock = DockStyle.Fill, Height = LogicalToDeviceUnits(46), Padding = new Padding(gap, gap, gap, 0), BackColor = Theme.Background };
        // WinForms docks the last-added control first: the language box takes the right edge, the picker fills the rest.
        header.Controls.Add(picker);
        header.Controls.Add(language);

        // Preview card.
        _previewHost.Controls.Add(_previewStatus);
        var previewGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Surface };
        previewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        previewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        previewGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var previewTitle = Theme.MakeLabel(Lang.T("Pré-visualização", "Preview"), font: Theme.CardTitleFont);
        previewTitle.Anchor = AnchorStyles.Left;
        previewGrid.Controls.Add(previewTitle, 0, 0);
        previewGrid.Controls.Add(_previewToggle, 1, 0);
        _previewHost.Margin = new Padding(0, gap, 0, 0);
        previewGrid.Controls.Add(_previewHost, 0, 1);
        previewGrid.SetColumnSpan(_previewHost, 2);
        var previewCard = new Card();
        previewCard.Controls.Add(previewGrid);

        var microphoneCard = new Card();
        microphoneCard.Controls.Add(_microphone);

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, BackColor = Theme.Background };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(214)));
        left.Controls.Add(previewCard, 0, 0);
        left.Controls.Add(microphoneCard, 0, 1);

        // Camera controls card.
        var controlsGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Surface };
        controlsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controlsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        controlsGrid.Controls.Add(Theme.MakeLabel(Lang.T("Controlos da câmara", "Camera controls"), font: Theme.CardTitleFont), 0, 0);
        controlsGrid.Controls.Add(_rowsPanel, 0, 1);
        Theme.UseDarkScrollBars(_rowsPanel);
        var controlsCard = new Card();
        controlsCard.Controls.Add(controlsGrid);

        // Footer: actions on the left, status in the middle, startup choice on the right.
        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, BackColor = Theme.Background };
        actions.Controls.Add(_reset);
        actions.Controls.Add(_driverDialog);

        var startup = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, BackColor = Theme.Background };
        startup.Controls.Add(CenteredLabel(Lang.T("Ao iniciar o Windows", "When Windows starts"), secondary: true));
        startup.Controls.Add(_startup);
        _startup.Margin = new Padding(gap, LogicalToDeviceUnits(4), 0, 0);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1, Padding = new Padding(gap, 0, gap, gap), BackColor = Theme.Background };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(actions, 0, 0);
        footer.Controls.Add(_status, 1, 0);
        footer.Controls.Add(startup, 2, 0);
        _status.Margin = new Padding(LogicalToDeviceUnits(12), 0, LogicalToDeviceUnits(12), 0);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(gap), BackColor = Theme.Background };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(52)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(header, 0, 0);
        root.SetColumnSpan(header, 2);
        root.Controls.Add(left, 0, 1);
        root.Controls.Add(controlsCard, 1, 1);
        root.Controls.Add(footer, 0, 2);
        root.SetColumnSpan(footer, 2);
        Controls.Add(root);
    }

    private Label CenteredLabel(string text, bool secondary = false)
    {
        var label = Theme.MakeLabel(text, secondary);
        label.Margin = new Padding(LogicalToDeviceUnits(6), LogicalToDeviceUnits(9), 0, 0);
        return label;
    }

    // ---------- Devices ----------

    private void LoadDevices()
    {
        CloseDevice();
        _devices.Items.Clear();

        IReadOnlyList<CameraDeviceInfo> devices;
        try
        {
            devices = CameraDeviceInfo.ListConnected();
        }
        catch (Exception ex)
        {
            ShowStatus(Lang.T($"Erro a listar câmaras: {ex.Message}", $"Error listing cameras: {ex.Message}"));
            devices = [];
        }

        foreach (var d in devices)
        {
            _devices.Items.Add(d);
        }

        if (devices.Count == 0)
        {
            _previewStatus.Text = Lang.T("Nenhuma câmara encontrada.\nLiga a câmara e carrega em \"Atualizar\".", "No camera found.\nConnect the camera and click \"Refresh\".");
            UpdateButtons();
            _microphone.LoadDevices(null);
            if (_retriesLeft > 0)
            {
                _retriesLeft--;
                _retryTimer.Start();
            }

            return;
        }

        _retriesLeft = 0;

        // Last used camera, otherwise the first physical one (virtual cams have no device path).
        var preferred = devices.FirstOrDefault(d => string.Equals(d.SettingsKey, _settings.LastDevice, StringComparison.OrdinalIgnoreCase))
                        ?? devices.FirstOrDefault(d => !string.IsNullOrEmpty(d.DevicePath))
                        ?? devices[0];
        _devices.SelectedItem = preferred; // triggers OpenSelectedDevice
        _microphone.LoadDevices(preferred.Name);
    }

    private void OpenSelectedDevice()
    {
        CloseDevice();
        if (_devices.SelectedItem is not CameraDeviceInfo device)
        {
            return;
        }

        try
        {
            _session = new CameraSession(device);
        }
        catch (Exception ex)
        {
            _previewStatus.Text = Lang.T($"Não foi possível abrir \"{device.Name}\".\n{ex.Message}", $"Could not open \"{device.Name}\".\n{ex.Message}");
            UpdateButtons();
            return;
        }

        _settings.LastDevice = device.SettingsKey;
        var saved = _settings.GetOrCreate(device);
        if (saved.Properties.Count > 0)
        {
            int n = SettingsApplier.Apply(SettingsApplier.For(_session), saved);
            ShowStatus(Lang.T($"{n} definição(ões) guardada(s) aplicada(s).", $"{n} saved setting(s) applied."));
        }

        BuildRows();
        RefreshValues(force: true);
        RestartPreview();
        _refreshTimer.Start();
        UpdateButtons();
        ScheduleSave();
    }

    private void CloseDevice()
    {
        _refreshTimer.Stop();
        StopPreview();
        _session?.Dispose();
        _session = null;
        foreach (var control in _rowsPanel.Controls.Cast<Control>().ToList())
        {
            control.Dispose(); // also removes it from the panel
        }

        _rows.Clear();
        if (_saveTimer.Enabled)
        {
            SaveNow();
        }
    }

    // ---------- Property rows ----------

    private void BuildRows()
    {
        _rowsPanel.SuspendLayout();
        PropertyGroup? currentGroup = null;
        foreach (var property in _session!.Properties)
        {
            if (property.Definition.Group != currentGroup)
            {
                currentGroup = property.Definition.Group;
                var section = Theme.MakeLabel(
                    (currentGroup == PropertyGroup.Camera ? Lang.T("Câmara", "Camera") : Lang.T("Imagem", "Image")).ToUpperInvariant(),
                    secondary: true,
                    font: Theme.SectionFont);
                section.Margin = new Padding(0, LogicalToDeviceUnits(_rowsPanel.Controls.Count == 0 ? 8 : 18), 0, LogicalToDeviceUnits(2));
                _rowsPanel.Controls.Add(section);
            }

            var row = new PropertyRow(property);
            row.UserChanged += OnRowChanged;
            _rows.Add(row);
            _rowsPanel.Controls.Add(row);
        }

        if (_session.Properties.Count == 0)
        {
            _rowsPanel.Controls.Add(Theme.MakeLabel(Lang.T("Esta câmara não expõe controlos.", "This camera exposes no controls."), secondary: true));
        }

        LayoutRows();
        _rowsPanel.ResumeLayout();
    }

    private void LayoutRows()
    {
        int width = _rowsPanel.ClientSize.Width - _rowsPanel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
        foreach (var row in _rows)
        {
            row.Width = Math.Max(LogicalToDeviceUnits(300), width);
        }
    }

    private void OnRowChanged(object? sender, PropertyValue value)
    {
        if (_session == null || sender is not PropertyRow row)
        {
            return;
        }

        try
        {
            _session.Set(row.Property, value);
        }
        catch (Exception ex)
        {
            ShowStatus(Lang.T($"{row.Property.Definition.DisplayName}: a câmara recusou o valor ({ex.Message}).", $"{row.Property.Definition.DisplayName}: the camera rejected the value ({ex.Message})."));
            return;
        }

        var saved = _settings.GetOrCreate(_session.Device);
        saved.Properties[row.Property.Key] = new PropertySetting { Value = value.Value, Auto = value.Auto };
        ScheduleSave();

        if (row.Property.Definition.Name == "Focus" && !value.Auto)
        {
            ShowStatus(Lang.T("Foco fixo. Fica guardado para a próxima vez.", "Focus locked. It's saved for next time."));
        }
    }

    /// <summary>Reads current values from the camera (shows what Auto is doing, or changes by other apps).</summary>
    private void RefreshValues(bool force = false)
    {
        _microphone.RefreshValues();
        if (_session == null)
        {
            return;
        }

        foreach (var row in _rows)
        {
            if (!force && (row.IsInteracting || row.ContainsFocus && !row.IsAuto))
            {
                continue;
            }

            try
            {
                row.ShowValue(_session.Get(row.Property));
            }
            catch (Exception)
            {
                // Camera unplugged: stop polling and let the user refresh the list.
                _refreshTimer.Stop();
                ShowStatus(Lang.T("Perdi a ligação à câmara. Carrega em \"Atualizar\".", "Lost the connection to the camera. Click \"Refresh\"."));
                return;
            }
        }
    }

    private void ResetToDefaults()
    {
        if (_session == null)
        {
            return;
        }

        try
        {
            _session.ResetToDefaults();
        }
        catch (Exception ex)
        {
            ShowStatus(Lang.T($"Erro a repor: {ex.Message}", $"Error resetting: {ex.Message}"));
        }

        _settings.GetOrCreate(_session.Device).Properties.Clear();
        ScheduleSave();
        RefreshValues(force: true);
        ShowStatus(Lang.T("Predefinições repostas.", "Defaults restored."));
    }

    private void ShowDriverDialog()
    {
        if (_session == null)
        {
            return;
        }

        _refreshTimer.Stop();
        try
        {
            if (!_session.ShowDriverDialog(Handle))
            {
                ShowStatus(Lang.T("Esta câmara não tem janela de definições do driver.", "This camera has no driver settings window."));
            }
        }
        finally
        {
            RefreshValues(force: true);
            _refreshTimer.Start();
        }
    }

    // ---------- Preview ----------

    private void RestartPreview()
    {
        StopPreview();
        if (_session == null)
        {
            return;
        }

        if (!_previewToggle.Checked)
        {
            _previewStatus.Text = Lang.T("Pré-visualização desligada.", "Preview off.");
            _previewStatus.Visible = true;
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            // Don't keep the camera streaming while nobody is looking.
            _previewStatus.Text = Lang.T("Pré-visualização em pausa.", "Preview paused.");
            _previewStatus.Visible = true;
            return;
        }

        try
        {
            _preview = new PreviewGraph(_session, _previewHost.Handle);
            _preview.Resize(_previewHost.ClientSize.Width, _previewHost.ClientSize.Height);
            _previewStatus.Visible = false;
        }
        catch (PreviewUnavailableException ex)
        {
            _previewStatus.Text = ex.CameraBusy
                ? Lang.T("A câmara está a ser usada por outra app (ex.: browser, Discord).\nOs controlos continuam a funcionar.", "The camera is being used by another app (e.g. a browser or Discord).\nThe controls still work.")
                : ex.Message + Lang.T("\nOs controlos continuam a funcionar.", "\nThe controls still work.");
            _previewStatus.Visible = true;
        }
        catch (Exception ex)
        {
            _previewStatus.Text = Lang.T($"Pré-visualização indisponível: {ex.Message}\nOs controlos continuam a funcionar.", $"Preview unavailable: {ex.Message}\nThe controls still work.");
            _previewStatus.Visible = true;
        }
    }

    private void StopPreview()
    {
        _preview?.Dispose();
        _preview = null;
        _previewStatus.Visible = true;
    }

    private void OnWindowStateMaybeChanged()
    {
        if (WindowState == _lastWindowState)
        {
            return;
        }

        bool wasMinimized = _lastWindowState == FormWindowState.Minimized;
        _lastWindowState = WindowState;
        if (WindowState == FormWindowState.Minimized)
        {
            StopPreview();
            _previewStatus.Text = Lang.T("Pré-visualização em pausa.", "Preview paused.");
            _microphone.SetActive(false);
        }
        else if (wasMinimized)
        {
            RestartPreview();
            _microphone.SetActive(true);
        }
    }

    // ---------- Settings & startup ----------

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void ChangeLanguage()
    {
        bool portuguese = _language.SelectedIndex == 0;
        if (portuguese == Lang.IsPortuguese)
        {
            return;
        }

        _settings.Language = portuguese ? "pt" : "en";
        SaveNow();

        // The whole window is built in the chosen language, so restart to rebuild it.
        // Close first (releases the camera), then start a new copy without --minimized.
        Program.ReleaseInstanceLock();
        Application.Exit();
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false });
    }

    private void SaveNow()
    {
        _saveTimer.Stop();
        try
        {
            SettingsStore.Save(_settings, SettingsStore.DefaultPath);
        }
        catch (Exception ex)
        {
            ShowStatus(Lang.T($"Não consegui guardar as definições: {ex.Message}", $"Couldn't save the settings: {ex.Message}"));
        }
    }

    private static StartupMode SafeGetStartupMode()
    {
        try
        {
            return StartupRegistration.GetMode();
        }
        catch (Exception)
        {
            return StartupMode.Off;
        }
    }

    private void ChangeStartup()
    {
        if (_updatingStartup)
        {
            return;
        }

        var mode = (StartupMode)_startup.SelectedIndex;
        try
        {
            StartupRegistration.SetMode(mode);
            ShowStatus(mode switch
            {
                StartupMode.ApplySettings => Lang.T("As tuas definições vão ser aplicadas sempre que entrares no Windows.", "Your settings will be applied every time you sign in to Windows."),
                StartupMode.OpenMinimized => Lang.T("A app vai abrir minimizada sempre que entrares no Windows, e aplica as tuas definições.", "The app will open minimized every time you sign in to Windows, and apply your settings."),
                _ => Lang.T("Já não faz nada ao iniciar o Windows.", "Nothing happens when Windows starts any more."),
            });
        }
        catch (Exception ex)
        {
            ShowStatus(Lang.T($"Erro ao alterar o arranque: {ex.Message}", $"Error changing the startup setting: {ex.Message}"));
            _updatingStartup = true;
            _startup.SelectedIndex = (int)SafeGetStartupMode();
            _updatingStartup = false;
        }
    }

    private void UpdateButtons()
    {
        bool open = _session != null;
        _reset.Enabled = open;
        _driverDialog.Enabled = open;
    }

    private void ShowStatus(string text) => _status.Text = text;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Dispose();
            _saveTimer.Dispose();
            _retryTimer.Dispose();
            _session?.Dispose();
        }

        base.Dispose(disposing);
    }
}
