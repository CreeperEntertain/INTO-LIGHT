
using UnityEngine.UIElements;

[UxmlElement]
public partial class InputBindingFoldout : MenuFoldout
{
    private PlayerInput playerInput;
    private string inputName = string.Empty;

    public VisualTreeAsset PopupContentAsset { get; set; }
    public VisualTreeAsset PopupRowAsset { get; set; }
    public UserFeedbackIconLibrary FeedbackIconLibrary { get; set; }

    [UxmlAttribute]
    public string InputName
    {
        get => inputName;
        set
        {
            if (inputName == value)
                return;
            inputName = value;
            RefreshBindings();
        }
    }

    public PlayerInput Input
    {
        get => playerInput;
        set
        {
            if (playerInput == value)
                return;
            playerInput = value;
            RefreshBindings();
        }
    }

    public InputBindingFoldout()
    {
        AddToClassList("input-binding-foldout");
    }


    public void RefreshBindings()
    {
        contentContainer.Clear();

        if (playerInput == null || string.IsNullOrWhiteSpace(inputName))
            return;

        InputBindingDisplayData[] bindings = playerInput.GetBindingDisplayData(inputName);
        if (bindings == null)
            return;
        for (int i = 0; i < bindings.Length; i++)
        {
            InputBindingDisplayData binding = bindings[i];
            if (binding == null)
                continue;

            VisualElement row = new();
            row.AddToClassList("input-binding-row");

            InputBindingButton button = new();
            button.AddToClassList("input-binding-display-button");
            button.SetDisplayData(binding);

            PlayerInput capturedInput = playerInput;
            string capturedInputName = inputName;
            int capturedIndex = binding.BindingIndex;
            string capturedTitle = binding.ControlName;

            button.clicked += () => KeybindPopupController.Show(
                capturedInput,
                capturedInputName,
                capturedIndex,
                capturedTitle,
                PopupContentAsset,
                PopupRowAsset,
                RefreshBindings
            );

            Button deleteButton = CreateDeleteButton();
            deleteButton.tooltip = "Delete binding";

            deleteButton.clicked += () => PopupManager.Show(
                $"delete-binding-{KeybindPopupController.Normalize(capturedInputName)}-{capturedIndex}",
                "Delete Binding",
                "Are you sure you want to delete this input binding?",
                new PopupButton("Confirm", () =>
                {
                    if (KeybindPopupController.RemoveBinding(capturedInput, capturedInputName, capturedIndex))
                        RefreshBindings();
                }),
                new PopupButton("Cancel", null)
            );

            row.Add(button);
            row.Add(deleteButton);
            contentContainer.Add(row);
        }

        Button addButton = CreateAddButton();
        addButton.tooltip = "Add binding";
        PlayerInput addInput = playerInput;
        string addInputName = inputName;
        addButton.clicked += () =>
        {
            if (KeybindPopupController.AddBindings(addInput, addInputName))
                RefreshBindings();
        };
        contentContainer.Add(addButton);
    }

    private Image CreateFeedbackIcon(string iconName, string className)
    {
        UnityEngine.Object iconSource = null;
        if (FeedbackIconLibrary != null)
            iconSource = FeedbackIconLibrary.ResolveIcon(iconName, out _);

        Image icon = InputBindingButton.CreateIcon(iconSource);
        icon.AddToClassList(className);

        return icon;
    }

    private Button CreateAddButton()
    {
        Button button = new();
        button.AddToClassList("input-binding-button");
        button.AddToClassList("input-binding-add-button");

        button.Add(CreateFeedbackIcon(
            "add",
            "input-binding-add-button__icon"
        ));

        VisualElement outline = new();
        outline.AddToClassList("input-binding-button__outline");
        outline.pickingMode = PickingMode.Ignore;
        button.Add(outline);

        return button;
    }

    private Button CreateDeleteButton()
    {
        Button button = new();
        button.AddToClassList("input-binding-button");
        button.AddToClassList("input-binding-delete-button");

        button.Add(CreateFeedbackIcon(
            "delete",
            "input-binding-delete-button__icon"
        ));

        VisualElement outline = new();
        outline.AddToClassList("input-binding-button__outline");
        outline.pickingMode = PickingMode.Ignore;
        button.Add(outline);

        return button;
    }
}
