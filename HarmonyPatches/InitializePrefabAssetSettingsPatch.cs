using System;
using System.Reflection;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Settings that some assets were saved without. The build menu is made from the prefabs later, so it already sees the changed tab.
    [HarmonyPatch(typeof(BuildingInfo), "InitializePrefab")]
    public static class InitializePrefabAssetSettingsPatch
    {
        private static readonly FieldInfo m_categoryField = AccessTools.Field(typeof(PrefabInfo), "m_UICategory");

        [HarmonyPrefix]
        public static void Prefix(BuildingInfo __instance)
        {
            try
            {
                var buildingAI = __instance.GetComponent<PrefabAI>();
                if (buildingAI is AquacultureFarmAI || buildingAI is AquacultureExtractorAI)
                {
                    SetMissingCategory(__instance, "IndustryFishing");
                }
                else if (buildingAI is ExtendedUniqueFactoryAI && __instance.name.Contains("BioPlastic Factory"))
                {
                    SetMissingCategory(__instance, "IndustryUniqueFactory");
                }
                // the glass part of the bioreactor is a power plant without any fuel, so only the one that burns crops is changed
                else if (buildingAI is PowerPlantAI powerPlantAI && powerPlantAI.m_resourceType == TransferManager.TransferReason.Grain && __instance.name.Contains("Algae Bioreactor"))
                {
                    powerPlantAI.m_resourceType = (TransferManager.TransferReason)CustomTransferReason.Reason.Algae;
                }
            }
            catch (Exception e)
            {
                LogHelper.Error("InitializePrefabAssetSettingsPatch Error: " + e.ToString());
            }
        }

        // an asset with a tab of its own keeps it
        private static void SetMissingCategory(BuildingInfo info, string category)
        {
            var savedCategory = (string)m_categoryField.GetValue(info);
            if (string.IsNullOrEmpty(savedCategory) || savedCategory == "Default")
            {
                m_categoryField.SetValue(info, category);
            }
        }
    }
}
