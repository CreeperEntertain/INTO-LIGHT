using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ControlsMenuStateManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInput keybinds;
    [SerializeField] private KeybindCenter keybindCenter;
    [SerializeField] private VisualTreeAsset controlsMenu;
    [SerializeField] private VisualTreeAsset keybindPopupContent;
    [SerializeField] private VisualTreeAsset keybindPopupRow;
    [SerializeField] private UserFeedbackIconLibrary userFeedbackIcons;

    private SideMenuManager sideMenuManager;
    private MenuButton controlsButton;
    private VisualElement controlsRoot;

    private bool isOpen;


    private void Awake()
        => sideMenuManager = GetComponent<SideMenuManager>();
    
    private void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        controlsButton = root.Q<MenuButton>("ControlsButton");
        if (controlsButton != null)
            controlsButton.clicked += OpenControls;
        if (keybindCenter != null)
            keybindCenter.RestoreKeybinds();
    }

    private void OnDisable()
    {
        if (controlsButton != null)
            controlsButton.clicked -= OpenControls;
        Close();
    }

    private void Update()
    {
        if (!isOpen || keybinds == null)
            return;
        if (keybinds.ResetKeybinds.WasPressedThisFrame())
            ShowResetKeybindsPopup();
        if (keybinds.SaveKeybinds.WasPressedThisFrame() && keybindCenter != null)
        {
            if (keybindCenter.SaveKeybinds())
                ToastManager.Show("Keybinds saved.", 4.0f);
            else
                ToastManager.Show("Keybinds failed to save.", 8.0f);
        }
            
    }


    private void OpenControls()
    {
        if (sideMenuManager == null)
        {
            Debug.LogError("SideMenuManager is missing.", this);
            return;
        }
        if (controlsMenu == null)
        {
            Debug.LogError("ControlsMenu UXML is not assigned.", this);
            return;
        }

        if (keybinds == null)
        {
            Debug.LogError("PlayerInput is not assigned.", this);
            return;
        }

        controlsRoot = sideMenuManager.Show(controlsMenu);
        if (controlsRoot == null)
        {
            Debug.LogError("SideMenuManager.Show() returned null. The Controls menu could not be displayed.", this);
            return;
        }

        GenerateControlsMenu(controlsRoot);
        controlsRoot.Query<InputBindingFoldout>().ForEach(foldout =>
        {
            foldout.PopupContentAsset = keybindPopupContent;
            foldout.PopupRowAsset = keybindPopupRow;
            foldout.FeedbackIconLibrary = userFeedbackIcons;
            foldout.Input = keybinds;
        });
        InputDisplayLabel resetLabel = controlsRoot.Q<InputDisplayLabel>("ResetKeybindsLabel");
        if (resetLabel != null)
            resetLabel.Input = keybinds;
            
        InputDisplayLabel saveLabel = controlsRoot.Q<InputDisplayLabel>("SaveKeybindsLabel");
        if (saveLabel != null)
            saveLabel.Input = keybinds;
        
        isOpen = true;
    }

    public void Close()
    {
        isOpen = false;
        if (sideMenuManager != null)
            sideMenuManager.Hide();
        controlsRoot = null;
    }


    private void ShowResetKeybindsPopup()
        => PopupManager.Show(
            "reset-controls",
            "Reset Controls",
            "Using this option will reset all your controls to factory defaults, overwriting what you have currently set. Alternatively, you can also do this by clicking \"Input Presets\" and selecting the \"Default\" option.",
            new PopupButton("Confirm", ResetKeybindsToDefault),
            new PopupButton("Cancel", () => {})
        );
    
    private void ResetKeybindsToDefault()
    {
        if (keybindCenter == null)
        {
            Debug.LogError("KeybindCenter is not assigned.", this);
            return;
        }

        PlayerInput defaultPreset = keybindCenter.GetPreset("Default");
        if (defaultPreset == null)
        {
            Debug.LogError("Default keybind preset was not found.", this);
            return;
        }
        if (!keybindCenter.ApplyPreset(keybinds, defaultPreset))
        {
            Debug.LogError("Failed to reset keybinds to default.", this);
            return;
        }
        if (controlsRoot != null)
        {
            controlsRoot.Query<InputBindingFoldout>().ForEach(foldout => foldout.RefreshBindings());
            controlsRoot.Q<InputDisplayLabel>("ResetKeybindsLabel")?.RefreshDisplay();
        }
    }


    private void GenerateControlsMenu(VisualElement root)
    {
        if (root == null)
        {
            Debug.LogError("Cannot generate the Controls menu: root is null.", this);
            return;
        }

        ScrollView scrollView = root.Q<ScrollView>("ControlsScrollView");
        if (scrollView == null)
        {
            Debug.LogError("ControlsScrollView was not found in ControlsMenu UXML.", this);
            return;
        }

        VisualElement content = scrollView.contentContainer;
        content.Clear();

        string currentCategory = null;
        bool isFirstElement = true;
        foreach (KeybindDefinitionAttribute definition in KeybindDefinitions.GetAll())
        {
            if (!definition.ShowInControlsMenu)
                continue;
            if (definition.Category != currentCategory)
            {
                MenuLabel label = new()
                {
                    name = $"{definition.Category.Replace(" ", "")}BindingsLabel",
                    title = definition.Category
                };
                label.style.marginTop = isFirstElement ? 0 : 40;
                content.Add(label);
                currentCategory = definition.Category;
                isFirstElement = false;
            }

            InputBindingFoldout foldout = new()
            {
                name = $"{definition.Id}BindingsFoldout",
                text = definition.DisplayName,
                InputName = definition.Id,
                expanded = false
            };
            foldout.style.marginTop = 20;
            content.Add(foldout);
        }
    }
}
