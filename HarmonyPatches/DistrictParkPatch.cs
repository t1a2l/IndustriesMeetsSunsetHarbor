using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The totals of this mod's resources, kept at the same moments as the game's own totals.
    // Area 0 is the whole city: it gets its totals from the industry areas, which are simulated after it.
    [HarmonyPatch(typeof(DistrictPark))]
    public static class DistrictParkPatch
    {
        private static bool IsEndOfWeek => (Singleton<SimulationManager>.instance.m_currentFrameIndex & 0xFFF) >= 3840;

        [HarmonyPatch(typeof(DistrictPark), "BaseSimulationStep")]
        [HarmonyPostfix]
        public static void BaseSimulationStep(byte parkID)
        {
            if (parkID == 0 && IsEndOfWeek)
            {
                var data = FarmingParkDataManager.GetFarmingPark(parkID);
                data.UpdateTotals();
                FarmingParkDataManager.SetCustomBuffer(parkID, data);
            }
        }

        [HarmonyPatch(typeof(DistrictPark), "IndustrySimulationStep")]
        [HarmonyPostfix]
        public static void IndustrySimulationStep(byte parkID)
        {
            var data = FarmingParkDataManager.GetFarmingPark(parkID);
            if (IsEndOfWeek)
            {
                var city = FarmingParkDataManager.GetFarmingPark(0);
                city.AddTotals(ref data);
                FarmingParkDataManager.SetCustomBuffer(0, city);
                data.UpdateTotals();
            }
            else
            {
                data.ResetBuffers();
            }
            FarmingParkDataManager.SetCustomBuffer(parkID, data);
        }
    }
}
