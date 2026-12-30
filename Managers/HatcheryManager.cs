using System;
using System.Collections.Generic;
using System.Linq;
using ColossalFramework;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using TransferReason = TransferManager.TransferReason;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    // Which fish each hatchery raises
    public static class HatcheryManager
    {
        public static readonly TransferReason[] Products =
        [
            TransferReason.Fish,
            (TransferReason)CustomTransferReason.Reason.Trout,
            (TransferReason)CustomTransferReason.Reason.Salmon,
            (TransferReason)CustomTransferReason.Reason.Tuna
        ];

        // only the hatcheries that don't make the product of their asset, changed by the simulation and also read by the panel, so use the lock
        private static readonly Dictionary<ushort, TransferReason> ChosenProducts = [];

        public static string[] ProductNames => [.. Products.Select(product => UILabelUtils.GetReadableName(UILabelUtils.GetResourceName((CustomTransferReason.Reason)product)))];

        public static void Init()
        {
            lock (ChosenProducts)
            {
                ChosenProducts.Clear();
            }
        }

        public static void Deinit()
        {
            Init();
        }

        public static bool IsHatchery(BuildingInfo info)
        {
            return info != null && info.m_buildingAI is ProcessingFacilityAI ai && info.name.Contains("Fish Hatchery") && Array.IndexOf(Products, ai.m_outputResource) != -1;
        }

        public static bool TryGetChosenProduct(ushort buildingID, out TransferReason product)
        {
            lock (ChosenProducts)
            {
                return ChosenProducts.TryGetValue(buildingID, out product);
            }
        }

        // what a processing building makes, also when it is no hatchery
        public static TransferReason GetProduct(ushort buildingID, ProcessingFacilityAI ai)
        {
            return TryGetChosenProduct(buildingID, out var product) ? product : ai.m_outputResource;
        }

        // Runs in the simulation. The stock is removed, as it is when a farm changes its crop. Trucks on the road still deliver what they have.
        public static void ChangeProduct(ushort buildingID, TransferReason product)
        {
            ref Building building = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID];
            if ((building.m_flags & Building.Flags.Created) == Building.Flags.None || !IsHatchery(building.Info) || Array.IndexOf(Products, product) == -1)
            {
                return;
            }
            var ai = (ProcessingFacilityAI)building.Info.m_buildingAI;
            var oldProduct = GetProduct(buildingID, ai);
            if (product == oldProduct)
            {
                return;
            }
            Singleton<TransferManager>.instance.RemoveOutgoingOffer(oldProduct, new TransferManager.TransferOffer { Building = buildingID });
            building.m_customBuffer1 = 0;
            if (product == ai.m_outputResource)
            {
                Remove(buildingID);
            }
            else
            {
                SetChosenProduct(buildingID, product);
            }
        }

        public static void SetChosenProduct(ushort buildingID, TransferReason product)
        {
            lock (ChosenProducts)
            {
                ChosenProducts[buildingID] = product;
            }
        }

        public static void Remove(ushort buildingID)
        {
            lock (ChosenProducts)
            {
                ChosenProducts.Remove(buildingID);
            }
        }

        public static KeyValuePair<ushort, TransferReason>[] GetChosenProducts()
        {
            lock (ChosenProducts)
            {
                return [.. ChosenProducts];
            }
        }
    }
}
