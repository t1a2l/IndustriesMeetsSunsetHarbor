using ColossalFramework.Globalization;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch]
    public static class WarehouseWorldInfoPanelPatch
    {
        // the info view uses the game's own text, which says that these can't be imported
        [HarmonyPatch(typeof(WarehouseWorldInfoPanel), "GenerateResourceDescription")]
        [HarmonyPostfix]
        public static void GenerateResourceDescription(TransferManager.TransferReason resource, ref string __result)
        {
            __result = __result.Replace(Locale.Get("RESOURCE_CANNOTBEIMPORTED"), UILabelUtils.GetImportText((CustomTransferReason.Reason)resource));
        }
    }
}
