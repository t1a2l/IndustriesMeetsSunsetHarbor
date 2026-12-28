using System;
using ColossalFramework;
using ColossalFramework.Math;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using TransferManagerCore;
using TransferManagerCore.CustomManager;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(TransferManager))]
    public static class TransferManagerPatch
    {
        [HarmonyPatch(typeof(TransferManager), "AddIncomingOffer")]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.High)]
        public static bool Prefix(ref TransferManager.TransferReason material, ref TransferManager.TransferOffer offer)
        {
            if (offer.Building != 0)
            {
                if (material == TransferManager.TransferReason.LuxuryProducts)
                {
                    var buildingData = Singleton<BuildingManager>.instance.m_buildings.m_buffer[offer.Building];
                    if (buildingData.Info.m_class.m_service == ItemClass.Service.Commercial)
                    {
                        uint week = (uint)(Singleton<SimulationManager>.instance.m_currentGameTime.Ticks / (TimeSpan.TicksPerDay * 7));
                        var product = ShopTypeManager.GetSpecialOrder(offer.Building, buildingData.Info, week);
                        if (product == CustomTransferReason.Reason.None)
                        {
                            // the city does not make any that this shop sells, so it needs Goods
                            material = buildingData.Info.m_buildingAI is CommercialBuildingAI ai ? ai.m_incomingResource : TransferManager.TransferReason.Goods;
                            return true;
                        }
                        if (HasEnoughOnTheWay(offer.Building, ref buildingData))
                        {
                            return false;
                        }
                        byte currentQuality = buildingData.m_education2;
                        int qualityBonus = (2 - currentQuality) * 2; // low stock quality = higher priority = attracts more trucks
                        offer.Priority = Mathf.Clamp(offer.Priority + qualityBonus, 1, 7);
                        material = (TransferManager.TransferReason)product;
                    }
                } 
            }
            return true;
        }

        // The game does not count the trucks with special products, so a shop would order more until the first ones arrive
        private static bool HasEnoughOnTheWay(ushort buildingID, ref Building buildingData)
        {
            if (buildingData.Info.m_buildingAI is not CommercialBuildingAI commercialBuildingAI)
            {
                return false;
            }

            const int load = 4000;
            int visitPlaces = commercialBuildingAI.CalculateVisitplaceCount((ItemClass.Level)buildingData.m_level, new Randomizer(buildingID), buildingData.Width, buildingData.Length);
            int free = Mathf.Min(Mathf.Max(visitPlaces * 500, load * 4), 65535) - buildingData.m_customBuffer1;

            var vehicles = Singleton<VehicleManager>.instance.m_vehicles;
            ushort vehicleID = buildingData.m_guestVehicles;
            for (int i = 0; vehicleID != 0 && i < vehicles.m_size; i++)
            {
                ref Vehicle vehicle = ref vehicles.m_buffer[vehicleID];
                var cargo = (TransferManager.TransferReason)vehicle.m_transferType;
                if (cargo == TransferManager.TransferReason.Goods || cargo == TransferManager.TransferReason.Food || ImportProducts.IsImportProduct((CustomTransferReason.Reason)cargo))
                {
                    free -= vehicle.m_transferSize;
                }
                vehicleID = vehicle.m_nextGuestVehicle;
            }
            return free < load / 2;
        }
    }
}
