using System;

public static class GameState
{
    public static event Action<bool> MainMenuActiveStateChanged;
    public static event Action<bool> PauseStateChanged;

    public static event Action AnyUiClosed;
    public static event Action AllUisClosed;


    private static bool isMainMenuActive = false;
    private static bool isPaused = false;


    public static bool IsMainMenuActive => isMainMenuActive;
    public static bool IsPaused => isPaused;


    public static void SetMainMenuActive(bool newState)
    {
        if (isMainMenuActive == newState)
            return;
        isMainMenuActive = newState;
        MainMenuActiveStateChanged?.Invoke(isMainMenuActive);
        AnyUiClosed?.Invoke();
        HaveAllUisClosed();
    }
    public static void SetPaused(bool newState)
    {
        if (isPaused == newState)
            return;
        isPaused = newState;
        PauseStateChanged?.Invoke(isPaused);
        AnyUiClosed?.Invoke();
        HaveAllUisClosed();
    }



    public static bool IsAnyUiOpen
        => IsPaused || IsMainMenuActive;

    private static void HaveAllUisClosed()
    {
        if (!IsAnyUiOpen)
            AllUisClosed?.Invoke();
    }
}
