using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using static InfoManager;
using ColossalFramework.UI;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(InfoManager))]
    class InfoManagerPatch
    {
        [HarmonyPatch(typeof(InfoManager), "SetMode")]
        [HarmonyPrefix]
        public static bool SetMode(InfoMode mode, SubInfoMode subMode, ref InfoMode ___m_currentMode, ref SubInfoMode ___m_currentSubMode)
        {
            if (mode == RestaurantInfo.Mode && subMode == SubInfoMode.Default)
            {
                ___m_currentMode = mode;
                ___m_currentSubMode = subMode;
                Singleton<CoverageManager>.instance.SetMode(RestaurantInfo.Service, ItemClass.SubService.None, ItemClass.SubService.None, ItemClass.Level.Level3, 500f, invertDirection: false);
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(InfoManager), "ToggleModeUI")]
        [HarmonyPrefix]
        public static bool ToggleModeUI(InfoMode mode, ref InfoMode ___m_currentMode)
        {
            if (!(UIView.library != null))
            {
                return false;
            }
            if (___m_currentMode != mode)
            {
                if (___m_currentMode == RestaurantInfo.Mode)
                {
                    UIView.library.Hide("RestaurantInfoViewPanel");
                }
                if(mode == RestaurantInfo.Mode)
                {
                    UIView.library.Show("RestaurantInfoViewPanel", bringToFront: true, onlyWhenInvisible: true);
                    return false;
                } 
            }
            return true;
        }

        [HarmonyPatch(typeof(InfoManager), "IsInfoModeAvailable")]
        [HarmonyPrefix]
        public static bool IsInfoModeAvailable(InfoMode mode, ref bool __result)
        {
            if(mode == RestaurantInfo.Mode)
            {
                __result = true;
                return false;
            }
            return true;
        }
    }
}
