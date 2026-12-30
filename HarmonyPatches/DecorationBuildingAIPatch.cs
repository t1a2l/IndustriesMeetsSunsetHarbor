using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(DecorationBuildingAI))]
    public static class DecorationBuildingAIPatch
    {
        [HarmonyPatch(typeof(DecorationBuildingAI), "CreateBuilding")]
        [HarmonyPostfix]
        public static void CreateBuilding(ushort buildingID)
        {
            if (Mod.inGame)
            {
                // the building tool connects the part to its main building only after this
                Singleton<SimulationManager>.instance.AddAction(() => BuildingPartManager.MakeSelectable(buildingID));
            }
        }
    }
}
