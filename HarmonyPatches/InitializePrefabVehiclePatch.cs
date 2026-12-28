using System;
using HarmonyLib;
using UnityEngine;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(VehicleInfo), "InitializePrefab")]
    public static class InitializePrefabVehiclePatch
    {
        public static void Prefix(VehicleInfo __instance)
        {
            try
            {
                var component = __instance.GetComponent<PrefabAI>();
                if (component != null && component is RestaurantDeliveryVehicleAI)
                {
                    __instance.m_class = RestaurantInfo.GetItemClass(__instance.m_class);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

    }
}