using System;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Only pictures, so it is applied on its own: when it fails, all other patches still work.
    public static class IndustryInfoViewPanelPatch
    {
        public static void Apply(Harmony harmony)
        {
            try
            {
                // the game calls it when the panel opens, when another tab is chosen and when the language changes
                var original = AccessTools.Method(typeof(IndustryInfoViewPanel), "RefreshResourceIcons");
                harmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(typeof(IndustryInfoViewPanelPatch), nameof(Postfix))));
            }
            catch (Exception e)
            {
                LogHelper.Error("The added materials in the industry info view are not available: " + e);
            }
        }

        public static void Postfix(IndustryInfoViewPanel __instance)
        {
            try
            {
                IndustryInfoIcons.Refresh(__instance);
            }
            catch (Exception e)
            {
                LogHelper.Error("IndustryInfoIcons Error: " + e);
            }
        }
    }
}
