using HarmonyLib;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(PackageHelper))]
    public static class PackageHelperPatch
    {
        // Restaurant assets were saved with a type of the More Transfer Reasons mod. Without that mod the type is unknown, and the asset would not load.
        // The game and Loading Screen Mod both ask here for unknown types. The saved value is a number, which RestaurantRecipes updates later.
        [HarmonyPatch(typeof(PackageHelper), "ResolveLegacyTypeHandler")]
        [HarmonyPostfix]
        public static void ResolveLegacyTypeHandler(string type, ref string __result)
        {
            if (type.StartsWith("MoreTransferReasons.ExtendedTransferManager+TransferReason,"))
            {
                __result = typeof(int).AssemblyQualifiedName;
            }
        }
    }
}
