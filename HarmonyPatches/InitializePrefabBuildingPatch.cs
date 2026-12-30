using System;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;
using Object = UnityEngine.Object;
using System.Linq;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(BuildingInfo), "InitializePrefab")]
    public static class InitializePrefabBuildingPatch
    {
        [HarmonyPrefix]
        public static void Prefix(BuildingInfo __instance)
        {
            try
            {
                var oldAI = __instance.GetComponent<PrefabAI>();
                if (__instance.m_class.m_service == ItemClass.Service.Fishing)
                {
                    if (__instance.name.Contains("Fish Market 01") && oldAI is not ResourceMarketAI)
                    {
                        Object.DestroyImmediate(oldAI);
                        var newAI = (PrefabAI)__instance.gameObject.AddComponent<ResourceMarketAI>();
                        PrefabUtil.TryCopyAttributes(oldAI, newAI, false);
                    }
                    if (oldAI is FishingHarborAI fishingHarborAI)
                    {
                        if (__instance.name.Contains("Fishing Boat Harbor 02") || __instance.name.Contains("Salmon"))
                        {
                            fishingHarborAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Salmon;
                        }
                        else if (__instance.name.Contains("Fishing Boat Harbor 03") || __instance.name.Contains("Shellfish"))
                        {
                            fishingHarborAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Shellfish;
                        }
                        else if (__instance.name.Contains("Fishing Boat Harbor 04") || __instance.name.Contains("Tuna"))
                        {
                            fishingHarborAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Tuna;
                        }
                        else if (__instance.name.Contains("Fishing Boat Harbor 05") || __instance.name.Contains("Anchovies"))
                        {
                            fishingHarborAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Anchovy;
                        }
                    }
                    if (oldAI is FishFarmAI fishFarmAI && !__instance.name.Contains("Sub"))
                    {
                        if (__instance.name.Contains("Fish Farm 01"))
                        {
                            fishFarmAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Trout;
                        }
                        else if (__instance.name.Contains("Fish Farm 02"))
                        {
                            fishFarmAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Algae;
                        }
                        else if (__instance.name.Contains("Fish Farm 03"))
                        {
                            fishFarmAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Seaweed;
                        }
                        else if (__instance.name.Contains("Algae Aquaculture Tanks") || __instance.name.Contains("Algae Tanks"))
                        {
                            fishFarmAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Algae;
                        }
                        else if (__instance.name.Contains("Fish Aquaculture Dock") || __instance.name.Contains("Seaweed Aquaculture Dock"))
                        {
                            // these two docks were saved with the vanilla AI, which has no extractors
                            Object.DestroyImmediate(oldAI);
                            var newAI = (PrefabAI)__instance.gameObject.AddComponent<AquacultureFarmAI>();
                            PrefabUtil.TryCopyAttributes(oldAI, newAI, false);
                        }
                    }
                    if (oldAI is ProcessingFacilityAI fishHatcheryAI && __instance.name.Contains("Fish Hatchery") && fishHatcheryAI.m_inputResource1 == TransferManager.TransferReason.Food)
                    {
                        // the hatchery feeds on what the fishmeal factory makes
                        fishHatcheryAI.m_inputResource1 = (TransferManager.TransferReason)CustomTransferReason.Reason.FishMeal;
                    }
                    if (__instance.GetComponent<PrefabAI>() is AquacultureFarmAI aquacultureFarmAI)
                    {
                        SetAquacultureOutput(__instance.name, aquacultureFarmAI);
                    }
                }
                if (__instance.m_class.m_service == ItemClass.Service.PlayerIndustry)
                {
                    if (oldAI is UniqueFactoryAI && !__instance.name.Contains("Sub"))
                    {
                        Object.DestroyImmediate(oldAI);
                        var newAI = (PrefabAI)__instance.gameObject.AddComponent<ExtendedUniqueFactoryAI>();
                        PrefabUtil.TryCopyAttributes(oldAI, newAI, false);

                        if (newAI is ExtendedUniqueFactoryAI extendedUniqueFactoryAI)
                        {
                            // the output rates are balanced so that each factory still earns money after its inputs and upkeep
                            if (__instance.name.Contains("Food Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.AnimalProducts, CustomTransferReason.Reason.Pork, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Flours, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Milk, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.ProcessedVegetableOil, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource5 = [CustomTransferReason.Reason.Algae, CustomTransferReason.Reason.Seaweed, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource6 = [CustomTransferReason.Reason.Plastics];
                                extendedUniqueFactoryAI.m_inputResource7 = [CustomTransferReason.Reason.Metals];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.FoodProducts;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Lemonade Factory 01"))
                            {
                                __instance.name = "Drinks Factory 01";
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.LiquidConcentrates, CustomTransferReason.Reason.Milk, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Crops, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.BeverageProducts;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Bakery 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Flours, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Milk, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Fruits, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.BakedGoods;
                                extendedUniqueFactoryAI.m_outputRate1 = 1600;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Food Factory 02"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Salmon, CustomTransferReason.Reason.Tuna, CustomTransferReason.Reason.Trout];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.ProcessedVegetableOil, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Algae, CustomTransferReason.Reason.Seaweed, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource5 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.CannedFish;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Furniture Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.PlanedTimber, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Algae, CustomTransferReason.Reason.Seaweed, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource5 = [CustomTransferReason.Reason.Paper, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Furnitures;
                                extendedUniqueFactoryAI.m_outputRate1 = 750;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Electronics Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.ElectronicProducts;
                                extendedUniqueFactoryAI.m_outputRate1 = 850;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Industrial Steel Plant 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.IndustrialSteel;
                                extendedUniqueFactoryAI.m_outputRate1 = 1800;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Household Plastic Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.ProcessedVegetableOil, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Tupperware;
                                extendedUniqueFactoryAI.m_outputRate1 = 1450;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Toy Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.PlanedTimber, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.Wool, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Toys;
                                extendedUniqueFactoryAI.m_outputRate1 = 1350;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Printing Press 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Paper, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.ProcessedVegetableOil, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.PrintedProducts;
                                extendedUniqueFactoryAI.m_outputRate1 = 1750;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Soft Paper Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Paper, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.TissuePaper;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Clothing Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.Wool, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.Paper, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Cloths;
                                extendedUniqueFactoryAI.m_outputRate1 = 1600;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Petroleum Refinery 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Petroleum, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.PetroleumProducts;
                                extendedUniqueFactoryAI.m_outputRate1 = 1700;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Car Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource5 = [CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Cars;
                                extendedUniqueFactoryAI.m_outputRate1 = 650;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Sneaker Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.PlanedTimber, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Footwear;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Modular House Factory 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.PlanedTimber, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Paper, CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.HouseParts;
                                extendedUniqueFactoryAI.m_outputRate1 = 2000;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                            }
                            else if (__instance.name.Contains("Dry Dock 01"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.PlanedTimber, CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.Cotton, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.Ship;
                                extendedUniqueFactoryAI.m_outputRate1 = 800;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                                extendedUniqueFactoryAI.m_outputVehicleCount1 = 0;
                            }
                            else if (IsBioplasticsFactory(__instance.name))
                            {
                                SetBioplasticsProduction(extendedUniqueFactoryAI);
                            }
                            else if (__instance.name.Contains("Fishmeal Factory"))
                            {
                                extendedUniqueFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Algae, CustomTransferReason.Reason.Seaweed, CustomTransferReason.Reason.Crops];
                                extendedUniqueFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Fish, CustomTransferReason.Reason.Anchovy, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.AnimalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                                extendedUniqueFactoryAI.m_outputResource1 = CustomTransferReason.Reason.FishMeal;
                                extendedUniqueFactoryAI.m_outputRate1 = 400;
                                extendedUniqueFactoryAI.m_outputRate2 = 0;
                                extendedUniqueFactoryAI.m_outputVehicleCount1 = 15;
                            }
                            SetMissingInputRates(__instance.name, extendedUniqueFactoryAI);
                        }
                    }
                    else if (oldAI is ExtendedUniqueFactoryAI savedFactoryAI && IsBioplasticsFactory(__instance.name) && HasNoInputs(savedFactoryAI))
                    {
                        // the newer asset was saved with the AI of the mod but without any inputs
                        SetBioplasticsProduction(savedFactoryAI);
                        savedFactoryAI.m_inputRate1 = 150;
                        savedFactoryAI.m_inputRate2 = 150;
                        savedFactoryAI.m_inputRate3 = 150;
                        savedFactoryAI.m_inputRate4 = 150;
                    }
                    else if (oldAI is ExtractingFacilityAI extractingFacilityAI && !__instance.name.Contains("Sub"))
                    {
                        if (__instance.name.Contains("Fruit Field"))
                        {
                            extractingFacilityAI.m_outputResource = (TransferManager.TransferReason)CustomTransferReason.Reason.Fruits;
                            extractingFacilityAI.m_outputRate = 1000;
                        }
                    }
                    else if (oldAI is ProcessingFacilityAI processingFacilityAI && !__instance.name.Contains("Sub"))
                    {
                        string[] names = ["Animal Pasture", "Cattle Shed", "Slaughter House", "Milking Parlour"];
                        if (names.Any(s => __instance.name.Contains(s)))
                        {
                            Object.DestroyImmediate(oldAI);
                            var newAI = (PrefabAI)__instance.gameObject.AddComponent<ExtendedProcessingFacilityAI>();
                            PrefabUtil.TryCopyAttributes(oldAI, newAI, false);

                            if (newAI is ExtendedProcessingFacilityAI extendedProcessingFacilityAI)
                            {
                                if (__instance.name.Contains("Animal Pasture") || __instance.name.Contains("Cattle Shed"))
                                {
                                    // each of the three kinds of feed is enough by itself
                                    extendedProcessingFacilityAI.m_inputResource1 = [CustomTransferReason.Reason.Crops, CustomTransferReason.Reason.Vegetables, CustomTransferReason.Reason.Fruits];
                                    extendedProcessingFacilityAI.m_inputRate1 = 1000;
                                    extendedProcessingFacilityAI.m_outputResource1 = CustomTransferReason.Reason.Cows;
                                    extendedProcessingFacilityAI.m_outputResource2 = CustomTransferReason.Reason.None;
                                    extendedProcessingFacilityAI.m_outputRate1 = 1000;
                                    extendedProcessingFacilityAI.m_outputRate2 = 0;
                                }
                                if (__instance.name.Contains("Slaughter House") || __instance.name.Contains("Milking Parlour"))
                                {
                                    // each of the three animals is enough by itself
                                    extendedProcessingFacilityAI.m_inputResource1 = [CustomTransferReason.Reason.Cows, CustomTransferReason.Reason.HighlandCows, CustomTransferReason.Reason.Sheep];
                                    extendedProcessingFacilityAI.m_inputRate1 = 1000;
                                    if (__instance.name.Contains("Slaughter House"))
                                    {
                                        extendedProcessingFacilityAI.m_outputResource1 = CustomTransferReason.Reason.AnimalProducts;
                                        extendedProcessingFacilityAI.m_outputResource2 = CustomTransferReason.Reason.RawHides;
                                        extendedProcessingFacilityAI.m_outputRate1 = 1000;
                                        extendedProcessingFacilityAI.m_outputRate2 = 1000;
                                        // pigs have their own line, with as much meat for each animal as the main line
                                        extendedProcessingFacilityAI.m_lineInputResource = CustomTransferReason.Reason.Pigs;
                                        extendedProcessingFacilityAI.m_lineInputRate = 1000;
                                        extendedProcessingFacilityAI.m_lineOutputResource = CustomTransferReason.Reason.Pork;
                                        extendedProcessingFacilityAI.m_lineOutputRate = 1600;
                                        extendedProcessingFacilityAI.m_sharedVehicleCount = 10;
                                    }
                                    else if (__instance.name.Contains("Milking Parlour"))
                                    {
                                        extendedProcessingFacilityAI.m_outputResource1 = CustomTransferReason.Reason.Milk;
                                        extendedProcessingFacilityAI.m_outputResource2 = CustomTransferReason.Reason.None;
                                        extendedProcessingFacilityAI.m_outputRate1 = 1000;
                                        extendedProcessingFacilityAI.m_outputRate2 = 0;
                                    }
                                }
                            }
                        }
                    }
                }
                // the electric car factory of Green Cities is only a monument in the game
                if (oldAI is MonumentAI && __instance.name.Contains("Electric Car Factory"))
                {
                    Object.DestroyImmediate(oldAI);
                    var electricCarFactoryAI = __instance.gameObject.AddComponent<ExtendedUniqueFactoryAI>();
                    PrefabUtil.TryCopyAttributes<PrefabAI>(oldAI, electricCarFactoryAI, false);
                    electricCarFactoryAI.m_inputResource1 = [CustomTransferReason.Reason.Metals, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                    electricCarFactoryAI.m_inputResource2 = [CustomTransferReason.Reason.Leather, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                    electricCarFactoryAI.m_inputResource3 = [CustomTransferReason.Reason.Plastics, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                    electricCarFactoryAI.m_inputResource4 = [CustomTransferReason.Reason.ChemicalProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                    electricCarFactoryAI.m_inputResource5 = [CustomTransferReason.Reason.Glass, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
                    electricCarFactoryAI.m_outputResource1 = CustomTransferReason.Reason.ElectricCars;
                    // a monument has no rates, these are the ones of the game's car factory
                    electricCarFactoryAI.m_inputRate1 = 200;
                    electricCarFactoryAI.m_outputRate1 = 520;
                    electricCarFactoryAI.m_outputRate2 = 0;
                    electricCarFactoryAI.m_outputVehicleCount1 = 10;
                    // it did not pollute as a monument
                    electricCarFactoryAI.m_pollutionAccumulation = 0;
                    SetMissingInputRates(__instance.name, electricCarFactoryAI);
                }
                // grain silos, barns and other farm warehouses can store each of the crops
                if (oldAI is WarehouseAI farmWarehouse && __instance.m_class.m_subService == ItemClass.SubService.PlayerIndustryFarming && farmWarehouse.m_storageType == TransferManager.TransferReason.Grain)
                {
                    farmWarehouse.m_storageType = TransferManager.TransferReason.None;
                }
                // the sorting facility was saved for fish only, now each kind of fish can be selected in its panel
                if (oldAI is WarehouseAI fishWarehouse && WarehouseAIPatch.IsFishWarehouse(__instance) && fishWarehouse.m_storageType == TransferManager.TransferReason.Fish)
                {
                    fishWarehouse.m_storageType = TransferManager.TransferReason.None;
                }
                if (oldAI is RestaurantAI restaurantAI)
                {
                    __instance.m_class = RestaurantInfo.GetItemClass(__instance.m_class);
                    RestaurantRecipes.UpdateSavedResources(restaurantAI);
                    RestaurantRecipes.SetMissingRecipes(__instance.name, restaurantAI);
                }
            }
            catch (Exception e)
            {
                LogHelper.Error("InitializePrefabBuildingPatch Error: " + e.ToString());
            }
        }

        private static bool IsBioplasticsFactory(string name)
        {
            return name.Contains("Bioplastics Factory") || name.Contains("BioPlastic Factory");
        }

        private static void SetBioplasticsProduction(ExtendedUniqueFactoryAI ai)
        {
            ai.m_inputResource1 = [CustomTransferReason.Reason.Algae, CustomTransferReason.Reason.Seaweed, CustomTransferReason.Reason.Crops];
            ai.m_inputResource2 = [CustomTransferReason.Reason.Fish, CustomTransferReason.Reason.Shellfish, CustomTransferReason.Reason.None];
            ai.m_inputResource3 = [CustomTransferReason.Reason.ForestProducts, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
            ai.m_inputResource4 = [CustomTransferReason.Reason.Petrol, CustomTransferReason.Reason.None, CustomTransferReason.Reason.None];
            ai.m_outputResource1 = CustomTransferReason.Reason.Plastics;
            ai.m_outputRate1 = 500;
            ai.m_outputRate2 = 0;
        }

        private static bool HasNoInputs(ExtendedUniqueFactoryAI ai)
        {
            CustomTransferReason.Reason[][] inputs = [ai.m_inputResource1, ai.m_inputResource2, ai.m_inputResource3, ai.m_inputResource4,
                ai.m_inputResource5, ai.m_inputResource6, ai.m_inputResource7, ai.m_inputResource8];
            return inputs.All(resources => resources == null || resources.All(r => r == CustomTransferReason.Reason.None));
        }

        // The docks were saved before the mod had these resources, so they still have crops or fish as their product. A dock with any other product keeps it.
        private static void SetAquacultureOutput(string name, AquacultureFarmAI ai)
        {
            if (ai.m_outputResource is not (CustomTransferReason.Reason.None or CustomTransferReason.Reason.Crops or CustomTransferReason.Reason.Fish))
            {
                return;
            }
            if (name.Contains("Algae"))
            {
                ai.m_outputResource = CustomTransferReason.Reason.Algae;
            }
            else if (name.Contains("Seaweed"))
            {
                ai.m_outputResource = CustomTransferReason.Reason.Seaweed;
            }
            else if (name.Contains("Mussels"))
            {
                ai.m_outputResource = CustomTransferReason.Reason.Mussels;
            }
            else if (ai.m_outputResource == CustomTransferReason.Reason.None)
            {
                ai.m_outputResource = CustomTransferReason.Reason.Fish;
            }
        }

        // The game only has rates for the inputs that the factory had before. An added input without a rate is never used up, so it gets the rate of input 1.
        private static void SetMissingInputRates(string name, ExtendedUniqueFactoryAI ai)
        {
            ai.m_inputRate2 = GetInputRate(ai.m_inputResource2, ai.m_inputRate2, ai.m_inputRate1);
            ai.m_inputRate3 = GetInputRate(ai.m_inputResource3, ai.m_inputRate3, ai.m_inputRate1);
            ai.m_inputRate4 = GetInputRate(ai.m_inputResource4, ai.m_inputRate4, ai.m_inputRate1);
            ai.m_inputRate5 = GetInputRate(ai.m_inputResource5, ai.m_inputRate5, ai.m_inputRate1);
            ai.m_inputRate6 = GetInputRate(ai.m_inputResource6, ai.m_inputRate6, ai.m_inputRate1);
            ai.m_inputRate7 = GetInputRate(ai.m_inputResource7, ai.m_inputRate7, ai.m_inputRate1);
            ai.m_inputRate8 = GetInputRate(ai.m_inputResource8, ai.m_inputRate8, ai.m_inputRate1);
            LogHelper.Information("{0} input rates: {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}", name, ai.m_inputRate1, ai.m_inputRate2, ai.m_inputRate3, ai.m_inputRate4,
                ai.m_inputRate5, ai.m_inputRate6, ai.m_inputRate7, ai.m_inputRate8);
        }

        private static int GetInputRate(CustomTransferReason.Reason[] resources, int rate, int defaultRate)
        {
            return rate == 0 && resources.Any(r => r != CustomTransferReason.Reason.None) ? defaultRate : rate;
        }
    }
}
