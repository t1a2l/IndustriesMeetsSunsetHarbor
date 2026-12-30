using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // A building that became a restaurant does not grow anymore. The ones that already stand in the city keep their settings,
    // so they can still be replaced by roads and other buildings.
    [HarmonyPatch]
    public static class RestaurantBuildingPatches
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            // the lists of the whole city, and the ones of the district styles
            yield return AccessTools.Method(typeof(BuildingManager), "ApplyRefreshBuildings");
            yield return AccessTools.Method(typeof(BuildingManager), "ApplyRefreshBuildingsStyles");
        }

        [HarmonyPrefix]
        public static void Prefix(BuildingInfo[] infos)
        {
            try
            {
                RestaurantBuildingManager.RemoveStopped(infos);
            }
            catch (Exception e)
            {
                LogHelper.Error("could not keep the restaurants from growing", e);
            }
        }
    }
}
