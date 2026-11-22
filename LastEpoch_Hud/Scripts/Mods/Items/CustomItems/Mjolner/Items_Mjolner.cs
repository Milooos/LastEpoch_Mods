using Il2Cpp;
using LastEpoch_Hud.Scripts.Core.CustomItems;
using LastEpoch_Hud.Scripts.Core.CustomItems.Affixes;
using MelonLoader;
using UnityEngine;

namespace LastEpoch_Hud.Scripts.Mods.Items.CustomItems.Mjolner;

[RegisterTypeInIl2Cpp]
public class Items_Mjolner : MonoBehaviour
{
    private static readonly CustomUniqueRegistrar _registrar = new(CreateDefinition());
    private static Actor _lastPlayerActor = null;

    public Items_Mjolner(System.IntPtr ptr)
        : base(ptr) { }

    internal static Ability[] GetTriggerAbilities()
    {
        return MjolnerTrigger.Abilities;
    }

    private void Awake()
    {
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
                MjolnerHitEvents.MarkSceneLoaded();
            }
        }

        _registrar.Update();
        MjolnerHitEvents.Update();
    }

    private static CustomUniqueDefinition CreateDefinition()
    {
        return new CustomUniqueDefinition
        {
            Spec = CustomUniqueSpecs.Mjolner,
            UniqueNameKey = CustomItemLocaleKeys.MjolnerName,
            LoreKey = CustomItemLocaleKeys.MjolnerLore,
            Description = MjolnerLocales.CurrentDescription,
            Flags = () =>
                new CustomUniqueFlags(
                    Save_Manager.instance.data.Items.Mjolner.WeaverWill,
                    Save_Manager.instance.data.Items.Mjolner.UniqueDrop,
                    true
                ),
            Mods = CustomUniqueAffixes.MjolnerMods,
            TooltipEntries = () => CustomUniqueAffixes.MjolnerTooltip,
        };
    }
}