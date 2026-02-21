using Vortice.DirectInput;
using Vortice.XInput;

namespace ShifterDebouncer;

// ─────────────────────────────────────────────────────────────────────────────
// Shared data
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Snapshot of a game device's button and axis state.</summary>
public record DeviceState(
    bool[]                       Buttons,
    string[]                     ButtonLabels,
    (string Name, float Value)[] Axes);

public interface IGameDevice : IDisposable
{
    string Name    { get; }
    bool   IsXInput { get; }
    DeviceState GetState();
}

// ─────────────────────────────────────────────────────────────────────────────
// DirectInput device
// ─────────────────────────────────────────────────────────────────────────────

public sealed class DirectInputGameDevice : IGameDevice
{
    private readonly IDirectInputDevice8 _device;
    private readonly (string Name, Func<JoystickState, float> Getter)[] _axisMappings;
    private readonly string[] _buttonLabels;

    public string Name    { get; }
    public bool   IsXInput => false;

    public DirectInputGameDevice(IDirectInput8 di, DeviceInstance instance, nint windowHandle)
    {
        Name    = $"[DI] {instance.InstanceName}";
        _device = di.CreateDevice(instance.InstanceGuid);
        // TRaw must be an unmanaged struct – use RawJoystickState, not JoystickState (class)
        _device.SetDataFormat<RawJoystickState>();
        _device.SetCooperativeLevel(windowHandle,
            CooperativeLevel.Background | CooperativeLevel.NonExclusive);
        _device.Acquire();

        // Use GetObjects to count real buttons (JoystickState.Buttons has 128 slots total)
        int btnCount  = _device.Capabilities.ButtonCount;
        _buttonLabels = Enumerable.Range(1, btnCount).Select(i => i.ToString()).ToArray();
        _axisMappings = BuildAxisMappings();
    }

    private (string, Func<JoystickState, float>)[] BuildAxisMappings()
    {
        var list      = new List<(string, Func<JoystickState, float>)>();
        int sliderIdx = 0;

        // Enumerate only axis-type device objects to show exactly what the device has.
        foreach (var obj in _device.GetObjects(DeviceObjectTypeFlags.Axis))
        {
            string name = string.IsNullOrEmpty(obj.Name) ? "Axis" : obj.Name;
            Func<JoystickState, float>? getter = null;

            // Match by ObjectType GUID (the axis-type identifier from DirectInput)
            if      (obj.ObjectType == ObjectGuid.XAxis)  getter = s => Norm(s.X);
            else if (obj.ObjectType == ObjectGuid.YAxis)  getter = s => Norm(s.Y);
            else if (obj.ObjectType == ObjectGuid.ZAxis)  getter = s => Norm(s.Z);
            else if (obj.ObjectType == ObjectGuid.RxAxis) getter = s => Norm(s.RotationX);
            else if (obj.ObjectType == ObjectGuid.RyAxis) getter = s => Norm(s.RotationY);
            else if (obj.ObjectType == ObjectGuid.RzAxis) getter = s => Norm(s.RotationZ);
            else if (obj.ObjectType == ObjectGuid.Slider)
            {
                int i = sliderIdx++;
                getter = s => i < s.Sliders.Length ? Norm(s.Sliders[i]) : 0f;
            }

            if (getter is not null)
                list.Add((name, getter));
        }

        return list.ToArray();
    }

    // Default DirectInput axis range: 0 – 65535, centre ≈ 32767  →  normalise to [-1, 1]
    private static float Norm(int v) => Math.Clamp((v - 32767f) / 32767f, -1f, 1f);

    public DeviceState GetState()
    {
        try
        {
            _device.Poll();
            var s = _device.GetCurrentState<JoystickState, RawJoystickState, JoystickUpdate>();

            // Only expose as many buttons as the device actually reports
            var buttons = s.Buttons.Take(_buttonLabels.Length).ToArray();
            var axes    = _axisMappings.Select(m => (m.Name, m.Getter(s))).ToArray();
            return new DeviceState(buttons, _buttonLabels, axes);
        }
        catch
        {
            return new DeviceState(
                new bool[_buttonLabels.Length], _buttonLabels,
                Array.Empty<(string, float)>());
        }
    }

    public void Dispose() => _device.Dispose();
}

// ─────────────────────────────────────────────────────────────────────────────
// XInput device
// ─────────────────────────────────────────────────────────────────────────────

public sealed class XInputGameDevice : IGameDevice
{
    private readonly uint _index;
    public string Name    { get; }
    public bool   IsXInput => true;

    private static readonly (string Label, GamepadButtons Flag)[] s_btnDefs =
    [
        ("D-Up",  GamepadButtons.DPadUp),
        ("D-Dn",  GamepadButtons.DPadDown),
        ("D-Lt",  GamepadButtons.DPadLeft),
        ("D-Rt",  GamepadButtons.DPadRight),
        ("Start", GamepadButtons.Start),
        ("Back",  GamepadButtons.Back),
        ("L3",    GamepadButtons.LeftThumb),
        ("R3",    GamepadButtons.RightThumb),
        ("LB",    GamepadButtons.LeftShoulder),
        ("RB",    GamepadButtons.RightShoulder),
        ("A",     GamepadButtons.A),
        ("B",     GamepadButtons.B),
        ("X",     GamepadButtons.X),
        ("Y",     GamepadButtons.Y),
    ];

    private static readonly string[] s_labels = s_btnDefs.Select(b => b.Label).ToArray();

    public XInputGameDevice(uint index)
    {
        _index = index;
        Name   = $"[XI] Controller {index + 1}";
    }

    public DeviceState GetState()
    {
        if (!XInput.GetState(_index, out var state))
            return new DeviceState(
                new bool[s_btnDefs.Length], s_labels,
                Array.Empty<(string, float)>());

        var gp   = state.Gamepad;
        var btns = s_btnDefs.Select(b => (gp.Buttons & b.Flag) != 0).ToArray();

        // Sticks: short → [-1, 1]   |   Triggers: byte → [0, 1] (fills bar from centre rightward)
        var axes = new (string, float)[]
        {
            ("Left X",  Math.Clamp(gp.LeftThumbX  / 32767f, -1f, 1f)),
            ("Left Y",  Math.Clamp(gp.LeftThumbY  / 32767f, -1f, 1f)),
            ("Right X", Math.Clamp(gp.RightThumbX / 32767f, -1f, 1f)),
            ("Right Y", Math.Clamp(gp.RightThumbY / 32767f, -1f, 1f)),
            ("LT",      gp.LeftTrigger  / 255f),
            ("RT",      gp.RightTrigger / 255f),
        };

        return new DeviceState(btns, s_labels, axes);
    }

    public void Dispose() { }
}
