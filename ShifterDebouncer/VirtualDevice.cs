using Microsoft.Win32;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace ShifterDebouncer;

/// <summary>
/// Wraps a ViGEm virtual Xbox 360 controller and forwards debounced device state to it.
/// Requires the ViGEmBus driver to be installed on the system.
///
/// The virtual device is registered as "DebouncedJoy" in the Windows DirectInput OEM
/// registry so it appears with that name in Game Controllers (joy.cpl) and DirectInput apps.
/// Writing the registry entry requires the process to run with administrator privileges.
/// </summary>
public sealed class VirtualDevice : IDisposable
{
    private readonly ViGEmClient        _client;
    private readonly IXbox360Controller _controller;

    // ── Device identity ───────────────────────────────────────────────────────

    private const ushort Vid  = 0xDEA0;   // arbitrary; chosen to avoid collisions
    private const ushort Pid  = 0x0001;
    private const string DeviceName = "DebouncedJoy";

    // DirectInput OEM name path (HKLM); controls the name shown in joy.cpl and DI apps.
    private static readonly string RegOemPath =
        @"SYSTEM\CurrentControlSet\Control\MediaProperties\" +
        @"PrivateProperties\Joystick\OEM\" +
        $"VID_{Vid:X4}&PID_{Pid:X4}";

    // ── Button mappings ───────────────────────────────────────────────────────

    // XInput physical button order matches XInputGameDevice.s_btnDefs:
    // 0=DPad↑, 1=DPad↓, 2=DPad←, 3=DPad→, 4=Start, 5=Back,
    // 6=L3, 7=R3, 8=LB, 9=RB, 10=A, 11=B, 12=X, 13=Y
    private static readonly Xbox360Button[] s_xiMap =
    [
        Xbox360Button.Up,           Xbox360Button.Down,
        Xbox360Button.Left,         Xbox360Button.Right,
        Xbox360Button.Start,        Xbox360Button.Back,
        Xbox360Button.LeftThumb,    Xbox360Button.RightThumb,
        Xbox360Button.LeftShoulder, Xbox360Button.RightShoulder,
        Xbox360Button.A,            Xbox360Button.B,
        Xbox360Button.X,            Xbox360Button.Y,
    ];

    // DirectInput buttons mapped in index order to Xbox 360 face/shoulder buttons.
    private static readonly Xbox360Button[] s_diMap =
    [
        Xbox360Button.A,            Xbox360Button.B,
        Xbox360Button.X,            Xbox360Button.Y,
        Xbox360Button.LeftShoulder, Xbox360Button.RightShoulder,
        Xbox360Button.Back,         Xbox360Button.Start,
        Xbox360Button.LeftThumb,    Xbox360Button.RightThumb,
    ];

    // ── Constructor ───────────────────────────────────────────────────────────

    /// <exception cref="Exception">Thrown when ViGEmBus is not installed.</exception>
    public VirtualDevice()
    {
        RegisterOemName();

        _client                      = new ViGEmClient();
        _controller                  = _client.CreateXbox360Controller(Vid, Pid);
        _controller.AutoSubmitReport = false;
        _controller.Connect();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Sends a full device state snapshot to the virtual controller.
    /// </summary>
    /// <param name="state">Debounced state to forward.</param>
    /// <param name="isXInput">
    /// <see langword="true"/> for XInput physical sources (direct 1-to-1 button mapping);
    /// <see langword="false"/> for DirectInput sources (positional mapping).
    /// </param>
    public void SendState(DeviceState state, bool isXInput)
    {
        _controller.ResetReport();
        SendButtons(state.Buttons, isXInput ? s_xiMap : s_diMap);
        SendAxes(state.Axes);
        _controller.SubmitReport();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SendButtons(bool[] buttons, Xbox360Button[] map)
    {
        int count = Math.Min(buttons.Length, map.Length);
        for (int i = 0; i < count; i++)
            _controller.SetButtonState(map[i], buttons[i]);
    }

    private void SendAxes((string Name, float Value)[] axes)
    {
        foreach (var (name, val) in axes)
        {
            switch (name)
            {
                case "Left X":  case "X":
                    _controller.SetAxisValue(Xbox360Axis.LeftThumbX,  F2S(val));  break;
                case "Left Y":  case "Y":
                    _controller.SetAxisValue(Xbox360Axis.LeftThumbY,  F2S(val));  break;
                case "Right X": case "RX":
                    _controller.SetAxisValue(Xbox360Axis.RightThumbX, F2S(val));  break;
                case "Right Y": case "RY":
                    _controller.SetAxisValue(Xbox360Axis.RightThumbY, F2S(val));  break;
                case "LT": case "Z":
                    _controller.SetSliderValue(Xbox360Slider.LeftTrigger,  F2B(val)); break;
                case "RT": case "RZ":
                    _controller.SetSliderValue(Xbox360Slider.RightTrigger, F2B(val)); break;
            }
        }
    }

    private static short F2S(float v) => (short)Math.Clamp(v * 32767f, short.MinValue, short.MaxValue);
    private static byte  F2B(float v) => (byte)Math.Clamp(v * 255f, 0f, 255f);

    // ── Registry OEM name ─────────────────────────────────────────────────────

    /// <summary>
    /// Writes the OEMName registry entry so DirectInput apps show "DebouncedJoy".
    /// Silently skipped if the process lacks administrator privileges.
    /// </summary>
    private static void RegisterOemName()
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(RegOemPath, writable: true);
            key.SetValue("OEMName", DeviceName, RegistryValueKind.String);
        }
        catch { /* Not running as admin – name defaults to "Xbox 360 Controller" */ }
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    public void Dispose()
    {
        try { _controller.Disconnect(); } catch { /* ignore */ }
        _client.Dispose();
    }
}
