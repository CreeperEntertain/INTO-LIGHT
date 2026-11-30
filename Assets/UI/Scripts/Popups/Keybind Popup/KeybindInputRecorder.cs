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
    }

    private readonly string deviceType;
    private readonly bool requiresSequentialInputs;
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


    public KeybindInputRecorder(string deviceType, List<ControlField> fields, Action<ControlField, string> onCapture, Action onFinished)
    {
        this.deviceType = deviceType;
        this.fields = fields;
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
        if (fields.Count == 0)
            return;
        foreach (ControlOption option in fields[0].Options)
            if (!string.IsNullOrWhiteSpace(option.BindingPath) && !availableOptions.ContainsKey(option.BindingPath))
                availableOptions.Add(option.BindingPath, option);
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
        if (!MatchesDeviceType(device, deviceType))
            return;
        foreach (InputControl control in device.allControls)
        {
            if (device is Keyboard && string.Equals(control.name, "anyKey", StringComparison.OrdinalIgnoreCase))
                continue;

            string path = GetBindingPath(control, deviceType);
            if (
                !availableOptions.TryGetValue(path, out ControlOption option) ||
                !registeredControls.Add(control)
            )
                continue;
            
            bool isVector = control is Vector2Control || control is Vector3Control;
            bool IsMouseMovement = deviceType == "Mouse" && IsMouseMovementPath(path);
            controls.Add(new()
            {
                Control = control,
                Option = option,
                IsVector = isVector,
                IsMouseMovement = IsMouseMovement,
                WasActuated = control.IsActuated(ButtonPressThreshold),
                InitialVector = isVector ? ReadVector(control) : Vector3.zero,
                InitialAxis = control is AxisControl axis ? axis.ReadValue() : 0.0f
            });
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
        if (deviceType == "Motion")
        {
            if (Time.frameCount == recordingStartFrame)
                return;
            if (JSLMotionInput.TryGetGyroDelta(out Vector3 delta) && delta.magnitude >= MotionMovementThreshold)
                Finish();
            return;
        }
        if (deviceType == "Scroll")
        {
            foreach (InputDevice device in InputSystem.devices)
                if (device is Mouse mouse && mouse.scroll.ReadValue().magnitude >= ScrollMovementThreshold)
                {
                    Finish();
                    return;
                }
            return;
        }

        ControlOption detectedOption = null;
        foreach (TrackedControl tracked in controls)
            if (TryDetectInput(tracked) && detectedOption == null)
                detectedOption = tracked.Option;
        if (detectedOption != null)
            RegisterInput(detectedOption);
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

    private void RegisterInput(ControlOption option)
    {
        if (fields.Count == 0)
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
