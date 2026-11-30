using System;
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
    [KeybindDefinition("MenuBack", "Menu Back", "UI", 4)]
    [SerializeField] private ReleasableButtonInput[] menuBackBindings =
    {
        new() { binding = "<Keyboard>/tab" },
        new() { binding = "<Keyboard>/backspace" },
        new() { binding = "<Keyboard>/leftAlt" },
        new() { binding = "<Mouse>/backButton" },
        new() { binding = "<Gamepad>/buttonEast" }
    };
    [KeybindDefinition("MenuContext", "Menu Context", "UI", 5)]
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
    [KeybindDefinition("MoveCamera", "Look Around", "General", 2)]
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
    [KeybindDefinition("HandMode", "Hand Mode", "General", 3)]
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
        SaveKeybinds = new("Save Keybinds", saveKeybinds);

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
        SaveKeybinds.Enable();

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

    private void DisableActions()
    {
        ResetKeybinds?.Disable();
        SaveKeybinds?.Disable();

        Pause?.Disable();
        MoveCursor?.Disable();
        Scroll?.Disable();
        MenuSelect?.Disable();
        MenuBack?.Disable();
        MenuContext?.Disable();

        Move?.Disable();
        Jump?.Disable();
        MoveCamera?.Disable();
        HandMode?.Disable();

        MoveHand?.Disable();
        ResetMotionCalibration?.Disable();

        Grab?.Disable();
        Pose1?.Disable();
        Pose2?.Disable();
        Pose3?.Disable();
        Pose4?.Disable();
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
        ResetKeybinds?.Dispose();
        SaveKeybinds?.Dispose();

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
        ActiveDeviceName = InputNameUtility.GetDeviceDisplayName(device);
        ActiveDeviceChanged?.Invoke();
    }

    public HoldableButtonInput GetHoldableButtonInput(string inputName)
        => InputNameUtility.NormalizeInputName(inputName) switch
        {
            "resetkeybinds" => ResetKeybinds,
            "savekeybinds" => SaveKeybinds,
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
        InputBindingDisplayData[] result = InputNameUtility.NormalizeInputName(inputName) switch
        {
            "resetkeybinds" => CreateHoldableDisplayData(resetKeybinds),
            "savekeybinds" => CreateHoldableDisplayData(saveKeybinds),

            "pause" => CreateReleasableDisplayData(pauseBindings),
            "movecursor" => CreateVector2DisplayData(moveCursorBindings),
            "scroll" => CreateVector2DisplayData(scrollBindings),
            "menuselect" => CreateReleasableDisplayData(menuSelectBindings),
            "menuback" => CreateReleasableDisplayData(menuBackBindings),
            "menucontext" => CreateReleasableDisplayData(menuContextBindings),

            "move" => CreateVector2DisplayData(moveBindings),
            "jump" => CreatePathDisplayData(jumpBindings),
            "movecamera" => CreateVector2DisplayData(moveCamera),
            "handmode" => CreatePathDisplayData(handModeBindings),

            "resetmotioncalibration" => CreateHoldableDisplayData(resetMotionCalibration),
            "movehand" => CreateVector3DisplayData(moveHand),

            "grab" => CreatePathDisplayData(grabBindings),
            "pose1" => CreatePathDisplayData(pose1Bindings),
            "pose2" => CreatePathDisplayData(pose2Bindings),
            "pose3" => CreatePathDisplayData(pose3Bindings),
            "pose4" => CreatePathDisplayData(pose4Bindings),

            _ => Array.Empty<InputBindingDisplayData>()
        };
        foreach (InputBindingDisplayData data in result)
            if (data != null)
                InputBindingIconResolver.Resolve(data, inputIconLibrary);
        return result;
    }
}
