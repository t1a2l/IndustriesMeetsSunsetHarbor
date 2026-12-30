using ColossalFramework.Globalization;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch]
    public static class LocalePatch
    {
        [HarmonyPatch(typeof(Locale), "Get", [typeof(string), typeof(string)], [ArgumentType.Normal, ArgumentType.Normal])]
        [HarmonyPrefix]
        public static bool Get(Locale __instance, string id, string key, ref string __result)
        {
            // only in a city, as the menu and the asset editor keep the texts of the game
            if ((id == "WAREHOUSEPANEL_RESOURCE" || id == "RESOURCEDESCRIPTION") && ModUtils.IsInCity)
            {
                if (id == "WAREHOUSEPANEL_RESOURCE")
                {
                    if (int.TryParse(key, out int num))
                    {
                        var name = ResourceUtils.GetTransferReasonName(num);
                        if (!string.IsNullOrEmpty(name))
                        {
                            __result = name;
                            return false;
                        }
                    }
                    if (key == "AnimalProducts")
                    {
                        __result = "RedMeat";
                        return false;
                    }
                    if (key == "LuxuryProducts")
                    {
                        __result = "Jewelry";
                        return false;
                    }
                }
                else if (id == "RESOURCEDESCRIPTION")
                {
                    if (int.TryParse(key, out int num))
                    {
                        var name = ResourceUtils.GetTransferReasonDescription(num);
                        if (!string.IsNullOrEmpty(name))
                        {
                            __result = name;
                            return false;
                        }
                    }
                    if (key == "Grain")
                    {
                        __result = "Grain is produced by Wheat Fields.";
                        return false;
                    }
                    if (key == "Crops")
                    {
                        __result = "Crops are produced by Wheat Fields.";
                        return false;
                    }
                    if (key == "AnimalProducts")
                    {
                        __result = "Red Meat is produced by Slaughterhouses.";
                        return false;
                    }
                    if (key == "LuxuryProducts")
                    {
                        __result = "Jewelry is produced in a Jewelry Workshop and requires Metals, Glass, Chemical Products and Leather/Cotton.";
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
