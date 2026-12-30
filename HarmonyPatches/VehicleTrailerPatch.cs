using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using static TransferManagerCore.CustomTransferReason;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The trailer of the game's truck shows what it carries by its gate index
    [HarmonyPatch(typeof(VehicleManager), "CreateVehicle")]
    public static class VehicleTrailerPatch
    {
        [HarmonyPostfix]
        public static void Postfix(VehicleManager __instance, ushort vehicle, TransferManager.TransferReason type, bool __result)
        {
            if (!__result || !ModUtils.IsInCity)
            {
                return;
            }

            if ((Reason)type == Reason.Cars || (Reason)type == Reason.ElectricCars)
            {
                __instance.m_vehicles.m_buffer[vehicle].m_gateIndex = 1;
            }
            else if ((Reason)type == Reason.HouseParts)
            {
                __instance.m_vehicles.m_buffer[vehicle].m_gateIndex = 9;
            }
        }
    }
}
