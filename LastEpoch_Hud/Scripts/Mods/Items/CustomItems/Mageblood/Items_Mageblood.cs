using Il2Cpp;
using LastEpoch_Hud.Scripts.Core.CustomItems;
using LastEpoch_Hud.Scripts.Core.CustomItems.Affixes;
using LastEpoch_Hud.Scripts.Core.CustomItems.Mageblood;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Mageblood.Bar;
using LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Mageblood.Menu;
using MelonLoader;
using UnityEngine;

namespace LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Mageblood;

[RegisterTypeInIl2Cpp]
public class Items_Mageblood : MonoBehaviour
{
    private static readonly CustomUniqueRegistrar _registrar = new(CreateDefinition());
    private static Actor _lastPlayerActor = null;
    private static int _worldTransitionCounter = 0;

    public Items_Mageblood(System.IntPtr ptr)
        : base(ptr) { }

    private void Awake()
    {
        MagebloodConfigLoader.Load();
    }

    private void Update()
    {
        Actor currentPlayer = Refs_Manager.player_actor.IsNullOrDestroyed()
            ? null
            : Refs_Manager.player_actor;

        if (currentPlayer != _lastPlayerActor)
        {
            _lastPlayerActor = currentPlayer;
            if (currentPlayer != null)
            {
                _worldTransitionCounter++;
                MagebloodBuffs.OnSceneLoaded($"ActiveWorld_{_worldTransitionCounter}");
            }
            else
            {
                MagebloodBuffs.OnSceneLoaded("CharacterSelect");
            }
        }

        _registrar.Update();
        MagebloodMenuWriter.Tick(Time.unscaledTime);
        if (MagebloodConfigLoader.ReloadIfChanged(Time.unscaledTime))
        {
            MagebloodBuffs.MarkDirty();
        }

        MagebloodBuffs.Tick(Time.unscaledTime);
        MagebloodBarHover.Tick();
    }

    private static CustomUniqueDefinition CreateDefinition()
    {
        return new CustomUniqueDefinition
        {
            Spec = CustomUniqueSpecs.Mageblood,
            SubtypeNameKey = CustomItemLocaleKeys.MagebloodSubtype,
            UniqueNameKey = CustomItemLocaleKeys.MagebloodName,
            LoreKey = CustomItemLocaleKeys.MagebloodLore,
            Description = texts =>
                MagebloodDescription.Text(texts, MagebloodConfigLoader.Current.MaxResistances),
            Flags = () => CustomUniqueFlags.NoSettings,
            Implicits = CustomUniqueAffixes.MagebloodImplicits,
            Mods = CustomUniqueAffixes.MagebloodMods,
            TooltipEntries = () => CustomUniqueAffixes.MagebloodTooltip,
        };
    }
}