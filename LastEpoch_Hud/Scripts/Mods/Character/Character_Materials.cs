using Il2Cpp;
using LastEpoch_Hud.Scripts.Mods.Items.AutoLoot;
using LastEpoch_Hud.Scripts.ModUI.Shell.Host;

namespace LastEpoch_Hud.Scripts.Mods.Character;

public class Character_Materials
{
    private static void EnsureItemRefs()
    {
        try
        {
            if (Refs_Manager.item_list.IsNullOrDestroyed())
            {
                var inst = ItemList.get();
                if (!inst.IsNullOrDestroyed())
                    Refs_Manager.item_list = inst;
            }
        }
        catch { }

        try
        {
            if (Refs_Manager.ground_item_manager.IsNullOrDestroyed())
            {
                var inst = GroundItemManager.instance;
                if (!inst.IsNullOrDestroyed())
                    Refs_Manager.ground_item_manager = inst;
            }
        }
        catch { }
    }

    public static void GetAllRunesX99()
    {
        SpawnNonEquipBatch(itemType: 102, quantity: 99, label: "Runes");
    }

    public static void GetAllGlyphsX99()
    {
        SpawnNonEquipBatch(itemType: 103, quantity: 99, label: "Glyphs");
    }

    public static void GetAllShardsX10()
    {
        SpawnNonEquipBatch(itemType: 101, quantity: 10, label: "Shards");
    }

    private static void SpawnNonEquipBatch(int itemType, int quantity, string label)
    {
        try
        {
            EnsureItemRefs();
            if (Refs_Manager.item_list.IsNullOrDestroyed())
            {
                Main.logger_instance?.Error($"Character_Materials : Itemlist is null ({label})");
                return;
            }

            var items = GetItemList(itemType);
            if (items.IsNullOrDestroyed() || items.subItems == null)
            {
                Main.logger_instance?.Error($"Character_Materials : No subItems for {label} (type={itemType})");
                return;
            }

            GamePauseMenu.Resume(); // Close Hud

            int spawned = 0;
            for (int i = 0; i < items.subItems.Count; i++)
            {
                var sub = items.subItems[i];
                if (sub.IsNullOrDestroyed())
                    continue;

                ForceDrop(itemType, sub.subTypeID, quantity);
                spawned++;
            }

            Main.logger_instance?.Msg($"Character_Materials : Spawned {label} ({spawned} subtypes x{quantity})");
        }
        catch (System.Exception ex)
        {
            Main.logger_instance?.Error($"Character_Materials : {label} failed: {ex.Message}");
        }
    }

    public static void AddAncientBones(int amount)
    {
        GamePauseMenu.Resume();
        try
        {
            AncientBonesTracker tracker = PlayerFinder.getAncientBonesTracker();
            if (tracker.IsNullOrDestroyed() && !Refs_Manager.player_actor.IsNullOrDestroyed())
            {
                tracker = Refs_Manager.player_actor.ancientBonesTracker;
            }
            if (tracker.IsNullOrDestroyed())
            {
                Main.logger_instance?.Error(
                    "Character_Materials : Ancient bones tracker not found"
                );
                return;
            }
            tracker.modifyAncientBones(amount);
        }
        catch (System.Exception exception)
        {
            Main.logger_instance?.Error(
                "Character_Materials : Add ancient bones failed: " + exception.Message
            );
        }
    }


    private static void ForceDrop(int type, int subtype, int quantity)
    {
        try
        {
            EnsureItemRefs();
            if (
                Refs_Manager.ground_item_manager.IsNullOrDestroyed()
                || Refs_Manager.player_actor.IsNullOrDestroyed()
            )
            {
                Main.logger_instance?.Error("Ground Item Manager or Player Actor Not Found");
                return;
            }

            var item = new ItemDataUnpacked
            {
                LvlReq = 0,
                classReq = ItemList.ClassRequirement.Any,
                itemType = (byte)type,
                subType = (ushort)subtype,
                rarity = (byte)0,
                sockets = (byte)0,
                uniqueID = (ushort)0,
            };
            item.RefreshIDAndValues();
            ItemData final_item = item.TryCast<ItemData>();
            if (final_item.IsNullOrDestroyed())
            {
                Main.logger_instance?.Error($"ForceDrop : TryCast<ItemData> returned null for type={type}, subType={subtype}");
                return;
            }

            var pos = Refs_Manager.player_actor.position();
            for (int i = 0; i < quantity; i++)
            {
                ModItemDrop.Drop(
                    Refs_Manager.ground_item_manager,
                    Refs_Manager.player_actor,
                    final_item,
                    pos
                );
            }
        }
        catch (System.Exception ex)
        {
            Main.logger_instance?.Error($"ForceDrop failed (type={type}, subType={subtype}): {ex.Message}");
        }
    }

    private static ItemList.BaseNonEquipmentItem GetItemList(int type_id)
    {
        ItemList.BaseNonEquipmentItem result = null;
        if (!Refs_Manager.item_list.IsNullOrDestroyed())
        {
            int index = 0;
            foreach (
                ItemList.BaseNonEquipmentItem n_item in Refs_Manager.item_list.nonEquippableItems
            )
            {
                if (n_item.baseTypeID == type_id)
                {
                    result = Refs_Manager.item_list.nonEquippableItems[index];
                    break;
                }
                index++;
            }
            if (result.IsNullOrDestroyed())
            {
                Main.logger_instance?.Error(
                    "Character_Materials : List with type = " + type_id + " not found"
                );
            }
        }
        else
        {
            Main.logger_instance?.Error("Character_Materials : Itemlist is null");
        }

        return result;
    }
}
