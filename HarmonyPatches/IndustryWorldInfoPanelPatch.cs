using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The game asks for the word "tons" without the material, so animals and cars get their own text here
    [HarmonyPatch(typeof(IndustryWorldInfoPanel), "FormatResourceWithUnit")]
    public static class IndustryWorldInfoPanelPatch
    {
        [HarmonyPostfix]
        public static void Postfix(uint amount, TransferManager.TransferReason type, ref string __result)
        {
            string counted = ResourceUnits.FormatCounted((CustomTransferReason.Reason)type, amount);
            if (!string.IsNullOrEmpty(counted))
            {
                __result = counted;
            }
        }
    }
}
