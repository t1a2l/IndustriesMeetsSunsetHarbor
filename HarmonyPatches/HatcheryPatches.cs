using System;
using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using TransferManagerCore;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The game knows one product for all buildings of an asset, but each hatchery can raise another fish. ProduceGoods is in ProcessingFacilityAIPatch.
    [HarmonyPatch(typeof(ProcessingFacilityAI))]
    public static class HatcheryPatches
    {
        // last, so that another mod can still stop the truck of a building that is closed
        [HarmonyPatch(typeof(ProcessingFacilityAI), "StartTransfer")]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        public static bool StartTransfer(ProcessingFacilityAI __instance, ushort buildingID, ref Building data, TransferManager.TransferReason material, TransferManager.TransferOffer offer)
        {
            if (!HatcheryManager.TryGetChosenProduct(buildingID, out var product))
            {
                return true;
            }
            if (material != product)
            {
                // a match that was made before the player chose another fish
                return material != __instance.m_outputResource;
            }
            VehicleInfo truck = WarehouseAI.GetTransferVehicleService(material, ItemClass.Level.Level1, ref Singleton<SimulationManager>.instance.m_randomizer);
            if (truck == null)
            {
                return false;
            }
            Array16<Vehicle> vehicles = Singleton<VehicleManager>.instance.m_vehicles;
            if (Singleton<VehicleManager>.instance.CreateVehicle(out ushort vehicle, ref Singleton<SimulationManager>.instance.m_randomizer, truck, data.m_position, material, transferToSource: false, transferToTarget: true))
            {
                vehicles.m_buffer[vehicle].m_gateIndex = (byte)__instance.m_variationGroupID;
                truck.m_vehicleAI.SetSource(vehicle, ref vehicles.m_buffer[vehicle], buildingID);
                truck.m_vehicleAI.StartTransfer(vehicle, ref vehicles.m_buffer[vehicle], material, offer);
                ushort target = offer.Building;
                if (target != 0 && (Singleton<BuildingManager>.instance.m_buildings.m_buffer[target].m_flags & Building.Flags.IncomingOutgoing) != Building.Flags.None)
                {
                    truck.m_vehicleAI.GetSize(vehicle, ref vehicles.m_buffer[vehicle], out int size, out _);
                    CommonBuildingAI.ExportResource(buildingID, ref data, material, size);
                }
                data.m_outgoingProblemTimer = 0;
            }
            return false;
        }

        // the stock is in the same place for every fish
        [HarmonyPatch(typeof(ProcessingFacilityAI), "ModifyMaterialBuffer")]
        [HarmonyPrefix]
        public static void ModifyMaterialBuffer(ProcessingFacilityAI __instance, ushort buildingID, ref TransferManager.TransferReason material)
        {
            if (HatcheryManager.TryGetChosenProduct(buildingID, out var product))
            {
                if (material == product)
                {
                    material = __instance.m_outputResource;
                }
                else if (material == __instance.m_outputResource)
                {
                    material = TransferManager.TransferReason.None;
                }
            }
        }

        [HarmonyPatch(typeof(ProcessingFacilityAI), "BuildingDeactivated")]
        [HarmonyPrefix]
        public static void BuildingDeactivated(ushort buildingID)
        {
            if (HatcheryManager.TryGetChosenProduct(buildingID, out var product))
            {
                Singleton<TransferManager>.instance.RemoveOutgoingOffer(product, new TransferManager.TransferOffer { Building = buildingID });
            }
        }

        // the exports in the outside connections view
        [HarmonyPatch(typeof(ProcessingFacilityAI), "GetColor")]
        [HarmonyPostfix]
        public static void GetColor(ushort buildingID, ref Building data, InfoManager.InfoMode infoMode, InfoManager.SubInfoMode subInfoMode, ref Color __result)
        {
            if (infoMode == InfoManager.InfoMode.Connections && subInfoMode == InfoManager.SubInfoMode.WaterPower && (data.m_tempExport != 0 || data.m_finalExport != 0)
                && HatcheryManager.TryGetChosenProduct(buildingID, out var product))
            {
                __result = ResourceColors.Get(product);
            }
        }

        [HarmonyPatch(typeof(ProcessingFacilityAI), "GetLocalizedStats")]
        [HarmonyPrefix]
        public static bool GetLocalizedStats(ProcessingFacilityAI __instance, ushort buildingID, ref Building data, ref string __result)
        {
            if (!HatcheryManager.TryGetChosenProduct(buildingID, out var product))
            {
                return true;
            }
            __result = LocaleFormatter.FormatGeneric("AIINFO_INDUSTRY_PRODUCTION_RATE", data.m_education3 * __instance.m_outputRate * 16 / 100);
            if (__instance.m_outputVehicleCount != 0)
            {
                int budget = Singleton<EconomyManager>.instance.GetBudget(__instance.m_info.m_class);
                int maxCount = (PlayerBuildingAI.GetProductionRate(100, budget) * __instance.m_outputVehicleCount + 99) / 100;
                int count = 0;
                int cargo = 0;
                int capacity = 0;
                int outside = 0;
                __instance.CalculateOwnVehicles(buildingID, ref data, product, ref count, ref cargo, ref capacity, ref outside);
                __result += Environment.NewLine + LocaleFormatter.FormatGeneric("AIINFO_INDUSTRY_VEHICLES", count, maxCount);
            }
            return false;
        }

        // for the panel and the rules of Transfer Manager
        [HarmonyPatch(typeof(BuildingTypeHelper), nameof(BuildingTypeHelper.GetOutgoingTransferReason))]
        [HarmonyPostfix]
        public static void GetOutgoingTransferReason(ushort m_buildingId, ref CustomTransferReason.Reason __result)
        {
            if (HatcheryManager.TryGetChosenProduct(m_buildingId, out var product))
            {
                __result = (CustomTransferReason.Reason)product;
            }
        }
    }
}
