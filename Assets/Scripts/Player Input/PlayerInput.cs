using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[CreateAssetMenu(fileName = "PlayerInput", menuName = "Scriptable Objects/Player Input")]
public class PlayerInput : ScriptableObject
{
    [Header("Icons")]
    [SerializeField] private InputIconLibrary inputIconLibrary;

    [Header("SHOULD NEVER CHANGE!")]
    [SerializeField] private HoldableButtonInput[] resetKeybinds =
    {
        new() { binding = "<Keyboard>/r", pressTime = 2.0f },
        new() { binding = "<Gamepad>/select", pressTime = 2.0f }
    };

    [Header("UI Bindings")]
    [SerializeField] private ReleasableButtonInput[] pauseBindings =
    {
        new() { binding = "<Keyboard>/escape" },
        new() { binding = "<Gamepad>/start" }
    };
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
    [SerializeField] private ReleasableButtonInput[] menuSelectBindings =
    {
        new() { binding = "<Keyboard>/e" },
        new() { binding = "<Keyboard>/enter" },
        new() { binding = "<Keyboard>/space" },
        new() { binding = "<Mouse>/leftButton" },
        new() { binding = "<Gamepad>/buttonSouth" }
    };
    [SerializeField] private ReleasableButtonInput[] menuBackBindings =
    {
        new() { binding = "<Keyboard>/tab" },
        new() { binding = "<Keyboard>/backspace" },
        new() { binding = "<Keyboard>/leftAlt" },
        new() { binding = "<Mouse>/backButton" },
        new() { binding = "<Gamepad>/buttonEast" }
    };
    [SerializeField] private ReleasableButtonInput[] menuContextBindings =
    {
        new() { binding = "<Keyboard>/q" },
        new() { binding = "<Keyboard>/rightShift" },
        new() { binding = "<Keyboard>/leftControl" },
        new() { binding = "<Mouse>/rightButton" },
        new() { binding = "<Gamepad>/buttonWest" }
    };

    [Header("General Bindings")]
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
    [SerializeField] private string[] jumpBindings =
    {
        "<Keyboard>/space",
        "<Mouse>/middleButton",
        "<Gamepad>/buttonSouth"
    };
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
    [SerializeField] private string[] handModeBindings =
    {
        "<Keyboard>/leftAlt",
        "<Mouse>/rightButton",
        "<Gamepad>/leftShoulder"
    };

    [Header("Motion controls")]
    [SerializeField] private HoldableButtonInput[] resetMotionCalibration =
    {
        new()
        {
            binding = "<Gamepad>/start",
            pressTime = 0.5f
        }
    };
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
    [SerializeField] private string[] grabBindings =
    {
        "<Mouse>/leftButton",
        "<Keyboard>/leftCtrl",
        "<Gamepad>/rightTrigger"
    };
    [SerializeField] private string[] pose1Bindings =
    {
        "<Keyboard>/1",
        "<Gamepad>/dpad/up"
    };
    [SerializeField] private string[] pose2Bindings =
    {
        "<Keyboard>/2",
        "<Gamepad>/dpad/right"
    };
    [SerializeField] private string[] pose3Bindings =
    {
        "<Keyboard>/3",
        "<Gamepad>/dpad/down"
    };
    [SerializeField] private string[] pose4Bindings =
    {
        "<Keyboard>/4",
        "<Gamepad>/dpad/left"
    };

    public HoldableButtonInput ResetKeybinds { get; private set; }
    public ReleasableButtonInput Pause { get; private set;}
    public Vector2Input MoveCursor { get; private set; }
    public Vector2Input Scroll { get; private set; }
    public ReleasableButtonInput MenuSelect { get; private set; }
    public ReleasableButtonInput MenuBack { get; private set; }
    public ReleasableButtonInput MenuContext { get; private set; }
    public Vector2Input Move { get; private set; }
    public InputAction Jump { get; private set; }
    public Vector2Input MoveCamera { get; private set; }
    public InputAction HandMode { get; private set; }
    public HoldableButtonInput ResetMotionCalibration { get; private set; }
    public Vector3Input MoveHand { get; private set; }
    public InputAction Grab { get; private set; }
    public InputAction Pose1 { get; private set; }
    public InputAction Pose2 { get; private set; }
    public InputAction Pose3 { get; private set; }
    public InputAction Pose4 { get; private set; }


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


    private void BuildActions()
    {
        ResetKeybinds = new("Reset Keybinds", resetKeybinds);

        Pause = new("Pause", pauseBindings);
        MoveCursor = new("Move Cursor", moveCursorBindings);
        Scroll = new("Scroll", scrollBindings);
        MenuSelect = new("Menu Select", menuSelectBindings);
        MenuBack = new("Menu Back", menuBackBindings);
        MenuContext = new("Menu Context", menuContextBindings);

        Move = new("Move", moveBindings);
        Jump = CreateButton("Jump", jumpBindings);
        MoveCamera = new("Move Camera", moveCamera);
        HandMode = CreateButton("Hand Mode", handModeBindings);
        
        MoveHand = new("Move Hand", moveHand);
        ResetMotionCalibration = new("Reset Motion Calibration", resetMotionCalibration);

        Grab = CreateButton("Grab", grabBindings);
        Pose1 = CreateButton("Pose 1", pose1Bindings);
        Pose2 = CreateButton("Pose 2", pose2Bindings);
        Pose3 = CreateButton("Pose 3", pose3Bindings);
        Pose4 = CreateButton("Pose 4", pose4Bindings);
    }

    private static InputAction CreateButton(string name, string[] paths)
    {
        InputAction action = new(name, InputActionType.Button);
        if (paths != null)
            foreach (string path in paths)
                if (!string.IsNullOrWhiteSpace(path))
                    action.AddBinding(path);
        return action;
    }

    private void EnableActions()
    {
        ResetKeybinds.Enable();

        Pause.Enable();
        MoveCursor.Enable();
        Scroll.Enable();
        MenuSelect.Enable();
        MenuBack.Enable();
        MenuContext.Enable();

        Move.Enable();
        Jump.Enable();
        MoveCamera.Enable();
        HandMode.Enable();

        MoveHand.Enable();
        ResetMotionCalibration.Enable();

        Grab.Enable();
        Pose1.Enable();
        Pose2.Enable();
        Pose3.Enable();
        Pose4.Enable();
    }

    private void DisableAndDisposeActions()
    {
        ResetKeybinds?.Dispose();

        Pause?.Dispose();
        MoveCursor?.Dispose();
        Scroll?.Dispose();
        MenuSelect?.Dispose();
        MenuBack?.Dispose();
        MenuContext?.Dispose();

        Move?.Dispose();
        DisposeAction(Jump);
        MoveCamera?.Dispose();
        DisposeAction(HandMode);

        MoveHand?.Dispose();
        ResetMotionCalibration?.Dispose();

        DisposeAction(Grab);
        DisposeAction(Pose1);
        DisposeAction(Pose2);
        DisposeAction(Pose3);
        DisposeAction(Pose4);
    }

    private static void DisposeAction(InputAction action)
    {
        if (action == null)
            return;
        action.Disable();
        action.Dispose();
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
        ActiveDeviceName = GetDeviceDisplayName(device);
        ActiveDeviceChanged?.Invoke();
    }

    public HoldableButtonInput GetHoldableButtonInput(string inputName)
        => NormalizeInputName(inputName) switch
        {
            "resetkeybinds" => ResetKeybinds,
            "resetmotioncalibration" => ResetMotionCalibration,
            _ => null
        };
    
    public void RebuildActions()
    {
        DisableAndDisposeActions();
        BuildActions();
        EnableActions();
    }







    // Hello. I am a firebreak. Don't mind me. I am here so things don't collapse. :)









    public InputBindingDisplayData[] GetBindingDisplayData(string inputName)
    {
        InputBindingDisplayData[] result = NormalizeInputName(inputName) switch
        {
            "resetkeybinds" => InputBindingDisplayDataBuilder.CreateHoldableDisplayData(resetKeybinds),

            "pause" => InputBindingDisplayDataBuilder.CreateReleasableDisplayData(pauseBindings),
            "movecursor" => InputBindingDisplayDataBuilder.CreateVector2DisplayData(moveCursorBindings),
            "scroll" => InputBindingDisplayDataBuilder.CreateVector2DisplayData(scrollBindings),
            "menuselect" => InputBindingDisplayDataBuilder.CreateReleasableDisplayData(menuSelectBindings),
            "menuback" => InputBindingDisplayDataBuilder.CreateReleasableDisplayData(menuBackBindings),
            "menucontext" => InputBindingDisplayDataBuilder.CreateReleasableDisplayData(menuContextBindings),

            "move" => InputBindingDisplayDataBuilder.CreateVector2DisplayData(moveBindings),
            "jump" => InputBindingDisplayDataBuilder.CreatePathDisplayData(jumpBindings),
            "movecamera" => InputBindingDisplayDataBuilder.CreateVector2DisplayData(moveCamera),
            "handmode" => InputBindingDisplayDataBuilder.CreatePathDisplayData(handModeBindings),

            "resetmotioncalibration" => InputBindingDisplayDataBuilder.CreateHoldableDisplayData(resetMotionCalibration),
            "movehand" => InputBindingDisplayDataBuilder.CreateVector3DisplayData(moveHand),

            "grab" => InputBindingDisplayDataBuilder.CreatePathDisplayData(grabBindings),
            "pose1" => InputBindingDisplayDataBuilder.CreatePathDisplayData(pose1Bindings),
            "pose2" => InputBindingDisplayDataBuilder.CreatePathDisplayData(pose2Bindings),
            "pose3" => InputBindingDisplayDataBuilder.CreatePathDisplayData(pose3Bindings),
            "pose4" => InputBindingDisplayDataBuilder.CreatePathDisplayData(pose4Bindings),

            _ => Array.Empty<InputBindingDisplayData>()
        };
        foreach (InputBindingDisplayData data in result)
            if (data != null)
                InputBindingIconResolver.Resolve(data, inputIconLibrary);
        return result;
    }

    private static string GetDeviceDisplayName(string device)
    {
        if (device.Equals("Keyboard", StringComparison.OrdinalIgnoreCase))
            return "Keyboard";
        if (device.Equals("Mouse", StringComparison.OrdinalIgnoreCase))
            return "Mouse";
        if (device.Equals("Gamepad", StringComparison.OrdinalIgnoreCase))
            return "Gamepad";
        return FormatDisplayWords(device);
    }
    private static string GetDeviceDisplayName(InputDevice device)
    {
        if (device is Keyboard)
            return "Keyboard";
        if (device is Mouse)
            return "Mouse";
        if (device is Gamepad)
            return "Gamepad";
        return GetDeviceDisplayName(device.layout);
    }
    private static string NormalizeInputName(string inputName)
    {
        if (string.IsNullOrWhiteSpace(inputName))
            return string.Empty;
        StringBuilder result = new(inputName.Length);
        foreach (char character in inputName)
            if (char.IsLetterOrDigit(character))
                result.Append(char.ToLowerInvariant(character));
        return result.ToString();
    }



    private static string FormatDisplayWords(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        StringBuilder result = new();
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (character is '/' or '_' or '-')
            {
                if (result.Length > 0 && result[result.Length - 1] != ' ')
                    result.Append(' ');
                continue;
            }
            if (char.IsUpper(character) && i > 0 && (char.IsLower(value[i - 1]) || char.IsDigit(value[i - 1])))
                result.Append(' ');
            result.Append(character);
        }
        return result.ToString().Trim();
    }
}
