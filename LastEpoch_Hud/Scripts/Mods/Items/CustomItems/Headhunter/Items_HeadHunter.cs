using Il2Cpp;
using LastEpoch_Hud.Scripts.Core.CustomItems;
using LastEpoch_Hud.Scripts.Core.CustomItems.Affixes;
using LastEpoch_Hud.Scripts.Core.CustomItems.Headhunter;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Headhunter.Bar;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Headhunter.Buffs;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Headhunter.Kills;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Headhunter.Probe;
using LastEpoch_Hud.Scripts.ModUI;
using MelonLoader;
using UnityEngine;


namespace LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Headhunter;

[RegisterTypeInIl2Cpp]
public class Items_HeadHunter : MonoBehaviour
{
    private const double ScenePollSeconds = 0.25;

    private static readonly CustomUniqueRegistrar _registrar = new(CreateDefinition());

    private static readonly HeadhunterActiveSceneGate _sceneGate = new();

    private static readonly IntervalGate _scenePoll = new(ScenePollSeconds);

    public Items_HeadHunter(System.IntPtr ptr)
        : base(ptr) { }

    private static Actor _lastPlayerActor = null;
    private static int _fallbackSceneCounter = 0;

    private void Awake()
    {
        HeadhunterConfigLoader.Load();
    }

    /// <summary>Polls player/world transition safely without calling SceneManager.GetActiveScene().</summary>
    private static void PollActiveScene(double now)
    {
        if (!_scenePoll.IsDue(now))
        {
            return;
        }

        Actor currentPlayer = Refs_Manager.player_actor.IsNullOrDestroyed()
            ? null
            : Refs_Manager.player_actor;

        if (currentPlayer == _lastPlayerActor)
        {
            return;
        }

        bool exitedCharacter = (_lastPlayerActor != null && currentPlayer == null);
        _lastPlayerActor = currentPlayer;

        HeadhunterIconLoads.AllowRetry();

        if (exitedCharacter)
        {
            HeadhunterBuffClearer.ClearAll(HeadhunterConfigLoader.Resolved);
            if (ModSettings.Debug.Enabled.Value)
            {
                Main.logger_instance?.Msg("Headhunter run state reset");
            }
            return;
        }

        if (currentPlayer != null)
        {
            _fallbackSceneCounter++;
            string safeSceneName = $"ActiveWorld_{_fallbackSceneCounter}";
            if (_sceneGate.TryEnter(_fallbackSceneCounter, safeSceneName))
            {
                HeadhunterTimerPause.OnActiveSceneChanged(safeSceneName, Time.unscaledTime);
                HeadhunterProbe.OnActiveSceneChanged(safeSceneName, Time.unscaledTime);
            }
        }
    }

    private void Update()
    {
        _registrar.Update();
        HeadhunterKillSource.EnsureHooked();
        HeadhunterConfigLoader.ReloadIfChanged(Time.unscaledTime);
        PollActiveScene(Time.unscaledTime);
        HeadhunterTimerPause.Tick(Time.unscaledTime);
        HeadhunterBuffBar.Tick(Time.unscaledTime);
        HeadhunterBarHover.Tick();
        HeadhunterHeartbeat.Tick(Time.unscaledTime);
        HeadhunterProbe.Tick(Time.unscaledTime);
        MonsterModDump.Tick(Time.unscaledTime);
    }


    private static CustomUniqueDefinition CreateDefinition()
    {
        return new CustomUniqueDefinition
        {
            Spec = CustomUniqueSpecs.Headhunter,
            SubtypeNameKey = CustomItemLocaleKeys.HeadhunterSubtype,
            UniqueNameKey = CustomItemLocaleKeys.HeadhunterName,
            LoreKey = CustomItemLocaleKeys.HeadhunterLore,
            Description = HeadhunterLocales.Description,
            Flags = () =>
                new CustomUniqueFlags(
                    Save_Manager.instance.data.Items.Headhunter.WeaverWill,
                    Save_Manager.instance.data.Items.Headhunter.UniqueDrop,
                    Save_Manager.instance.data.Items.Headhunter.BaseDrop
                ),
            Implicits = CustomUniqueAffixes.HeadhunterImplicits,
            Mods = CustomUniqueAffixes.HeadhunterMods,
            TooltipEntries = () => CustomUniqueAffixes.HeadhunterTooltip,
        };
    }
}
