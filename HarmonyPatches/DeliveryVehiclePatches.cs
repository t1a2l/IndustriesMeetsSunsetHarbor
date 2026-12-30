using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The game and the Loading Screen Mod both run this when all assets are loaded, also when they keep the assets of the city before.
    // A saved city waits for it before it looks for its vehicles.
    [HarmonyPatch]
    public static class EssentialScenesLoadedPatch
    {
        // the method itself only makes this object, and can be compiled into the methods that call it
        private static MethodBase FindTarget()
        {
            var type = typeof(LoadingManager).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(nested => nested.Name.Contains("<EssentialScenesLoaded>"));
            return type == null ? null : AccessTools.Method(type, "MoveNext");
        }

        public static bool Prepare()
        {
            if (FindTarget() != null)
            {
                return true;
            }
            LogHelper.Error("LoadingManager.EssentialScenesLoaded not found, there are no restaurants from the list and no delivery vehicles for restaurants");
            return false;
        }

        public static MethodBase TargetMethod() => FindTarget();

        // how far the method is, 0 is the start
        private static bool IsFinished(object method)
        {
            var step = AccessTools.Field(method.GetType(), "$PC") ?? AccessTools.Field(method.GetType(), "<>1__state");
            return step != null && (int)step.GetValue(method) != 0;
        }

        public static void Prefix(object __instance)
        {
            // the game comes here twice, and after the first time the simulation is already loading the city
            if (!DeliveryVehicleManager.IsCity() || IsFinished(__instance))
            {
                return;
            }
            try
            {
                // also reads which delivery vehicles are needed
                RestaurantBuildingManager.CreateRestaurants();
            }
            catch (Exception e)
            {
                LogHelper.Error("could not make the restaurants", e);
            }
            try
            {
                DeliveryVehicleManager.CreateCopies();
            }
            catch (Exception e)
            {
                LogHelper.Error("could not make the delivery vehicles", e);
            }
        }
    }

    // Other mods also call this again, so the vehicles are kept out each time
    [HarmonyPatch(typeof(VehicleManager), "RefreshTransferVehicles")]
    public static class RefreshTransferVehiclesPatch
    {
        public static void Prefix()
        {
            try
            {
                DeliveryVehicleManager.KeepOutOfTraffic();
            }
            catch (Exception e)
            {
                LogHelper.Error("could not keep the delivery vehicles out of the traffic", e);
            }
        }
    }
}
