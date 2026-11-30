using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using static KeybindBindingApplier;
using static KeybindBindingEntryAccess;
using static KeybindDeviceTypeResolver;
using static KeybindPopupControlFieldBuilder;

public static class KeybindPopupController
{
    internal static Array GetBindings(PlayerInput keybinds, string inputName)
    {
        string fieldName = Normalize(inputName) switch
        {
            "resetkeybinds" => "resetKeybinds",
            "pause" => "pauseBindings",
            "movecursor" => "moveCursorBindings",
            "scroll" => "scrollBindings",
            "menuselect" => "menuSelectBindings",
            "menuback" => "menuBackBindings",
            "menucontext" => "menuContextBindings",
            "move" => "moveBindings",
            "jump" => "jumpBindings",
            "movecamera" => "moveCamera",
            "handmode" => "handModeBindings",
            "resetmotioncalibration" => "resetMotionCalibration",
            "movehand" => "moveHand",
            "grab" => "grabBindings",
            "pose1" => "pose1Bindings",
            "pose2" => "pose2Bindings",
            "pose3" => "pose3Bindings",
            "pose4" => "pose4Bindings",
            _ => null
        };
        if (fieldName == null)
            return null;

        FieldInfo field = typeof(PlayerInput).GetField(fieldName, InstanceFields);
        return field != null ? field.GetValue(keybinds) as Array : null;
    }

    public static void Show(
        PlayerInput keybinds,
        string inputName,
        int bindingIndex,
        string title,
        VisualTreeAsset contentAsset,
        VisualTreeAsset rowAsset,
        Action onApplied)
    {
        if (keybinds == null)
            return;
        if (contentAsset == null || rowAsset == null)
        {
            Debug.LogError("Keybind popup UXML assets are not assigned.");
            return;
        }

        Array bindings = GetBindings(keybinds, inputName);
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length)
        {
            Debug.LogError($"Cannot find binding {bindingIndex} for '{inputName}'.");
            return;
        }

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null)
            return;

        string[] options = GetOptions(inputName, entry);
        if (options.Length == 0)
            return;

        TemplateContainer content = contentAsset.CloneTree();
        VisualElement rows = content.Q<VisualElement>("BindingRows");
        if (rows == null)
        {
            Debug.LogError("Keybind popup content is missing BindingRows.");
            return;
        }

        TemplateContainer row = rowAsset.CloneTree();
        DropdownSelector selector = row.Q<DropdownSelector>("BindingSelector");
        VisualElement controlFieldsContainer = row.Q<VisualElement>("ControlFields");
        Button recordButton = row.Q<Button>("RecordButton");
        if (selector == null || controlFieldsContainer == null || recordButton == null)
        {
            Debug.LogError("Keybind popup row needs BindingSelector, ControlFields and RecordButton.");
            return;
        }

        List<ControlField> controlFields = new();
        selector.SetOptions(options, GetCurrentType(entry));
        RefreshControlFields(controlFieldsContainer, controlFields, selector.value, entry, true);
        
        selector.RegisterValueChangedCallback(evt =>
        {
            RefreshControlFields(controlFieldsContainer, controlFields, evt.newValue, entry, false);
        });

        rows.Add(row);

        string popupId = $"keybind-{Normalize(inputName)}-{bindingIndex}";
        KeybindInputRecorder recorder = null;

        void SetRecordingState(bool recording)
        {
            keybinds.SetActionsEnabled(!recording);
            selector.SetEnabled(!recording);
            foreach (ControlField field in controlFields)
                field.Selector.SetEnabled(!recording);
            
            recordButton.SetEnabled(!recording);
            recordButton.text = recording ? "Listening..." : "Record";
            PopupManager.SetComplexPopupButtonEnabled(popupId, "Confirm", !recording);
        }

        void StopRecording()
        {
            recorder?.Dispose();
            recorder = null;
            SetRecordingState(false);
        }

        recordButton.clicked += () =>
        {
            if (recorder != null)
                return;
            foreach (ControlField field in controlFields)
                field.Selector.SetValueWithoutNotify("#");
            
            SetRecordingState(true);
            recorder = new(
                options,
                entry,
                controlFields,
                deviceType =>
                {
                    selector.SetValueWithoutNotify(deviceType);
                    RefreshControlFields(controlFieldsContainer, controlFields, deviceType, entry, false);
                    SetRecordingState(true);
                },
                (field, label) => field.Selector.SetValueWithoutNotify(label),
                StopRecording
            );
            recorder.Start();
        };

        PopupManager.ShowComplex(
            popupId, title, content,
            new PopupButton("Confirm", () =>
            {
                string selectedType = selector.value;
                if (!string.IsNullOrWhiteSpace(selectedType) && ApplySelectedControls(keybinds, inputName, bindingIndex, selectedType, controlFields))
                {
                    keybinds.RebuildActions();
                    onApplied?.Invoke();
                }
            }),
            new PopupButton("Cancel", null)
        );
        PopupManager.SetComplexPopupOnClosed(popupId, StopRecording);
    }

    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        StringBuilder result = new(value.Length);
        foreach (char character in value)
            if (char.IsLetterOrDigit(character))
                result.Append(char.ToLowerInvariant(character));
        return result.ToString();
    }
}
