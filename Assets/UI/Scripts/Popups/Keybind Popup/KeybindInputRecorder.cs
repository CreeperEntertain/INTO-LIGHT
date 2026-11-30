using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static KeybindControlOptionBuilder;
using static KeybindPopupControlFieldBuilder;

internal sealed class KeybindInputRecorder : IDisposable
{
    private const float ButtonPressThreshold = 0.5f;
    private const float VectorInputThreshold = 0.25f;
    private const float MouseMovementThreshold = 8.0f;
    private const float ScrollMovementThreshold = 5.0f;
    private const float MotionMovementThreshold = 0.25f;
    private const float VectorInputTimeout = 1.0f;

    private sealed class TrackedControl
    {
        public InputControl Control;
        public ControlOption Option;
        public bool IsVector;
        public bool IsMouseMovement;
        public bool WasActuated;
        public bool HasTriggered;
        public Vector3 InitialVector;
        public float InitialAxis;
        public string DeviceType;
    }

    private readonly string[] availableDeviceTypes;
    private readonly object entry;
    private readonly Action<string> onDeviceTypeDetected;
    private string recordingDeviceType;
    private readonly List<ControlField> fields;
    private readonly Action<ControlField, string> onCapture;
    private readonly Action onFinished;

    private readonly List<TrackedControl> controls = new();
    private readonly HashSet<InputControl> registeredControls = new();
    private readonly Dictionary<string, ControlOption> availableOptions = new(StringComparer.OrdinalIgnoreCase);

    private int capturedCount;
    private int targetCount;
    private float nextInputDeadline;
    private bool isRecording;
    private int recordingStartFrame;
    private bool requiresSequentialInputs;


    public KeybindInputRecorder(
        string[] availableDeviceTypes,
        object entry,
        List<ControlField> fields,
        Action<string> onDeviceTypeDetected,
        Action<ControlField, string> onCapture,
        Action onFinished
    )
    {
        this.availableDeviceTypes = availableDeviceTypes;
        this.entry = entry;
        this.fields = fields;
        this.onDeviceTypeDetected = onDeviceTypeDetected;
        this.onCapture = onCapture;
        this.onFinished = onFinished;
        requiresSequentialInputs = fields.Count > 1;
        targetCount = fields.Count;
    }


    public void Start()
    {
        if (isRecording)
            return;
        
        recordingStartFrame = Time.frameCount;
        isRecording = true;
        if (deviceType != "Scroll" && deviceType != "Motion")
        {
            BuildTrackedControls();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        InputSystem.onAfterUpdate += OnAfterInputUpdate;
    }

    private void BuildTrackedControls()
    {
        foreach (InputDevice device in InputSystem.devices)
            AddControlsFromDevice(device);
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected or InputDeviceChange.Enabled)
            AddControlsFromDevice(device);
    }

    private void AddControlsFromDevice(InputDevice device)
    {
        foreach (string type in availableDeviceTypes)
        {
            if (
                type is "Scroll" or "Motion" ||
                (recordingDeviceType != null && type != recordingDeviceType) ||
                !MatchesDeviceType(device, type)
            )
                continue;

            ControlOptionKind kind = entry switch
            {
                Vector2Input.Source => type == "Keyboard" ? ControlOptionKind.Button : ControlOptionKind.Vector2,
                Vector3Input.Source => type == "Keyboard" ? ControlOptionKind.Button : ControlOptionKind.Vector3,
                _ => ControlOptionKind.Button
            };
            Dictionary<string, ControlOption> optionsByPath = new(StringComparer.OrdinalIgnoreCase);
            foreach (ControlOption option in GetAvailableControlOptions(type, kind))
                if (!optionsByPath.ContainsKey(option.BindingPath))
                    optionsByPath.Add(option.BindingPath, option);
            foreach (InputControl control in device.allControls)
            {
                if (device is Keyboard && string.Equals(control.name, "anyKey", StringComparison.OrdinalIgnoreCase))
                    continue;

                string path = GetBindingPath(control, type);
                if (
                    !optionsByPath.TryGetValue(path, out ControlOption option) ||
                    !registeredControls.Add(control)
                )
                    continue;

                bool isVector = control is Vector2Control || control is Vector3Control;

                controls.Add(new()
                {
                    Control = control,
                    Option = option,
                    DeviceType = type,
                    IsVector = isVector,
                    IsMouseMovement = type == "Mouse" && IsMouseMovementPath(path),
                    WasActuated = control.IsActuated(ButtonPressThreshold),
                    InitialVector = isVector ? ReadVector(control) : Vector3.zero,
                    InitialAxis = control is AxisControl axis ? axis.ReadValue() : 0.0f
                });
            }
        }
    }


    private void OnAfterInputUpdate()
    {
        if (!isRecording)
            return;
        if (requiresSequentialInputs && capturedCount > 0 && Time.unscaledTime >= nextInputDeadline)
        {
            Finish();
            return;
        }

        if (recordingDeviceType == null && Array.Exists(availableDeviceTypes, type => type == "Scroll"))
            foreach (InputDevice device in InputSystem.devices)
                if (device is Mouse mouse && mouse.scroll.ReadValue().magnitude >= ScrollMovementThreshold)
                {
                    RegisterDeviceType("Scroll");
                    return;
                }
        if (
            recordingDeviceType == null &&
            Array.Exists(availableDeviceTypes, type => type == "Motion") &&
            Time.frameCount != recordingStartFrame &&
            JSLMotionInput.TryGetGyroDelta(out Vector3 delta) &&
            delta.magnitude >= MotionMovementThreshold
        )
        {
            RegisterDeviceType("Motion");
            return;
        }
        foreach (TrackedControl tracked in controls)
        {
            if (recordingDeviceType != null && tracked.DeviceType != recordingDeviceType)
                continue;
            if (TryDetectInput(tracked))
            {
                RegisterInput(tracked.Option, tracked.DeviceType);
                return;
            }
        }
    }

    private static bool TryDetectInput(TrackedControl tracked)
    {
        if (tracked.HasTriggered)
            return false;
        
        bool detected;
        if (tracked.IsVector)
        {
            Vector3 difference = ReadVector(tracked.Control) - tracked.InitialVector;
            float threshold = tracked.IsMouseMovement
                ? MouseMovementThreshold : VectorInputThreshold;
            detected = difference.magnitude >= threshold;
        }
        else if (tracked.IsMouseMovement && tracked.Control is AxisControl axis)
            detected = Mathf.Abs(axis.ReadValue() - tracked.InitialAxis) >= MouseMovementThreshold;
        else if (tracked.Control is ButtonControl button)
            detected = button.wasPressedThisFrame;
        else
        {
            bool actuated = tracked.Control.IsActuated(ButtonPressThreshold);
            detected = actuated && !tracked.WasActuated;
            tracked.WasActuated = actuated;
        }
        if (detected)
            tracked.HasTriggered = true;
        
        return detected;
    }

    private void RegisterInput(ControlOption option, string inputDeviceType)
    {
        if (recordingDeviceType == null)
            RegisterDeviceType(inputDeviceType);
        if (!isRecording)
            return;
        if (option == null || capturedCount >= targetCount)
        {
            Finish();
            return;
        }

        onCapture?.Invoke(fields[capturedCount], option.Label);
        capturedCount++;
        if (!requiresSequentialInputs || capturedCount >= targetCount)
        {
            Finish();
            return;
        }

        nextInputDeadline = Time.unscaledTime + VectorInputTimeout;
    }

    private void RegisterDeviceType(string type)
    {
        if (recordingDeviceType != null)
            return;

        recordingDeviceType = type;
        onDeviceTypeDetected?.Invoke(type);

        targetCount = fields.Count;
        requiresSequentialInputs = targetCount > 1;

        if (targetCount == 0)
            Finish();
    }

    private static Vector3 ReadVector(InputControl control)
    {
        if (control is Vector2Control vector2)
        {
            Vector2 value = vector2.ReadValue();
            return new(value.x, value.y, 0.0f);
        }
        return control is Vector3Control vector3
            ? vector3.ReadValue() : Vector3.zero;
    }

    private static bool IsMouseMovementPath(string path)
        =>  path.IndexOf("/delta", StringComparison.OrdinalIgnoreCase) >= 0 ||
            path.IndexOf("/position", StringComparison.OrdinalIgnoreCase) >= 0 ||
            path.IndexOf("/scroll", StringComparison.OrdinalIgnoreCase) != 0;


    private void Finish()
    {
        if (!isRecording)
            return;
        
        Dispose();
        onFinished?.Invoke();
    }

    public void Dispose()
    {
        if (!isRecording)
            return;
        
        isRecording = false;
        InputSystem.onAfterUpdate -= OnAfterInputUpdate;
        InputSystem.onDeviceChange -= OnDeviceChange;
    }
}
