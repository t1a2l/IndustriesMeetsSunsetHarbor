using ColossalFramework;
using ColossalFramework.UI;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.Utils;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The buttons of the game that open the industry area panel. For a farming area they open the farming panel, like a click on the area does.
    [HarmonyPatch]
    public static class FarmingAreaPanelPatch
    {
        // without one of these buttons the others are skipped too, but the rest of the mod still gets its patches
        [HarmonyPrepare]
        public static bool Prepare()
        {
            bool found = AccessTools.Method(typeof(CityServiceWorldInfoPanel), "OpenIndustryInfoPanel") != null
                && AccessTools.Method(typeof(IndustryOverviewListItem), "OnOpenButton") != null
                && AccessTools.Field(typeof(IndustryOverviewListItem), "m_lastParkIndex") != null
                && AccessTools.Method(typeof(ParkAreaUnlockingPanel), "OnParkButtonClicked") != null;
            if (!found)
            {
                LogHelper.Error("FarmingAreaPanelPatch: a button of the game was not found, it keeps opening the industry area panel");
            }
            return found;
        }

        [HarmonyPatch(typeof(CityServiceWorldInfoPanel), "OpenIndustryInfoPanel")]
        [HarmonyPrefix]
        public static bool OpenIndustryInfoPanel(CityServiceWorldInfoPanel __instance, InstanceID ___m_InstanceID)
        {
            Vector3 position = Singleton<BuildingManager>.instance.m_buildings.m_buffer[___m_InstanceID.Building].m_position;
            InstanceID id = new()
            {
                Park = Singleton<DistrictManager>.instance.GetPark(position)
            };
            if (!FarmingWorldInfoPanel.ShowForArea(position, id))
            {
                return true;
            }
            __instance.OnCloseButton();
            return false;
        }

        [HarmonyPatch(typeof(IndustryOverviewListItem), "OnOpenButton")]
        [HarmonyPrefix]
        public static bool OnOpenButton(int ___m_lastParkIndex)
        {
            if (___m_lastParkIndex == -1)
            {
                return true;
            }
            Vector3 position = Singleton<DistrictManager>.instance.m_parks.m_buffer[___m_lastParkIndex].m_nameLocation;
            InstanceID id = new()
            {
                Park = (byte)___m_lastParkIndex
            };
            if (!FarmingWorldInfoPanel.ShowForArea(position, id))
            {
                return true;
            }
            ToolsModifierControl.cameraController.SetTarget(id, position, true);
            return false;
        }

        [HarmonyPatch(typeof(ParkAreaUnlockingPanel), "OnParkButtonClicked")]
        [HarmonyPrefix]
        public static bool OnParkButtonClicked(UIComponent component)
        {
            InstanceID id = new()
            {
                Park = (byte)component.objectUserData
            };
            return !FarmingWorldInfoPanel.ShowForArea(Singleton<DistrictManager>.instance.m_parks.m_buffer[id.Park].m_nameLocation, id);
        }
    }
}
