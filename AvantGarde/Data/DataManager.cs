using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace AvantGarde.Data;

/*
TODO: Structure of FashionCheck AtkValues (as of Endwalker), 
    for future automatic submission implementation:
    [0] Weekly Theme
    [1] Sub-struct for every gear piece
        [0] Bool - Hint active
        [1] String - Hint
------> [2] UInt - Score stamp (0 is Gold, 4 is Low, 5 is None)
        [3] UInt - unk
        [4] String - Slot
        [5] UInt - unk
        [6] UInt - unk
------> [7] UInt - Dye ID
        [8] UInt - unk (Connected to dye)
        [9] Bool - unk
        [10] Bool - unk
    [122] Remaining Attempts
    [123] High Score
    [124-132] Irrelevant
*/

/// <summary>
/// 時尚品鑑的道具清單與「提示分類 → 道具編號」對照。
/// 對照表全部來自內建資源、建構子同步建好後不再修改，所以繪製執行緒讀它不必加鎖。
/// 資料出處與授權見 repo 根目錄 <c>THIRD_PARTY_NOTICES.md</c>（同一份也嵌在 DLL 裡）。
/// </summary>
public class DataManager
{
    public readonly List<Item> Items;

    /// <summary>鍵＝<c>FashionCheckThemeCategory</c> 列號；值＝該分類已知的道具編號（可能是空清單）。</summary>
    public readonly Dictionary<uint, List<int>> CategoryData;

    // 舊試算表快照：第 N 筆資料列＝分類 N（沿用原本下載版的對應方式）。
    private const string SheetSnapshotResource = "AvantGarde.Data.FashionSheet-snapshot-20261206.csv";
    // FFXIVGachaSpreadsheet 的 FashionReport.json 轉出來的表：第一欄是分類編號。
    private const string GachaResource = "AvantGarde.Data.FashionReport-gacha-20261206.csv";

    public DataManager()
    {
        var itemSheet = Service.DalamudDataManager.GetExcelSheet<Item>()!;

        // Get all equipable items relevant for Fashion Report
        Items = itemSheet
            .Where(item => item.EquipSlotCategory.RowId != 0 && item.EquipSlotCategory.Value!.SoulCrystal == 0
                                                             && item.EquipSlotCategory.Value!.MainHand == 0
                                                             && item.EquipSlotCategory.Value!.OffHand == 0).ToList();
        Service.PluginLog.Debug($"Number of items loaded: {Items.Count}");

        CategoryData = LoadCategoryData(itemSheet);
    }

    private sealed class ParseStats
    {
        public int Rows;
        public int EmptyRows;
        public int BadRows;
    }

    private static Dictionary<uint, List<int>> LoadCategoryData(ExcelSheet<Item> itemSheet)
    {
        var merged = new Dictionary<uint, HashSet<int>>();
        var sheet = ReadResource(SheetSnapshotResource, keyFromLineNumber: true, merged);
        var emptyBeforeGacha = merged.Count(kv => kv.Value.Count == 0);
        var gacha = ReadResource(GachaResource, keyFromLineNumber: false, merged);
        var filled = emptyBeforeGacha - merged.Count(kv => kv.Value.Count == 0);

        // 台服還沒有（或名稱為空＝還沒開放）的道具不列，免得清單出現沒有名字的一列。
        var dropped = 0;
        var result = new Dictionary<uint, List<int>>(merged.Count);
        foreach (var (category, ids) in merged)
        {
            var kept = new List<int>(ids.Count);
            foreach (var id in ids)
            {
                if (id > 0 && itemSheet.GetRowOrDefault((uint)id) is { } item && !item.Name.IsEmpty)
                    kept.Add(id);
                else
                    dropped++;
            }
            kept.Sort();
            result[category] = kept;
        }

        Service.PluginLog.Information(
            $"[FashionData] 內建分類資料：舊試算表快照 {sheet.Rows} 列（空 {sheet.EmptyRows}、壞 {sheet.BadRows}），" +
            $"新資料庫 {gacha.Rows} 列（空 {gacha.EmptyRows}、壞 {gacha.BadRows}）；合併後 {result.Count(kv => kv.Value.Count > 0)}/{result.Count} 類有清單，" +
            $"新資料庫補上 {filled} 類，略過台服不存在或名稱為空的道具 {dropped} 筆。");
        return result;
    }

    /// <summary>
    /// 讀一份 <c>分類,"編號,編號,…"</c> 格式的內建 CSV，聯集進 <paramref name="merged"/>。
    /// 壞列（欄數不對、分類或任一編號解析失敗）整列略過並計數，不擲例外。
    /// </summary>
    private static ParseStats ReadResource(string name, bool keyFromLineNumber, Dictionary<uint, HashSet<int>> merged)
    {
        var stats = new ParseStats();
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null)
        {
            Service.PluginLog.Error($"[FashionData] 找不到內建資源 {name}，這份資料的分類清單會是空的。");
            return stats;
        }

        using var reader = new StreamReader(stream);
        string? line;
        for (uint lineNumber = 0; (line = reader.ReadLine()) != null; lineNumber++)
        {
            if (lineNumber == 0)
                continue;
            stats.Rows++;

            var row = line.Split(',', 2);
            if (row.Length < 2)
            {
                stats.BadRows++;
                continue;
            }

            uint category;
            if (keyFromLineNumber)
                category = lineNumber;
            else if (!uint.TryParse(row[0], out category) || category == 0)
            {
                stats.BadRows++;
                continue;
            }

            var value = row[1].Trim().Trim('"');
            if (value.Length == 0 || value == "#N/A")
            {
                stats.EmptyRows++;
                merged.TryAdd(category, []);
                continue;
            }

            var ids = new List<int>();
            var bad = false;
            foreach (var token in value.Split(','))
            {
                if (!int.TryParse(token.Trim(), out var id))
                {
                    bad = true;
                    break;
                }
                ids.Add(id);
            }
            if (bad)
            {
                stats.BadRows++;
                continue;
            }

            if (!merged.TryGetValue(category, out var set))
                merged[category] = set = [];
            set.UnionWith(ids);
        }
        return stats;
    }
}
