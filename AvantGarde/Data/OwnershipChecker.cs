using System;
using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;

using AvantGarde.Ipc;

using CabinetSheetRow = Lumina.Excel.Sheets.Cabinet;

namespace AvantGarde.Data;

// Determines whether the player already "has" a given item, for the Fashion Report gear
// list's owned/unowned highlight. Bags, armory chest, equipped gear and the armoire are
// read directly via ClientStructs since they're always resident in memory; the Glamour
// Dresser is not (it's only populated while its own game window is open), so that check
// is deferred to InventoryTools via IPC, which already keeps a persistent scanned copy.
public static unsafe class OwnershipChecker
{
    private static readonly InventoryType[] PersonalStorageContainers =
    [
        InventoryType.Inventory1, InventoryType.Inventory2, InventoryType.Inventory3, InventoryType.Inventory4,
        InventoryType.EquippedItems,
        InventoryType.ArmoryMainHand, InventoryType.ArmoryOffHand, InventoryType.ArmoryHead, InventoryType.ArmoryBody,
        InventoryType.ArmoryHands, InventoryType.ArmoryWaist, InventoryType.ArmoryLegs, InventoryType.ArmoryFeets,
        InventoryType.ArmoryEar, InventoryType.ArmoryNeck, InventoryType.ArmoryWrist, InventoryType.ArmoryRings,
        InventoryType.ArmorySoulCrystal,
    ];

    private static Dictionary<uint, uint>? _armoireItemToCabinetRow;

    // 收藏櫃查詢擲過一次就整個 session 不再查（特徵碼解不到是永久的），那部分降級成「不標示」。
    private static bool _armoireDisabled;

    private static Dictionary<uint, uint> ArmoireItemToCabinetRow => _armoireItemToCabinetRow ??=
        Service.DalamudDataManager.GetExcelSheet<CabinetSheetRow>()!
            .Where(row => row.Item.RowId != 0)
            .GroupBy(row => row.Item.RowId)
            .ToDictionary(g => g.Key, g => g.First().RowId);

    /// <summary>在載入執行緒先建好查表，免得第一次開清單時在繪製執行緒建。</summary>
    public static void WarmUp() => _ = ArmoireItemToCabinetRow;

    /// <summary>
    /// 一次算出清單裡已持有的道具；繪製迴圈只讀回傳的集合，不逐列逐幀查。
    /// </summary>
    public static HashSet<uint> ComputeOwned(IReadOnlyList<Item> items)
    {
        var owned = new HashSet<uint>();
        if (items.Count == 0) return owned;

        var personal = CollectPersonalStorage();
        var dresserReady = AllaganToolsIpc.IsReady();
        foreach (var item in items)
        {
            var itemId = item.RowId;
            if (personal.Contains(itemId) || IsInArmoire(itemId) || (dresserReady && AllaganToolsIpc.IsInGlamourDresser(itemId)))
                owned.Add(itemId);
        }

        return owned;
    }

    private static HashSet<uint> CollectPersonalStorage()
    {
        var ids = new HashSet<uint>();
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager == null) return ids;

        foreach (var containerType in PersonalStorageContainers)
        {
            var container = inventoryManager->GetInventoryContainer(containerType);
            if (container == null || !container->IsLoaded) continue;

            for (var i = 0; i < container->Size; i++)
            {
                var itemId = container->Items[i].ItemId;
                if (itemId != 0)
                    ids.Add(itemId);
            }
        }

        return ids;
    }

    private static bool IsInArmoire(uint itemId)
    {
        if (_armoireDisabled) return false;
        if (!ArmoireItemToCabinetRow.TryGetValue(itemId, out var cabinetRow)) return false;

        var uiState = UIState.Instance();
        if (uiState == null || !uiState->Cabinet.IsCabinetLoaded()) return false;

        try
        {
            return uiState->Cabinet.IsItemInCabinet((int)cabinetRow);
        }
        catch (Exception e)
        {
            _armoireDisabled = true;
            Service.PluginLog.Information(
                e, "[AvantGarde] 收藏櫃查詢失敗，本次載入期間收藏櫃裡的裝備不會標成已擁有。");
            return false;
        }
    }
}
