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
            LogHelper.Error("LoadingManager.EssentialScenesLoaded not found, there are no delivery vehicles for restaurants");
            return false;
        }

        public static MethodBase TargetMethod() => FindTarget();

        public static void Prefix()
        {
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
