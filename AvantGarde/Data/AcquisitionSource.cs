using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

using AvantGarde.Ipc;

namespace AvantGarde.Data;

public enum AcquisitionSourceKind
{
    Unknown,
    Vendor,
    Craftable,
}

public readonly record struct MapLocation(uint TerritoryId, uint MapId, float X, float Y);

public readonly struct AcquisitionSourceInfo
{
    public required AcquisitionSourceKind Kind { get; init; }
    public string? ZoneName { get; init; }
    public string? JobName { get; init; }
    public MapLocation? Location { get; init; }
}

// Best-effort "how do I get this" lookup. Vendor/achievement/quest/shop sources are deferred
// to ItemVendorLocation via IPC (see ItemVendorLocationIpc); crafting is resolved locally from
// the Recipe sheet since that's plain game data. Everything else (dungeon/raid drops,
// gathering, desynthesis, etc.) isn't covered yet and falls back to Unknown.
// 只有繪製執行緒會碰（彈出視窗）；結果以道具編號快取，清單重新開啟時由 AcquisitionHints.Prefetch 清掉。
public static class AcquisitionSource
{
    private const uint FirstCraftingClassJobRow = 8;

    private static Dictionary<uint, uint>? _craftableItemToCraftType;

    private static readonly Dictionary<uint, AcquisitionSourceInfo> ResolvedCache = [];

    private static Dictionary<uint, uint> CraftableItemToCraftType => _craftableItemToCraftType ??=
        Service.DalamudDataManager.GetExcelSheet<Recipe>()!
            .Where(recipe => recipe.ItemResult.RowId != 0)
            .GroupBy(recipe => recipe.ItemResult.RowId)
            .ToDictionary(g => g.Key, g => g.First().CraftType.RowId);

    /// <summary>在載入執行緒先建好配方查表，免得第一次開彈出視窗時在繪製執行緒建。</summary>
    public static void WarmUp() => _ = CraftableItemToCraftType;

    public static void ClearCache() => ResolvedCache.Clear();

    public static AcquisitionSourceInfo Resolve(uint itemId)
    {
        if (ResolvedCache.TryGetValue(itemId, out var cached))
            return cached;

        var info = ResolveUncached(itemId);
        ResolvedCache[itemId] = info;
        return info;
    }

    private static AcquisitionSourceInfo ResolveUncached(uint itemId)
    {
        if (AcquisitionHints.TryGetCached(itemId, out var hint))
        {
            if (hint.Kind == AcquisitionHintKind.Vendor)
                return FromHint(hint);
        }
        else if (ItemVendorLocationIpc.TryGetSource(itemId, out var vendors))
        {
            // 列上沒有這一筆＝新端點不可用（舊版 ItemVendorLocation），才退回舊端點。
            return FromLegacy(vendors);
        }

        if (CraftableItemToCraftType.TryGetValue(itemId, out var craftTypeRow))
        {
            var job = Service.DalamudDataManager.GetExcelSheet<ClassJob>()!.GetRowOrDefault(craftTypeRow + FirstCraftingClassJobRow);
            return new AcquisitionSourceInfo { Kind = AcquisitionSourceKind.Craftable, JobName = job?.Name.ExtractText() is { Length: > 0 } name ? name : null };
        }

        return new AcquisitionSourceInfo { Kind = AcquisitionSourceKind.Unknown };
    }

    private static AcquisitionSourceInfo FromHint(AcquisitionHint hint)
    {
        MapLocation? location = null;
        if (hint.TerritoryId != 0 && hint.MapCoordinatesKnown)
        {
            var mapId = hint.MapId != 0 ? hint.MapId : DefaultMapOf(hint.TerritoryId);
            if (mapId != 0)
                location = new MapLocation(hint.TerritoryId, mapId, hint.MapX, hint.MapY);
        }

        return new AcquisitionSourceInfo { Kind = AcquisitionSourceKind.Vendor, ZoneName = hint.PlaceName, Location = location };
    }

    private static AcquisitionSourceInfo FromLegacy(HashSet<(uint npcId, uint territory, (float x, float y))> vendors)
    {
        string? zoneName = null;
        MapLocation? location = null;
        if (vendors.Count > 0)
        {
            // 挑選規則與列上一致（npcId 最小）；舊端點不回 MapId，只能用區域預設圖。
            var (_, territoryId, (x, y)) = vendors.OrderBy(v => v.npcId).First();
            var territory = Service.DalamudDataManager.GetExcelSheet<TerritoryType>()!.GetRowOrDefault(territoryId);
            zoneName = territory?.PlaceName.ValueNullable?.Name.ExtractText();
            if (territory is not null)
                location = new MapLocation(territoryId, territory.Value.Map.RowId, x, y);
        }

        return new AcquisitionSourceInfo { Kind = AcquisitionSourceKind.Vendor, ZoneName = zoneName, Location = location };
    }

    private static uint DefaultMapOf(uint territoryId)
        => Service.DalamudDataManager.GetExcelSheet<TerritoryType>()!.GetRowOrDefault(territoryId)?.Map.RowId ?? 0u;
}
