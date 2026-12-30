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
                else if (buildingAI is MarketAI or ResourceMarketAI && InitializePrefabBuildingPatch.IsJewelryStore(__instance.name))
                {
                    // next to the jewelry workshop, and not in the fishing tab of the market that it was made from
                    SetMissingCategory(__instance, "IndustryUniqueFactory", "IndustryFishing");
                }
                else if (buildingAI is UniqueFactoryAI or ExtendedUniqueFactoryAI && InitializePrefabBuildingPatch.IsJewelryWorkshop(__instance.name))
                {
                    SetMissingCategory(__instance, "IndustryUniqueFactory");
                }
                else if (buildingAI is ProcessingFacilityAI or ExtendedProcessingFacilityAI && InitializePrefabBuildingPatch.IsMaterialFactory(__instance.name))
                {
                    SetMissingCategory(__instance, __instance.name.Contains("Chemical Plant") ? "IndustryOil" : "IndustryFarming");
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
        private static void SetMissingCategory(BuildingInfo info, string category, string templateCategory = "Default")
        {
            var savedCategory = (string)m_categoryField.GetValue(info);
            if (string.IsNullOrEmpty(savedCategory) || savedCategory == "Default" || savedCategory == templateCategory)
            {
                m_categoryField.SetValue(info, category);
            }
        }
    }
}
