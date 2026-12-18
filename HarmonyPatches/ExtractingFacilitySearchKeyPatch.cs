using HarmonyLib;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The game finds the other appearances of a field by what it gives, and expects grain from all of them.
    [HarmonyPatch(typeof(ExtractingFacilityAI), "SearchKey", MethodType.Getter)]
    public static class ExtractingFacilitySearchKeyPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ExtractingFacilityAI __instance, ref uint __result)
        {
            if ((CustomTransferReason.Reason)__instance.m_outputResource is CustomTransferReason.Reason.Fruits or CustomTransferReason.Reason.Vegetables or CustomTransferReason.Reason.Cotton)
            {
                __result = (__result & 0xFF00FFFF) | ((uint)TransferManager.TransferReason.Grain << 16);
            }
        }
    }
}
