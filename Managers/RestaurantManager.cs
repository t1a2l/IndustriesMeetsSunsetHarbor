using System;
using System.Collections.Generic;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    public static class RestaurantManager
    {

        public struct RestaurantDeliveryData
        {
            public ushort deliveryVehicleId;
            public ushort buildingId;
            public uint citizenId;
            public ushort restaurantId;
            public bool mealCooked;
            public int mealType;
        }

        public struct RestaurantSitDownData
        {
            public uint citizenId;
            public int mealType;
            public DateTime enterTime;
        }

        public static Dictionary<ushort, List<RestaurantDeliveryData>> RestaurantsDeliveries {get; private set;}

        public static Dictionary<ushort, List<RestaurantSitDownData>> RestaurantsSitDowns {get; private set;}

        // per restaurant, when to drop deliveries that are still waiting for a vehicle (not saved)
        public static Dictionary<ushort, DateTime> WaitingForDeliveryVehicleTimers {get; private set;}

        // everyone in RestaurantsDeliveries, for a quick lookup (not saved). Colors are read from another thread than the simulation, so use the lock.
        private static readonly HashSet<uint> CitizensWaitingForDelivery = [];

        public static void Init()
        {
            RestaurantsDeliveries ??= [];
            RestaurantsSitDowns ??= [];
            WaitingForDeliveryVehicleTimers ??= [];
        }

        public static void Deinit()
        {
            RestaurantsDeliveries = [];
            RestaurantsSitDowns = [];
            WaitingForDeliveryVehicleTimers = [];
            RebuildCitizensWaitingForDelivery();
        }

        public static DateTime GetWaitingForDeliveryVehicleTimer(ushort buildingID)
        {
            return WaitingForDeliveryVehicleTimers.TryGetValue(buildingID, out DateTime timer) ? timer : DateTime.MinValue;
        }

        public static void SetWaitingForDeliveryVehicleTimer(ushort buildingID, DateTime timer)
        {
            WaitingForDeliveryVehicleTimers[buildingID] = timer;
        }

        public static List<RestaurantDeliveryData> GetRestaurantDeliveriesList(ushort buildingID)
        {
            if(!RestaurantsDeliveries.TryGetValue(buildingID, out List<RestaurantDeliveryData> DeliveriesList))
            {
                DeliveriesList = new List<RestaurantDeliveryData>();
                RestaurantsDeliveries[buildingID] = DeliveriesList;
            }
            return DeliveriesList;
        }

        public static List<RestaurantSitDownData> GetRestaurantSitDownsList(ushort buildingID)
        {
            if(!RestaurantsSitDowns.TryGetValue(buildingID, out List<RestaurantSitDownData> SitDownsList))
            {
                SitDownsList = [];
                RestaurantsSitDowns[buildingID] = SitDownsList;
            }
            return SitDownsList;
        }

        public static void SetRestaurantDeliveriesList(ushort buildingID, List<RestaurantDeliveryData> DeliveriesList)
        {
            RestaurantsDeliveries[buildingID] = DeliveriesList;
        }

        public static void SetRestaurantSitDownsList(ushort buildingID, List<RestaurantSitDownData> SitDownsList)
        {
            RestaurantsSitDowns[buildingID] = SitDownsList;
        }

        public static void AddDelivery(ushort restaurantId, RestaurantDeliveryData delivery)
        {
            GetRestaurantDeliveriesList(restaurantId).Add(delivery);
            lock (CitizensWaitingForDelivery)
            {
                CitizensWaitingForDelivery.Add(delivery.citizenId);
            }
        }

        public static void RemoveDeliveries(ushort restaurantId, Predicate<RestaurantDeliveryData> match)
        {
            var DeliveriesList = GetRestaurantDeliveriesList(restaurantId);
            var removed = DeliveriesList.FindAll(match);
            if (removed.Count == 0)
            {
                return;
            }
            DeliveriesList.RemoveAll(match);
            foreach (var delivery in removed)
            {
                // a citizen can still have another order
                if (!HasDelivery(delivery.citizenId))
                {
                    lock (CitizensWaitingForDelivery)
                    {
                        CitizensWaitingForDelivery.Remove(delivery.citizenId);
                    }
                }
            }
        }

        public static void RebuildCitizensWaitingForDelivery()
        {
            lock (CitizensWaitingForDelivery)
            {
                CitizensWaitingForDelivery.Clear();
                foreach (var restaurantDelivery in RestaurantsDeliveries)
                {
                    foreach (var delivery in restaurantDelivery.Value)
                    {
                        CitizensWaitingForDelivery.Add(delivery.citizenId);
                    }
                }
            }
        }

        public static bool IsCitizenWaitingForDelivery(uint citizenId)
        {
            lock (CitizensWaitingForDelivery)
            {
                return CitizensWaitingForDelivery.Contains(citizenId);
            }
        }

        private static bool HasDelivery(uint citizenId)
        {
            foreach(var restaurantDelivery in RestaurantsDeliveries)
            {
                if (restaurantDelivery.Value.Exists(item => item.citizenId == citizenId))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsBuildingWaitingForDelivery(ushort buildingId)
        {
            foreach(var restaurantDelivery in RestaurantsDeliveries)
            {
                if (restaurantDelivery.Value.Exists(item => item.buildingId == buildingId))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
