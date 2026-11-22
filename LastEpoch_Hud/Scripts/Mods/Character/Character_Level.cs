using System;
using Il2Cpp;
using LastEpoch_Hud.Scripts.ModUI.Shell.Host;

namespace LastEpoch_Hud.Scripts.Mods.Character;

public class Character_Level
{
    private static readonly int max_level = 100;

    private static ExperienceTracker ResolveTracker()
    {
        if (!Refs_Manager.exp_tracker.IsNullOrDestroyed())
            return Refs_Manager.exp_tracker;

        try
        {
            var tracker = PlayerFinder.getExperienceTracker();
            if (!tracker.IsNullOrDestroyed())
            {
                Refs_Manager.exp_tracker = tracker;
                return tracker;
            }
        }
        catch { }

        return null;
    }

    private static void StepSingleLevel(ExperienceTracker tracker)
    {
        int beforeLevel = tracker.CurrentLevel;
        if (beforeLevel >= max_level)
            return;

        try
        {
            tracker.LevelUp(true);
        }
        catch { }

        if (tracker.CurrentLevel <= beforeLevel)
        {
            try
            {
                long delta = tracker.NextLevelExperience - tracker.CurrentExperience;
                if (delta <= 0)
                    delta = 1000L;
                tracker.GainExpDirect(delta);
            }
            catch (Exception ex)
            {
                ErrorLog.Report(ex, "Character_Level step");
            }
        }
    }

    public static void LevelUpOnce()
    {
        var tracker = ResolveTracker();
        if (tracker == null)
        {
            Main.logger_instance?.Msg("Character_Level : ExperienceTracker not available");
            return;
        }

        if (!CanLevelUp())
        {
            Main.logger_instance?.Msg("Hud Manager : Character already max level");
            return;
        }

        GamePauseMenu.Resume(); //Close Hud
        StepSingleLevel(tracker);
    }

    public static void LevelUpToLevel(int level)
    {
        var tracker = ResolveTracker();
        if (tracker == null)
        {
            Main.logger_instance?.Msg("Character_Level : ExperienceTracker not available");
            return;
        }

        if (!CanLevelUp())
        {
            Main.logger_instance?.Msg("Hud Manager : Character already max level");
            return;
        }

        GamePauseMenu.Resume(); //Close Hud
        if (level > max_level)
            level = max_level;

        int safety = 0;
        while (!tracker.IsNullOrDestroyed() && tracker.CurrentLevel < level && safety < max_level)
        {
            int prev = tracker.CurrentLevel;
            StepSingleLevel(tracker);
            if (tracker.CurrentLevel <= prev)
                break;
            safety++;
        }
    }

    public static void LevelUptoMax()
    {
        LevelUpToLevel(max_level);
    }

    private static bool CanLevelUp()
    {
        var tracker = ResolveTracker();
        if (tracker == null)
            return false;

        return tracker.CurrentLevel < max_level;
    }
}