using System;
using ColossalFramework.DataBinding;
using ColossalFramework.UI;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Only pictures, so it is applied on its own: when it fails, all other patches still work.
    public static class BuildingTooltipIconsPatch
    {
        public static void Apply(Harmony harmony)
        {
            try
            {
                var original = AccessTools.Method(typeof(BindPropertyByKey), "SetProperties", [typeof(UIComponent), typeof(string)]);
                harmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(typeof(BuildingTooltipIconsPatch), nameof(Postfix))));
            }
            catch (Exception e)
            {
                LogHelper.Error("The icons in the building tooltips are not available: " + e);
            }
        }

        // runs when a tooltip is filled in, not every frame
        public static void Postfix(BindPropertyByKey __instance, string keyString)
        {
            try
            {
                BuildingTooltipIcons.Refresh(__instance, keyString);
            }
            catch (Exception e)
            {
                LogHelper.Error("BuildingTooltipIcons Error: " + e);
            }
        }
    }
}
