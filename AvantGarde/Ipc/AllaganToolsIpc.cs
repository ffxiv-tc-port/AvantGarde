using System;
using System.Linq;
using Dalamud.Plugin.Ipc;

namespace AvantGarde.Ipc;

// Soft integration with InventoryTools ("Allagan Tools"): used only to check whether an
// item is filed in the player's Glamour Dresser, since that storage can't be read directly
// without the in-game dresser UI being open. Everything else ownership-related (bags,
// armory chest, equipped gear, armoire) is checked locally without needing this plugin.
public static class AllaganToolsIpc
{
    private const uint GlamourChestInventoryType = 2501;

    private static readonly ICallGateSubscriber<bool> Initialized =
        Service.PluginInterface.GetIpcSubscriber<bool>("AllaganTools.IsInitialized");
    private static readonly ICallGateSubscriber<uint, bool, uint[], uint> ItemCountOwned =
        Service.PluginInterface.GetIpcSubscriber<uint, bool, uint[], uint>("AllaganTools.ItemCountOwned");

    /// <summary>每輪查詢開始時問一次；false 時整輪不要呼叫 <see cref="IsInGlamourDresser"/>。</summary>
    public static bool IsReady()
    {
        if (!Service.PluginInterface.InstalledPlugins.Any(p => p.IsLoaded && (p.InternalName == "InventoryTools" || p.InternalName == "Allagan Tools")))
            return false;

        try
        {
            return Initialized.InvokeFunc();
        }
        catch (Exception e)
        {
            Service.PluginLog.Verbose(e, "AllaganToolsIpc: IsInitialized call failed");
            return false;
        }
    }

    public static bool IsInGlamourDresser(uint itemId)
    {
        try
        {
            return ItemCountOwned.InvokeFunc(itemId, true, [GlamourChestInventoryType]) > 0;
        }
        catch (Exception e)
        {
            Service.PluginLog.Verbose(e, "AllaganToolsIpc: ItemCountOwned call failed");
            return false;
        }
    }
}
