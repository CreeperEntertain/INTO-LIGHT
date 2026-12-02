using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static InputBindingDisplayDataBuilder;

[CreateAssetMenu(fileName = "PlayerInput", menuName = "Scriptable Objects/Player Input")]
public class PlayerInput : ScriptableObject
{
    [Header("Icons")]
    [SerializeField] private InputIconLibrary inputIconLibrary;


    [Header("SHOULD NEVER CHANGE!")]
    [KeybindDefinition("ResetKeybinds", "Reset Controls", "System", 0, showInControlsMenu: false, editable: false)]
    [SerializeField] private HoldableButtonInput[] resetKeybinds =
    {
        new() { binding = "<Keyboard>/r", pressTime = 2.0f },
        new() { binding = "<Gamepad>/select", pressTime = 2.0f }
    };
    [KeybindDefinition("SaveKeybinds", "Save Conrols", "System", 1, showInControlsMenu: false, editable: false)]
    [SerializeField] private HoldableButtonInput[] saveKeybinds =
    {
        new() { binding = "<Keyboard>/t", pressTime = 0.5f },
        new() { binding = "<Gamepad>/rightShoulder", pressTime = 0.5f }
    };


    [Header("UI Bindings")]
    [KeybindDefinition("Pause", "Pause Game / Exit Menu", "UI", 0)]
    [SerializeField] private ReleasableButtonInput[] pauseBindings =
    {
        new() { binding = "<Keyboard>/escape" },
        new() { binding = "<Gamepad>/start" }
    };
    [KeybindDefinition("MoveCursor", "Move Menu Cursor", "UI", 1)]
    [SerializeField] private Vector2Input.Source[] moveCursorBindings =
    {
        new() { binding = "<Mouse>/delta", mode = Vector2Input.SourceMode.Relative },
        new()
        {
            useComposite = true,
            mode = Vector2Input.SourceMode.Direction,
            up = "<Keyboard>/w",
            down = "<Keyboard>/s",
            left = "<Keyboard>/a",
            right = "<Keyboard>/d"
        },
        new()
        {
            mode = Vector2Input.SourceMode.Tilt,
            motionSensitivity = new(10.0f, 10.0f),
            cullMotionBounds = true
        }
    };
    [KeybindDefinition("Scroll", "Menu Scroll", "UI", 2)]
    [SerializeField] private Vector2Input.Source[] scrollBindings =
    {
        new()
        {
            binding = "<Mouse>/scroll",
            mode = Vector2Input.SourceMode.Scroll,
            scale = 0.01f
        },
        new()
        {
            useComposite = true,
            mode = Vector2Input.SourceMode.Direction,
            up = "<Keyboard>/upArrow",
            down = "<Keyboard>/downArrow",
            left = "<Keyboard>/leftArrow",
            right = "<Keyboard>/rightArrow"
        },
        new() { binding = "<Gamepad>/rightStick", mode = Vector2Input.SourceMode.Direction }
    };
    [KeybindDefinition("MenuSelect", "Menu Select", "UI", 3)]
    [SerializeField] private ReleasableButtonInput[] menuSelectBindings =
    {
        new() { binding = "<Keyboard>/e" },
        new() { binding = "<Keyboard>/enter" },
        new() { binding = "<Keyboard>/space" },
        new() { binding = "<Mouse>/leftButton" },
        new() { binding = "<Gamepad>/buttonSouth" }
    };
    [KeybindDefinition("MenuBack", "Menu Back", "UI", 4, showInControlsMenu: false)]
    [SerializeField] private ReleasableButtonInput[] menuBackBindings =
    {
        new() { binding = "<Keyboard>/tab" },
        new() { binding = "<Keyboard>/backspace" },
        new() { binding = "<Keyboard>/leftAlt" },
        new() { binding = "<Mouse>/backButton" },
        new() { binding = "<Gamepad>/buttonEast" }
    };
    [KeybindDefinition("MenuContext", "Menu Context", "UI", 5, showInControlsMenu: false)]
    [SerializeField] private ReleasableButtonInput[] menuContextBindings =
    {
        new() { binding = "<Keyboard>/q" },
        new() { binding = "<Keyboard>/rightShift" },
        new() { binding = "<Keyboard>/leftControl" },
        new() { binding = "<Mouse>/rightButton" },
        new() { binding = "<Gamepad>/buttonWest" }
    };


    [Header("General Bindings")]
    [KeybindDefinition("Move", "Move", "General", 0)]
    [SerializeField] private Vector2Input.Source[] moveBindings =
    {
        new() { binding = "<Gamepad>/leftStick", mode = Vector2Input.SourceMode.Direction },
        new()
        {
            useComposite = true,
            mode = Vector2Input.SourceMode.Direction,
            up = "<Keyboard>/w",
            down = "<Keyboard>/s",
            left = "<Keyboard>/a",
            right = "<Keyboard>/d"
        }
    };
    [KeybindDefinition("Jump", "Jump", "General", 1)]
    [SerializeField] private string[] jumpBindings =
    {
        "<Keyboard>/space",
        "<Mouse>/middleButton",
        "<Gamepad>/buttonSouth"
    };
    [KeybindDefinition("Descend", "Descend", "General", 2)]
    [SerializeField] private string[] descendBindings =
    {
        "<Keyboard>/leftControl",
        "<Gamepad>/buttonEast"
    };
    [KeybindDefinition("MoveCamera", "Look Around", "General", 3)]
    [SerializeField] private Vector2Input.Source[] moveCamera =
    {
        new() { binding = "<Mouse>/delta", mode = Vector2Input.SourceMode.Relative },
        new() { binding = "<Gamepad>/rightStick", mode = Vector2Input.SourceMode.Direction },
        new()
        {
            useComposite = true,
            mode = Vector2Input.SourceMode.Direction,
            up = "<Keyboard>/upArrow",
            down = "<Keyboard>/downArrow",
            left = "<Keyboard>/leftArrow",
            right = "<Keyboard>/rightArrow"
        }
    };
    [KeybindDefinition("HandMode", "Hand Mode", "General", 4)]
    [SerializeField] private string[] handModeBindings =
    {
        "<Keyboard>/leftAlt",
        "<Mouse>/rightButton",
        "<Gamepad>/leftShoulder"
    };


    [Header("Motion controls")]
    [KeybindDefinition("ResetMotionCalibration", "Reset Calibration", "Motion Controls", 0)]
    [SerializeField] private HoldableButtonInput[] resetMotionCalibration =
    {
        new()
        {
            binding = "<Gamepad>/start",
            pressTime = 0.5f
        }
    };
    [KeybindDefinition("MoveHand", "Move Hand", "Motion Controls", 1)]
    [SerializeField] private Vector3Input.Source[] moveHand =
    {
        new() { binding = "<Mouse>/delta", mode = Vector3Input.SourceMode.Relative },
        new()
        {
            useComposite = true,
            mode = Vector3Input.SourceMode.Direction,
            up = "<Keyboard>/upArrow",
            down = "<Keyboard>/downArrow",
            left = "<Keyboard>/leftArrow",
            right = "<Keyboard>/rightArrow"
        },
        new() {
            mode = Vector3Input.SourceMode.Tilt,
            motionSensitivity = new(10.0f, 10.0f, 1.0f),
            cullMotionBounds = true
        }
    };


    [Header("Hand pose bindings")]
    [KeybindDefinition("Grab", "Grab", "Hand Controls", 0)]
    [SerializeField] private string[] grabBindings =
    {
        "<Mouse>/leftButton",
        "<Keyboard>/leftCtrl",
        "<Gamepad>/rightTrigger"
    };
    [KeybindDefinition("Pose1", "Point", "Hand Controls", 1)]
    [SerializeField] private string[] pose1Bindings =
    {
        "<Keyboard>/1",
        "<Gamepad>/dpad/up"
    };
    [KeybindDefinition("Pose2", "Thumbs Up", "Hand Controls", 2)]
    [SerializeField] private string[] pose2Bindings =
    {
        "<Keyboard>/2",
        "<Gamepad>/dpad/right"
    };
    [KeybindDefinition("Pose3", "OK Hand", "Hand Controls", 3)]
    [SerializeField] private string[] pose3Bindings =
    {
        "<Keyboard>/3",
        "<Gamepad>/dpad/down"
    };
    [KeybindDefinition("Pose4", "Peace", "Hand Controls", 4)]
    [SerializeField] private string[] pose4Bindings =
    {
        "<Keyboard>/4",
        "<Gamepad>/dpad/left"
    };

    public HoldableButtonInput ResetKeybinds { get; private set; }
    public HoldableButtonInput SaveKeybinds { get; private set; }
    public ReleasableButtonInput Pause { get; private set; }
    public Vector2Input MoveCursor { get; private set; }
    public Vector2Input Scroll { get; private set; }
    public ReleasableButtonInput MenuSelect { get; private set; }
    public ReleasableButtonInput MenuBack { get; private set; }
    public ReleasableButtonInput MenuContext { get; private set; }
    public Vector2Input Move { get; private set; }
    public InputAction Jump { get; private set; }
    public InputAction Descend { get; private set; }
    public Vector2Input MoveCamera { get; private set; }
    public InputAction HandMode { get; private set; }
    public HoldableButtonInput ResetMotionCalibration { get; private set; }
    public Vector3Input MoveHand { get; private set; }
    public InputAction Grab { get; private set; }
    public InputAction Pose1 { get; private set; }
    public InputAction Pose2 { get; private set; }
    public InputAction Pose3 { get; private set; }
    public InputAction Pose4 { get; private set; }


    private readonly List<IPlayerInputRuntime> runtimeInputs = new();

    public InputDevice ActiveDevice { get; private set; }
    public string ActiveDeviceName { get; private set; }

    public event Action ActiveDeviceChanged;


    private void OnEnable()
    {
        ActiveDevice = null;
        ActiveDeviceName = null;
        InputSystem.onEvent += OnInputEvent;
        BuildActions();
        EnableActions();
    }

    private void OnDisable()
    {
        InputSystem.onEvent -= OnInputEvent;
        DisableAndDisposeActions();
    }



    // AAAAAALLLL the petty registration bullshit:



    private void BuildActions()
    {
        runtimeInputs.Clear();
        foreach (KeybindDefinitionAttribute definition in KeybindDefinitions.GetAll())
        {
            if (!KeybindDefinitions.TryGetField(definition.Id, out FieldInfo field))
                throw new InvalidOperationException($"No serialized field found for keybind '{definition.Id}'.");
            
            PropertyInfo property = typeof(PlayerInput).GetProperty(definition.Id, BindingFlags.Instance | BindingFlags.Public);
            MethodInfo setter = (property?.GetSetMethod(true)) ?? throw new InvalidOperationException($"No writable runtime property found for keybind '{definition.Id}'.");
            Type runtimeType = property.PropertyType;
            if (runtimeType != typeof(InputAction) && !typeof(IPlayerInputRuntime).IsAssignableFrom(runtimeType))
                throw new InvalidOperationException($"Runtime type '{runtimeType.Name}' must implement IPlayerInputRuntime.");
            
            object runtimeInput = CreateRuntimeInput(definition.Id, field, runtimeType);
            IPlayerInputRuntime lifecycle = runtimeInput switch
            {
                InputAction action => new InputActionRuntime(action),
                IPlayerInputRuntime input => input,
                _ => throw new InvalidOperationException($"Unsupported runtime input for '{definition.Id}'.")
            };
            setter.Invoke(this, new object[] { runtimeInput });
            runtimeInputs.Add(lifecycle);
        }
    }

    private object CreateRuntimeInput(string id, FieldInfo serializedField, Type runtimeType)
    {
        string inputName = NicifyInputId(id);
        object sources = serializedField.GetValue(this);
        if (runtimeType == typeof(InputAction))
        {
            if (serializedField.FieldType != typeof(string[]))
                throw new InvalidOperationException($"InputAction property '{id}' requires a string[] field.");
            
            InputAction action = new(inputName, InputActionType.Button);
            if (sources is string[] paths)
                foreach (string path in paths)
                    if (!string.IsNullOrWhiteSpace(path))
                        action.AddBinding(path);
            return action;
        }

        ConstructorInfo constructor = runtimeType.GetConstructor(new[] { typeof(string), serializedField.FieldType });
        if (constructor == null)
            throw new InvalidOperationException($"Runtime type '{runtimeType.Name}' requires a public constructor with parameters (string, {serializedField.FieldType.Name}).");
        return constructor.Invoke(new object[] { inputName, sources });
    }

    private static string NicifyInputId(string id)
    {
        StringBuilder result = new(id.Length + 4);
        for (int i = 0; i < id.Length; i++)
        {
            char current = id[i];
            if (i > 0)
            {
                char previous = id[i - 1];
                if (
                    (char.IsUpper(current) && char.IsLower(previous)) ||
                    (char.IsDigit(current) && !char.IsDigit(previous))
                )
                    result.Append(' ');
            }
            result.Append(current);
        }
        return result.ToString();
    }

    private void EnableActions()
    {
        foreach (IPlayerInputRuntime input in runtimeInputs)
            input.Enable();
    }

    private void DisableActions()
    {
        foreach (IPlayerInputRuntime input in runtimeInputs)
            input.Disable();
    }

    public void SetActionsEnabled(bool enabled)
    {
        if (enabled)
            EnableActions();
        else
            DisableActions();
    }

    private void DisableAndDisposeActions()
    {
        foreach (IPlayerInputRuntime input in runtimeInputs)
            input.Dispose();
        runtimeInputs.Clear();
    }

    private void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
    {
        if (device == null || device is Sensor)
            return;
        if (eventPtr.type != StateEvent.Type && eventPtr.type != DeltaStateEvent.Type)
            return;
        foreach (InputControl control in eventPtr.EnumerateChangedControls(device: device, magnitudeThreshold: 0.15f))
        {
            SetActiveDevice(device);
            return;
        }
    }

    private void SetActiveDevice(InputDevice device)
    {
        if (ActiveDevice == device)
            return;
        ActiveDevice = device;
        ActiveDeviceName = InputNameUtility.GetDeviceDisplayName(device);
        ActiveDeviceChanged?.Invoke();
    }

    public HoldableButtonInput GetHoldableButtonInput(string inputName)
        => GetRuntimeHoldableInput(inputName);
    
    private HoldableButtonInput GetRuntimeHoldableInput(string inputName)
    {
        if (!KeybindDefinitions.TryGetField(inputName, out var serializedField) || serializedField.FieldType != typeof(HoldableButtonInput[]))
            return null;
        
        string fieldName = serializedField.Name;
        if (string.IsNullOrEmpty(fieldName))
            return null;
        
        string propertyName = char.ToUpperInvariant(fieldName[0]) + fieldName.Substring(1);
        var runtimeProperty = typeof(PlayerInput).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (runtimeProperty == null || runtimeProperty.PropertyType != typeof(HoldableButtonInput))
            return null;
        
        return runtimeProperty.GetValue(this) as HoldableButtonInput;
    }
    
    public void RebuildActions()
    {
        DisableAndDisposeActions();
        BuildActions();
        EnableActions();
    }

    public InputBindingDisplayData[] GetBindingDisplayData(string inputName)
    {
        if (!KeybindDefinitions.TryGetField(inputName, out var field))
            return Array.Empty<InputBindingDisplayData>();
        
        object value = field.GetValue(this);
        InputBindingDisplayData[] result = value switch
        {
            string[] bindings => CreatePathDisplayData(bindings),
            ReleasableButtonInput[] bindings => CreateReleasableDisplayData(bindings),
            HoldableButtonInput[] bindings => CreateHoldableDisplayData(bindings),
            Vector2Input.Source[] bindings => CreateVector2DisplayData(bindings),
            Vector3Input.Source[] bindings => CreateVector3DisplayData(bindings),
            _ => Array.Empty<InputBindingDisplayData>()
        };
        foreach (InputBindingDisplayData data in result)
            if (data != null)
                InputBindingIconResolver.Resolve(data, inputIconLibrary);
        return result;
    }



    private sealed class InputActionRuntime : IPlayerInputRuntime
    {
        private readonly InputAction action;

        public InputActionRuntime(InputAction action)
        {
            this.action = action;
        }

        public void Enable()
            => action.Enable();
        
        public void Disable()
            => action.Disable();
        
        public void Dispose()
        {
            action.Disable();
            action.Dispose();
        }
    }
}
