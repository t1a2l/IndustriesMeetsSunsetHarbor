using System;
using System.Linq;
using IndustriesMeetsSunsetHarbor.AI;
using TransferManagerCore;
using UnityEngine;
using Reason = TransferManagerCore.CustomTransferReason.Reason;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    /// <summary>
    /// The kinds of restaurants that a building of the player can become.
    /// </summary>
    public class RestaurantType
    {
        public string Name;

        // the meals are the ones of this restaurant in RestaurantRecipes, so the resources have the same order as there
        public string Recipes;

        public Reason[] Resources;

        // 1 to 3
        public int Quality;

        public int[] Workers = [3, 2, 3, 2];

        public int[] Visitors;

        public int Deliveries = 4;

        public int Cost = 1000;

        // for each week
        public int Upkeep = 16;

        public int Electricity = 10;

        public int Water = 10;

        public int Garbage = 10;

        public void Apply(RestaurantAI ai)
        {
            ai.m_inputResource1 = GetResource(0);
            ai.m_inputResource2 = GetResource(1);
            ai.m_inputResource3 = GetResource(2);
            ai.m_inputResource4 = GetResource(3);
            ai.m_inputResource5 = GetResource(4);
            ai.m_inputResource6 = GetResource(5);
            ai.m_inputResource7 = GetResource(6);
            ai.m_inputResource8 = GetResource(7);
            ai.quality = Quality;
            ai.m_outputResource1 = Quality switch { 1 => Reason.MealsDeliveryLow, 2 => Reason.MealsDeliveryMedium, _ => Reason.MealsDeliveryHigh };
            ai.m_outputResource2 = Quality switch { 1 => Reason.MealsLow, 2 => Reason.MealsMedium, _ => Reason.MealsHigh };
            ai.m_resourceThreshold = 10f;
            ai.m_mealNames = new string[4];
            ai.m_mealRecipes = new float[32];
            RestaurantRecipes.SetMissingRecipes(Recipes, ai);
            ai.m_electricityConsumption = Electricity;
            ai.m_waterConsumption = Water;
            ai.m_sewageAccumulation = Water;
            ai.m_garbageAccumulation = Garbage;
            SetValues(ai, Workers, Visitors, Deliveries, Cost, Upkeep);
        }

        public static void SetValues(RestaurantAI ai, int[] workers, int[] visitors, int deliveries, int cost, int upkeep)
        {
            ai.m_workPlaceCount0 = workers[0];
            ai.m_workPlaceCount1 = workers[1];
            ai.m_workPlaceCount2 = workers[2];
            ai.m_workPlaceCount3 = workers[3];
            ai.m_visitPlaceCount0 = visitors[0];
            ai.m_visitPlaceCount1 = visitors[1];
            ai.m_visitPlaceCount2 = visitors[2];
            ai.m_DeliveryVehicleCount = deliveries;
            ai.m_constructionCost = cost;
            // the game shows 16 for each week when this is 100
            ai.m_maintenanceCost = Mathf.RoundToInt(upkeep / 0.16f);
        }

        private Reason GetResource(int index) => index < Resources.Length ? Resources[index] : Reason.None;
    }

    public static class RestaurantTypes
    {
        private static readonly RestaurantType[] s_types =
        [
            new RestaurantType
            {
                Name = "Chinese", Recipes = "Chinese Fish Restaurant", Quality = 2, Visitors = [10, 10, 10], Deliveries = 5,
                Resources = [Reason.BeverageProducts, Reason.FoodProducts, Reason.BakedGoods, Reason.CannedFish, Reason.AnimalProducts, Reason.Crops]
            },
            new RestaurantType
            {
                Name = "FriedFish", Recipes = "Frank's Fish Sticks", Quality = 3, Workers = [25, 20, 10, 2], Visitors = [20, 40, 50], Cost = 15000, Garbage = 8,
                Resources = [Reason.BeverageProducts, Reason.FoodProducts, Reason.CannedFish, Reason.None, Reason.Fish]
            },
            new RestaurantType
            {
                Name = "Italian", Recipes = "Italian Meat Restaurant", Quality = 3, Visitors = [0, 10, 40], Deliveries = 3,
                Resources = [Reason.BeverageProducts, Reason.FoodProducts, Reason.BakedGoods, Reason.None, Reason.Flours, Reason.AnimalProducts, Reason.Crops]
            },
            new RestaurantType
            {
                Name = "Steakhouse", Recipes = "Longhorn Steakhouse", Quality = 1, Visitors = [30, 30, 30],
                Resources = [Reason.BeverageProducts, Reason.FoodProducts, Reason.BakedGoods, Reason.None, Reason.Fish, Reason.AnimalProducts, Reason.Crops]
            },
            new RestaurantType
            {
                Name = "Seafood", Recipes = "Sea View Restaurant", Quality = 2, Visitors = [30, 40, 10], Cost = 3500, Upkeep = 120, Electricity = 2, Water = 1, Garbage = 1,
                Resources = [Reason.BeverageProducts, Reason.FoodProducts, Reason.BakedGoods, Reason.CannedFish, Reason.AnimalProducts]
            }
        ];

        public static string[] Names => s_types.Select(type => type.Name).ToArray();

        // null when there is no such type
        public static RestaurantType Find(string name)
        {
            return s_types.FirstOrDefault(type => string.Equals(type.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
