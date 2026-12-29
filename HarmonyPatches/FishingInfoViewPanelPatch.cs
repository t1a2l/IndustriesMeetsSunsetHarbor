using System;
using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Only pictures, so it is applied on its own: when it fails, all other patches still work.
    public static class FishingInfoViewPanelPatch
    {
        public static void Apply(Harmony harmony)
        {
            try
            {
                var original = AccessTools.Method(typeof(FishingInfoViewPanel), "OnInfoModeChanged");
                harmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(typeof(FishingInfoViewPanelPatch), nameof(Postfix))));
                harmony.Patch(AccessTools.Method(typeof(FishingInfoViewPanel), "Start"), postfix: new HarmonyMethod(AccessTools.Method(typeof(FishingInfoViewPanelPatch), nameof(PostStart))));
            }
            catch (Exception e)
            {
                LogHelper.Error("The production chain in the fishing info view is not available: " + e);
            }
        }

        // the panel only listens to the info view from here on, so the first time may already be over
        public static void PostStart(FishingInfoViewPanel __instance)
        {
            if (Singleton<InfoManager>.exists)
            {
                Postfix(__instance, Singleton<InfoManager>.instance.CurrentMode);
            }
        }

        public static void Postfix(FishingInfoViewPanel __instance, InfoManager.InfoMode mode)
        {
            // the game calls it for every info view
            if (mode != InfoManager.InfoMode.Fishing)
            {
                return;
            }
            try
            {
                FishingInfoChain.Refresh(__instance);
            }
            catch (Exception e)
            {
                LogHelper.Error("FishingInfoChain Error: " + e);
            }
        }
    }
}
