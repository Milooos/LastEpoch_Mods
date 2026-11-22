namespace LastEpoch_Hud.Scripts.Core.ModUI;

/// <summary>Decides the mod-menu open flag from the F3, Esc and scene state.</summary>
public static class MenuToggle
{
    public static bool Next(
        bool open,
        bool inGameScene,
        bool hudReady,
        bool menuKeyDown,
        bool escapeDown
    )
    {
        if (!hudReady)
        {
            return false;
        }
        return (open != menuKeyDown) && !escapeDown;
    }
}