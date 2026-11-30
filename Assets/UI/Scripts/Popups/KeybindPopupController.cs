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
    private static string GetBindingFieldName(string inputName)
        => Normalize(inputName) switch
        {
            "resetkeybinds" => "resetKeybinds",
            "savekeybinds" => "saveKeybinds",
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

    internal static Array GetBindings(PlayerInput keybinds, string inputName)
    {
        string fieldName = GetBindingFieldName(inputName);
        if (fieldName == null)
            return null;

        FieldInfo field = typeof(PlayerInput).GetField(fieldName, InstanceFields);
        return field != null ? field.GetValue(keybinds) as Array : null;
    }

    internal static bool AddBindings(PlayerInput keybinds, string inputName)
    {
        if (keybinds == null)
            return false;
        
        string fieldName = GetBindingFieldName(inputName);
        FieldInfo field = fieldName != null
            ? typeof(PlayerInput).GetField(fieldName, InstanceFields) : null;
        if (field == null || !field.FieldType.IsArray)
            return false;
        
        Type elementType = field.FieldType.GetElementType();
        if (elementType == null)
            return false;
        
        Array bindings = field.GetValue(keybinds) as Array;
        int count = bindings?.Length ?? 0;
        object newBinding = elementType == typeof(string)
            ? string.Empty : Activator.CreateInstance(elementType);
        if (newBinding == null)
            return false;
        if (newBinding is HoldableButtonInput holdable && bindings != null)
            for (int i = 0; i < bindings.Length; i++)
                if (bindings.GetValue(i) is HoldableButtonInput existing)
                {
                    holdable.pressTime = existing.pressTime;
                    break;
                }
        
        Array expanded = Array.CreateInstance(elementType, count + 1);
        if (bindings != null)
            Array.Copy(bindings, expanded, count);
        
        expanded.SetValue(newBinding, count);
        field.SetValue(keybinds, expanded);
        keybinds.RebuildActions();
        return true;
    }

    internal static bool RemoveBinding(PlayerInput keybinds, string inputName, int bindingIndex)
    {
        if (keybinds == null)
            return false;
        
        Array bindings = GetBindings(keybinds, inputName);
        string fieldName = GetBindingFieldName(inputName);
        FieldInfo field = fieldName != null
            ? typeof(PlayerInput).GetField(fieldName, InstanceFields) : null;
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length || field == null)
            return false;
        
        Array remaining = Array.CreateInstance(bindings.GetType().GetElementType(), bindings.Length - 1);
        if (bindingIndex > 0)
            Array.Copy(bindings, 0, remaining, 0, bindingIndex);
        
        int remainingAfter = bindings.Length - bindingIndex - 1;
        if (remainingAfter > 0)
            Array.Copy(bindings, bindingIndex + 1, remaining, bindingIndex, remainingAfter);
        
        field.SetValue(keybinds, remaining);
        keybinds.RebuildActions();
        return true;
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
