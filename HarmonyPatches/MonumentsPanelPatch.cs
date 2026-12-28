using HarmonyLib;
using IndustriesMeetsSunsetHarbor.AI;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The restaurant service has no build menu of its own, so restaurants stay in the monuments menu
    [HarmonyPatch]
    public static class MonumentsPanelPatch
    {
        [HarmonyPatch(typeof(MonumentsPanel), "IsServiceValid", [typeof(BuildingInfo)])]
        [HarmonyPostfix]
        public static void PanelIsServiceValid(BuildingInfo info, ref bool __result)
        {
            __result |= info.m_buildingAI is RestaurantAI;
        }

        [HarmonyPatch(typeof(MonumentsGroupPanel), "IsServiceValid", [typeof(PrefabInfo)])]
        [HarmonyPostfix]
        public static void GroupPanelIsServiceValid(PrefabInfo info, ref bool __result)
        {
            __result |= info is BuildingInfo buildingInfo && buildingInfo.m_buildingAI is RestaurantAI;
        }
    }
}
