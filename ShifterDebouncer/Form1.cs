using Vortice.DirectInput;
using Vortice.XInput;

namespace ShifterDebouncer;

public partial class Form1 : Form
{
    // ── Debounce setting ───────────────────────────────────────────────────────
    private int  _debounceMs;
    private bool _running;

    // ── Debounce engine + virtual output ──────────────────────────────────────
    // _outputButtons : state actually forwarded to the virtual controller.
    // _windowEnd     : TickCount64 when the debounce window expires per button (0 = no active window).
    private VirtualDevice? _virtualDevice;
    private bool[]         _outputButtons = [];
    private long[]         _windowEnd     = [];

    // ── Device management ──────────────────────────────────────────────────────
    private IDirectInput8?            _di;
    private IGameDevice?              _device;
    private readonly List<Func<IGameDevice>> _factories = [];

    // ── Polling timer (~60 Hz) ─────────────────────────────────────────────────
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };

    public Form1()
    {
        InitializeComponent();
        _timer.Tick += OnTimerTick;
    }

    // ── Initialisation ─────────────────────────────────────────────────────────

    private void Form1_Load(object sender, EventArgs e)
    {
        // Try to initialise DirectInput (gracefully degrade if unavailable)
        try { _di = DInput.DirectInput8Create(); }
        catch { /* DirectInput not available on this system */ }

        // Keep custom panels filling their scroll containers on resize
        panelBtnScroll.SizeChanged += (_, _) =>
        {
            buttonsPanel.Width = panelBtnScroll.ClientSize.Width;
            buttonsPanel.RecalcHeight();
        };
        panelAxesScroll.SizeChanged += (_, _) =>
        {
            axesPanel.Width = panelAxesScroll.ClientSize.Width;
            axesPanel.RecalcHeight();
        };

        RefreshDeviceList();
    }

    // ── Device enumeration ─────────────────────────────────────────────────────

    private void RefreshDeviceList()
    {
        cbDevices.Items.Clear();
        _factories.Clear();

        // ── DirectInput devices ──────────────────────────────────────────────
        if (_di is not null)
        {
            try
            {
                foreach (var inst in _di.GetDevices(DeviceClass.GameControl,
                                                    DeviceEnumerationFlags.AttachedOnly))
                {
                    var captured = inst;
                    cbDevices.Items.Add($"[DI] {captured.InstanceName}");
                    _factories.Add(() =>
                        new DirectInputGameDevice(_di, captured, Handle));
                }
            }
            catch { /* ignore individual DI errors */ }
        }

        // ── XInput controllers (slots 0-3) ───────────────────────────────────
        for (uint i = 0; i < 4; i++)
        {
            if (!XInput.GetState(i, out _)) continue;   // slot not connected

            uint idx = i;
            cbDevices.Items.Add($"[XI] Controller {idx + 1}");
            _factories.Add(() => new XInputGameDevice(idx));
        }

        if (cbDevices.Items.Count > 0)
            cbDevices.SelectedIndex = 0;
        else
            cbDevices.Items.Add("— Sin dispositivos detectados —");
    }

    // ── Device selection ───────────────────────────────────────────────────────

    private void cbDevices_SelectedIndexChanged(object sender, EventArgs e)
    {
        _timer.Stop();
        _device?.Dispose();
        _device = null;

        ResetDebounceState();
        buttonsPanel.ClearSelection();
        buttonsPanel.UpdateState([], []);
        axesPanel.UpdateState([]);

        int sel = cbDevices.SelectedIndex;
        if (sel < 0 || sel >= _factories.Count) return;

        try
        {
            _device = _factories[sel]();
            var st  = _device.GetState();
            buttonsPanel.UpdateState(st.Buttons, st.ButtonLabels);
            axesPanel.UpdateState(st.Axes);
            _timer.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo abrir el dispositivo:\n{ex.Message}",
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ── Polling tick ───────────────────────────────────────────────────────────

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_device is null) return;
        try
        {
            var st = _device.GetState();
            buttonsPanel.UpdateState(st.Buttons, st.ButtonLabels);
            axesPanel.UpdateState(st.Axes);

            if (_running)
                ProcessDebounce(st);
        }
        catch { /* device disconnected */ }
    }

    // ── Debounce engine ────────────────────────────────────────────────────────

    /// <summary>
    /// Computes the debounced output state and forwards it to the virtual controller.
    ///
    /// Algorithm (per monitored button):
    ///   • Rising edge  + window not active → accept press, open cooldown window.
    ///   • Rising edge  + window active     → ignore (suppresses bounce re-press).
    ///   • Falling edge (any)               → accept release, open cooldown window.
    ///   • No edge                          → keep current output unchanged.
    ///
    /// Release is always forwarded immediately so the button is never held pressed
    /// beyond the point where the physical button is actually released.
    /// Non-monitored buttons and all axes are forwarded unchanged.
    /// </summary>
    private void ProcessDebounce(DeviceState state)
    {
        bool[] physical = state.Buttons;

        if (_outputButtons.Length != physical.Length)
        {
            Array.Resize(ref _outputButtons, physical.Length);
            Array.Resize(ref _windowEnd,     physical.Length);
        }

        long now      = Environment.TickCount64;
        var  monitored = buttonsPanel.SelectedButtonIndices;

        for (int i = 0; i < physical.Length; i++)
        {
            if (monitored.Contains(i))
            {
                bool inWindow = now < _windowEnd[i];

                if (physical[i] && !_outputButtons[i] && !inWindow)
                {
                    // Rising edge outside cooldown: accept and open new window.
                    _outputButtons[i] = true;
                    _windowEnd[i]     = now + _debounceMs;
                }
                else if (!physical[i] && _outputButtons[i])
                {
                    // Falling edge: always accept release, open window to suppress release bounce.
                    _outputButtons[i] = false;
                    _windowEnd[i]     = now + _debounceMs;
                }
                // else: re-press within cooldown → ignored.
            }
            else
            {
                _outputButtons[i] = physical[i];   // not monitored: pass through unchanged
            }
        }

        _virtualDevice?.SendState(
            new DeviceState(_outputButtons, state.ButtonLabels, state.Axes),
            _device is XInputGameDevice);
    }

    // ── Start button ──────────────────────────────────────────────────────────

    private void BtnStart_Click(object sender, EventArgs e)
    {
        if (!_running)
        {
            if (!int.TryParse(txtDebounce.Text.Trim(), out int ms) || ms < 0)
            {
                ms = 0;
                txtDebounce.Text = "0";
            }
            _debounceMs = ms;

            try
            {
                _virtualDevice = new VirtualDevice();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"No se pudo crear el controlador virtual:\n{ex.Message}\n\n" +
                    "Asegúrate de que el driver ViGEmBus está instalado.\n" +
                    "Descárgalo en: https://github.com/nefarius/ViGEmBus/releases",
                    "Error ViGEm", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _running = true;
            btnStart.Text      = "Stop";
            btnStart.BackColor = Color.FromArgb(200, 30, 30);
            btnStart.FlatAppearance.BorderColor = Color.FromArgb(160, 20, 20);
        }
        else
        {
            _running = false;
            _virtualDevice?.Dispose();
            _virtualDevice = null;
            ResetDebounceState();
            btnStart.Text      = "Start";
            btnStart.BackColor = Color.FromArgb(0, 122, 204);
            btnStart.FlatAppearance.BorderColor = Color.FromArgb(0, 95, 180);
        }
    }

    private void ResetDebounceState()
    {
        Array.Clear(_outputButtons);
        Array.Clear(_windowEnd);
    }

    // ── Cleanup ────────────────────────────────────────────────────────────────

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _timer.Stop();
        _virtualDevice?.Dispose();
        _device?.Dispose();
        _di?.Dispose();
        base.OnFormClosing(e);
    }
}
