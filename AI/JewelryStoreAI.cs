using System;
using ColossalFramework;
using IndustriesMeetsSunsetHarbor.Managers;
using TransferManagerCore;
using TransferManagerCore.CustomManager;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.AI
{
    // A market that sells only jewelry. The market of the game does most of the work, and it keeps the stock in the data of the building.
    public class JewelryStoreAI : MarketAI
    {
        public const TransferManager.TransferReason Jewelry = TransferManager.TransferReason.LuxuryProducts;

        // A visitor takes about 100 units from any shop, here it is one piece of jewelry
        private const int UnitsPerVisit = 100;
        private const int UnitsPerPiece = 20;

        // The store orders one truck, 8000 units, when it has less than this
        private const int OrderStock = 4000;

        // When the next truck would be an import it waits longer, as the workshop in the city may have the next load soon
        private const int LastStock = 1000;

        public static int GetStock(ref Building data)
        {
            // in the storage and in the shop
            return data.m_customBuffer1 + data.m_customBuffer2;
        }

        public override Color GetColor(ushort buildingID, ref Building data, InfoManager.InfoMode infoMode, InfoManager.SubInfoMode subInfoMode)
        {
            return infoMode switch
            {
                InfoManager.InfoMode.Fishing => Singleton<InfoManager>.instance.m_properties.m_neutralColor,
                InfoManager.InfoMode.Connections when ShowConsumption(buildingID, ref data) && subInfoMode == InfoManager.SubInfoMode.Default && (data.m_tempImport != 0 || data.m_finalImport != 0) => ResourceColors.Get(Jewelry),
                _ => base.GetColor(buildingID, ref data, infoMode, subInfoMode),
            };
        }

        public override void ModifyMaterialBuffer(ushort buildingID, ref Building data, TransferManager.TransferReason material, ref int amountDelta)
        {
            switch (material)
            {
                case TransferManager.TransferReason.Shopping:
                case TransferManager.TransferReason.ShoppingB:
                case TransferManager.TransferReason.ShoppingC:
                case TransferManager.TransferReason.ShoppingD:
                case TransferManager.TransferReason.ShoppingE:
                case TransferManager.TransferReason.ShoppingF:
                case TransferManager.TransferReason.ShoppingG:
                case TransferManager.TransferReason.ShoppingH:
                    int amount = amountDelta * UnitsPerPiece / UnitsPerVisit;
                    base.ModifyMaterialBuffer(buildingID, ref data, material, ref amount);
                    amountDelta = amount * UnitsPerVisit / UnitsPerPiece;
                    break;
                default:
                    base.ModifyMaterialBuffer(buildingID, ref data, material, ref amountDelta);
                    break;
            }
        }

        protected override void ProduceGoods(ushort buildingID, ref Building buildingData, ref Building.Frame frameData, int productionRate, int finalProductionRate, ref Citizen.BehaviourData behaviour, int aliveWorkerCount, int totalWorkerCount, int workPlaceCount, int aliveVisitorCount, int totalVisitorCount, int visitPlaceCount)
        {
            base.ProduceGoods(buildingID, ref buildingData, ref frameData, productionRate, finalProductionRate, ref behaviour, aliveWorkerCount, totalWorkerCount, workPlaceCount, aliveVisitorCount, totalVisitorCount, visitPlaceCount);

            // the game looks only at the storage, but there is still something to sell in the shop
            if (buildingData.m_customBuffer2 >= UnitsPerPiece)
            {
                buildingData.m_incomingProblemTimer = 0;
                buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.NoGoods);
            }

            // The game orders as soon as a part of a truck fits, so most trucks would bring the jewelry back that the other shops need
            if (!NeedsTruck(buildingID, ref buildingData))
            {
                TransferManager.TransferOffer offer = default;
                offer.Building = buildingID;
                Singleton<TransferManager>.instance.RemoveIncomingOffer(Jewelry, offer);
            }
        }

        private bool NeedsTruck(ushort buildingID, ref Building data)
        {
            int count = 0;
            int cargo = 0;
            int capacity = 0;
            int outside = 0;
            CalculateGuestVehicles(buildingID, ref data, Jewelry, ref count, ref cargo, ref capacity, ref outside);
            return count == 0 && GetStock(ref data) < (ImportProducts.CanShopImport(buildingID, (CustomTransferReason.Reason)Jewelry) ? LastStock : OrderStock);
        }

        public override string GetLocalizedStats(ushort buildingID, ref Building data)
        {
            // the game counts each sale, and shows ten times that for fish
            return "Jewelry sold last week: " + data.m_education2 + " pieces" + Environment.NewLine +
                "In stock: " + GetStock(ref data) / UnitsPerPiece + " pieces" + Environment.NewLine +
                LocaleFormatter.FormatGeneric("AIINFO_TOURISTS", data.m_finalExport);
        }
    }
}
