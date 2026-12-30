using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using TransferManagerCore.CustomManager;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The city pays for the new products that come from outside connections, also when a shop buys them, and a small fee for the Goods of shops.
    // It is done here and not in ExchangeResource, as only the truck knows that its cargo is imported: with a train, ship or plane the last
    // source is a cargo station, or nothing at all when the train goes straight to a warehouse and then the game does not call ExchangeResource.
    [HarmonyPatch(typeof(CargoTruckAI), "ArriveAtTarget")]
    public static class CargoTruckAIPatch
    {
        public struct ImportDelivery
        {
            public ushort m_building;
            public int m_size;
        }

        // ExchangeResource is called by the game during the delivery and must not charge for it as well
        public static bool IsImportDelivery { get; private set; }

        private static bool IsGoods(ref Vehicle data) => (TransferManager.TransferReason)data.m_transferType == TransferManager.TransferReason.Goods;

        [HarmonyPrefix]
        public static void Prefix(ref Vehicle data, out ImportDelivery __state)
        {
            __state = default;
            bool isImport = (data.m_flags & Vehicle.Flags.Importing) != 0 && (data.m_flags & Vehicle.Flags.TransferToTarget) != 0;
            IsImportDelivery = isImport && ImportProducts.IsImportProduct((CustomTransferReason.Reason)data.m_transferType);
            if (IsImportDelivery || (isImport && IsGoods(ref data)))
            {
                // the truck has no target anymore after the delivery
                __state.m_building = data.m_targetBuilding;
                __state.m_size = data.m_transferSize;
            }
        }

        [HarmonyPostfix]
        public static void Postfix(ref Vehicle data, ImportDelivery __state)
        {
            IsImportDelivery = false;

            // what did not fit in the building is still in the truck
            int amount = __state.m_size - data.m_transferSize;
            if (__state.m_building == 0 || amount <= 0)
            {
                return;
            }

            ref Building building = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[__state.m_building];
            if ((building.m_flags & Building.Flags.IncomingOutgoing) != 0)
            {
                // passes through to another outside connection
                return;
            }

            ItemClass itemClass = building.Info.m_class;
            int cost;
            if (IsGoods(ref data))
            {
                if (itemClass.m_service != ItemClass.Service.Commercial)
                {
                    return;
                }
                // the fee is for 8000 units, and the game counts money in cents
                cost = Mathf.RoundToInt(amount * (Mod.GoodsImportFee * 100f / 8000f));
            }
            else
            {
                int price = (amount * ResourceUtils.GetResourcePrice((CustomTransferReason.Reason)data.m_transferType) + 50) / 100;
                cost = Mathf.RoundToInt(price * (Mod.ImportCost / 100f));
            }
            if (cost <= 0)
            {
                return;
            }

            if (ItemClass.GetPublicServiceIndex(itemClass.m_service) != -1)
            {
                Singleton<EconomyManager>.instance.FetchResource(EconomyManager.Resource.ResourcePrice, cost, itemClass);
            }
            else
            {
                // the budget does not show expenses of shops, so it is in the ones of the industry
                Singleton<EconomyManager>.instance.FetchResource(EconomyManager.Resource.ResourcePrice, cost, ItemClass.Service.PlayerIndustry, ItemClass.SubService.None, ItemClass.Level.Level1);
            }
        }
    }
}
