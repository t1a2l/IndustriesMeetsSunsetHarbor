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

        public static bool IsCitizenWaitingForDelivery(uint citizenId)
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
