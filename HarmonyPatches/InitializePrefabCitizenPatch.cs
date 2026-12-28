using System;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(CitizenInfo), "InitializePrefab")]
    public static class InitializePrefabCitizenPatch
    {
        public static void Prefix(CitizenInfo __instance)
        {
            try
            {
                var component = __instance.GetComponent<PrefabAI>();
                if (component != null && component is RestaurantDeliveryPersonAI)
                {
                    __instance.m_class = RestaurantInfo.GetItemClass(__instance.m_class);
                    // the restaurant service shares its citizen group with hippies, so keep the delivery person out of the random groups
                    __instance.m_placementStyle = ItemClass.Placement.Procedural;
                }
            }
            catch (Exception e)
            {
                LogHelper.Error(e.ToString());
            }
        }

    }
}