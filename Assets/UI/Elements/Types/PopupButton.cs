

using System;

public sealed class PopupButton
{
    public string Text { get; private set; }
    public Action OnClick { get; private set; }
    public Func<bool> DisplayCondition { get; }

    public bool ShouldDisplay => DisplayCondition?.Invoke() ?? true;

    public PopupButton(string text, Action onClick, Func<bool> displayCondition = null)
    {
        Text = text;
        OnClick = onClick;
        DisplayCondition = displayCondition;
    }
}
