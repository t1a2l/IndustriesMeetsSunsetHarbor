using ColossalFramework;
using ColossalFramework.Math;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore.CustomManager;
using UnityEngine;
using static TransferManagerCore.CustomTransferReason;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Imports and exports of the added products. The game still handles its own ones, and Transfer Manager Extended matches all of them.
    [HarmonyPatch(typeof(OutsideConnectionAI))]
    public static class OutsideConnectionAIPatch
    {
        private struct ThroughTraffic(Reason material, ItemClass.SubService subService, ItemClass.Level level)
        {
            public Reason m_material = material;
            public ItemClass.SubService m_subService = subService;
            public ItemClass.Level m_level = level;
        }

        // The cargo that the game picks for trucks that only drive through the city
        private static readonly ThroughTraffic[] s_gameTraffic =
        [
            new(Reason.Ore, ItemClass.SubService.IndustrialOre, ItemClass.Level.Level2),
            new(Reason.Coal, ItemClass.SubService.IndustrialOre, ItemClass.Level.Level1),
            new(Reason.Oil, ItemClass.SubService.IndustrialOil, ItemClass.Level.Level2),
            new(Reason.Petrol, ItemClass.SubService.IndustrialOil, ItemClass.Level.Level1),
            new(Reason.Crops, ItemClass.SubService.IndustrialFarming, ItemClass.Level.Level2),
            new(Reason.Food, ItemClass.SubService.IndustrialFarming, ItemClass.Level.Level1),
            new(Reason.ForestProducts, ItemClass.SubService.IndustrialForestry, ItemClass.Level.Level2),
            new(Reason.Lumber, ItemClass.SubService.IndustrialForestry, ItemClass.Level.Level1),
            new(Reason.Goods, ItemClass.SubService.IndustrialGeneric, ItemClass.Level.Level1),
        ];

        // The added products that also drive through, all from FoodProducts to HouseParts
        private const int AddedTrafficCount = (int)Reason.HouseParts - (int)Reason.FoodProducts + 1;

        // It runs after Transfer Manager Extended set the capacity of this connection, and before the game changes the success counters.
        // It has no "ref", so it still runs once when another mod replaces the function of the game.
        [HarmonyPatch("AddConnectionOffers")]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Low)]
        [HarmonyAfter("Sleepy.TransferManagerExtended")]
        public static void AddConnectionOffers(ushort buildingID, int productionRate, int cargoCapacity)
        {
            if (!ModUtils.IsInCity)
            {
                return;
            }

            // the same amount as the game gives its own products
            int capacity = (cargoCapacity * productionRate + 99) / 100;
            int amount = (capacity + Singleton<SimulationManager>.instance.m_randomizer.Int32(16u)) / 16;
            if (amount == 0)
            {
                return;
            }

            TransferManager transferManager = Singleton<TransferManager>.instance;
            ref Building data = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID];
            if ((data.m_flags & Building.Flags.Outgoing) != 0)
            {
                TransferManager.TransferOffer offer = GetOffer(buildingID, ref data, amount, data.m_teens, data.m_serviceProblemTimer, true, out bool isBlocked);
                foreach (Reason product in ImportProducts.Offered)
                {
                    if (IsPicked(isBlocked))
                    {
                        transferManager.AddOutgoingOffer((TransferManager.TransferReason)product, offer);
                    }
                }
            }
            if ((data.m_flags & Building.Flags.Incoming) != 0)
            {
                TransferManager.TransferOffer offer = GetOffer(buildingID, ref data, amount, data.m_education3, data.m_adults, false, out bool isBlocked);
                for (Reason product = Reason.Anchovy; product <= Reason.HouseParts; product++)
                {
                    if (IsPicked(isBlocked))
                    {
                        transferManager.AddIncomingOffer((TransferManager.TransferReason)product, offer);
                    }
                }
            }
        }

        [HarmonyPatch("RemoveConnectionOffers")]
        [HarmonyPostfix]
        public static void RemoveConnectionOffers(ushort buildingID, ref Building data)
        {
            if (!ModUtils.IsInCity)
            {
                return;
            }

            TransferManager transferManager = Singleton<TransferManager>.instance;
            TransferManager.TransferOffer offer = new() { Building = buildingID };
            if ((data.m_flags & Building.Flags.Outgoing) != 0)
            {
                foreach (Reason product in ImportProducts.All)
                {
                    transferManager.RemoveOutgoingOffer((TransferManager.TransferReason)product, offer);
                }
            }
            if ((data.m_flags & Building.Flags.Incoming) != 0)
            {
                for (Reason product = Reason.Anchovy; product <= Reason.HouseParts; product++)
                {
                    transferManager.RemoveIncomingOffer((TransferManager.TransferReason)product, offer);
                }
            }
        }

        [HarmonyPatch("StartConnectionTransferImpl")]
        [HarmonyPrefix]
        public static bool StartConnectionTransferImpl(ushort buildingID, ref Building data, TransferManager.TransferReason material, TransferManager.TransferOffer offer, ref bool __result)
        {
            if (!ModUtils.IsInCity)
            {
                return true;
            }

            if (ImportProducts.IsImportProduct((Reason)material))
            {
                // the game does not know which truck brings these
                VehicleInfo truck = TruckUtils.GetTruck(material, ItemClass.Level.Level1, ref Singleton<SimulationManager>.instance.m_randomizer);
                if (truck != null)
                {
                    SendTruck(buildingID, ref data, truck, material, offer, false);
                }
                __result = truck != null;
                return false;
            }

            if (material == TransferManager.TransferReason.DummyCar && IsCargoTraffic(ref data, offer))
            {
                VehicleInfo truck = GetThroughTruck(out material);
                if (truck != null)
                {
                    SendTruck(buildingID, ref data, truck, material, offer, true);
                }
                __result = true;
                return false;
            }

            return true;
        }

        // success and failure are the game's own counters of how many trucks find their way
        private static TransferManager.TransferOffer GetOffer(ushort buildingID, ref Building data, int amount, byte success, byte failure, bool isActive, out bool isBlocked)
        {
            ref Randomizer randomizer = ref Singleton<SimulationManager>.instance.m_randomizer;
            int status = (success << 8) / Mathf.Max(1, success + failure);
            isBlocked = amount * status + randomizer.Int32(256u) >> 8 == 0;
            return new()
            {
                Building = buildingID,
                Unlimited = true,
                Position = data.m_position * (randomizer.Int32(100, 400) * 0.01f),
                Active = isActive,
                Priority = 0,
                Amount = isBlocked ? 1 : amount,
            };
        }

        // a connection that trucks can't reach only offers a few of the products
        private static bool IsPicked(bool isBlocked)
        {
            return !isBlocked || Singleton<SimulationManager>.instance.m_randomizer.Int32(16u) == 0;
        }

        private static bool IsCargoTraffic(ref Building data, TransferManager.TransferOffer offer)
        {
            if (offer.Building == 0 || Vector3.SqrMagnitude(Singleton<BuildingManager>.instance.m_buildings.m_buffer[offer.Building].m_position - data.m_position) <= 40000f)
            {
                return false;
            }

            // The game picks from cargo (0 - 9), residents and tourists. Peek at the number it is about to get (a copy of the randomizer
            // gives the same one), so only its cargo is replaced and the share of trucks in the through traffic stays the same.
            Randomizer peek = Singleton<SimulationManager>.instance.m_randomizer;
            uint range = Singleton<LoadingManager>.instance.SupportsExpansion(ICities.Expansion.Hotels) ? 47u : 39u;
            if (peek.Int32(range) > 9)
            {
                return false;
            }

            // use up that number, otherwise the product would be picked with the same one
            Singleton<SimulationManager>.instance.m_randomizer = peek;
            return true;
        }

        private static VehicleInfo GetThroughTruck(out TransferManager.TransferReason material)
        {
            ref Randomizer randomizer = ref Singleton<SimulationManager>.instance.m_randomizer;
            int pick = randomizer.Int32((uint)(s_gameTraffic.Length + AddedTrafficCount));
            if (pick >= s_gameTraffic.Length)
            {
                material = (TransferManager.TransferReason)(Reason.FoodProducts + (pick - s_gameTraffic.Length));
                return TruckUtils.GetTruck(material, ItemClass.Level.Level1, ref randomizer);
            }

            ThroughTraffic traffic = s_gameTraffic[pick];
            material = (TransferManager.TransferReason)traffic.m_material;
            return Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref randomizer, ItemClass.Service.Industrial, traffic.m_subService, traffic.m_level);
        }

        private static void SendTruck(ushort buildingID, ref Building data, VehicleInfo truck, TransferManager.TransferReason material, TransferManager.TransferOffer offer, bool isThroughTraffic)
        {
            VehicleManager vehicleManager = Singleton<VehicleManager>.instance;
            if (!vehicleManager.CreateVehicle(out ushort vehicle, ref Singleton<SimulationManager>.instance.m_randomizer, truck, data.m_position, material, false, true))
            {
                return;
            }

            ref Vehicle vehicleData = ref vehicleManager.m_vehicles.m_buffer[vehicle];
            if (isThroughTraffic)
            {
                vehicleData.m_flags |= Vehicle.Flags.DummyTraffic;
                vehicleData.m_flags &= ~Vehicle.Flags.WaitingCargo;
            }
            truck.m_vehicleAI.SetSource(vehicle, ref vehicleData, buildingID);
            truck.m_vehicleAI.StartTransfer(vehicle, ref vehicleData, material, offer);
        }
    }
}
