using System.Collections.Generic;
using System.Linq;
using IndustriesMeetsSunsetHarbor.AI;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    // Updates restaurant assets that were saved with an older version of the mod
    public static class RestaurantRecipes
    {
        private class Meal(string name, params float[] ingredients)
        {
            public readonly string m_name = name;

            // the amount of each input resource of the restaurant, in the same order
            public readonly float[] m_ingredients = ingredients;
        }

        private static readonly Dictionary<string, Meal[]> m_recipes = new()
        {
            // beverages, food, baked goods, canned fish, animal products, crops
            ["Chinese Fish Restaurant"] =
            [
                new Meal("Sweet and Sour Fish", 0.5f, 0.1f, 0f, 0.3f, 0f, 0.2f),
                new Meal("Fish Fried Rice", 0.5f, 0.1f, 0f, 0.2f, 0f, 0.4f),
                new Meal("Fish Dumplings", 0.5f, 0.1f, 0.2f, 0.2f),
                new Meal("Beef Noodles", 0.5f, 0.2f, 0f, 0f, 0.3f, 0.2f)
            ],
            // beverages, food, canned fish, nothing, fish
            ["Frank's Fish Sticks"] =
            [
                new Meal("Fish Sticks", 0.5f, 0.1f, 0f, 0f, 0.3f),
                new Meal("Fish and Chips", 0.5f, 0.2f, 0f, 0f, 0.3f),
                new Meal("Fish Sandwich", 0.5f, 0.2f, 0.2f),
                new Meal("Grilled Fish", 0.5f, 0.05f, 0f, 0f, 0.4f)
            ],
            // beverages, food, baked goods, nothing, flour, animal products, crops
            ["Italian Meat Restaurant"] =
            [
                new Meal("Spaghetti Bolognese", 0.5f, 0.1f, 0f, 0f, 0.2f, 0.2f, 0.05f),
                new Meal("Lasagna", 0.5f, 0.1f, 0f, 0f, 0.2f, 0.3f),
                new Meal("Meat Pizza", 0.5f, 0.1f, 0f, 0f, 0.3f, 0.2f, 0.05f),
                new Meal("Meatball Sandwich", 0.5f, 0.05f, 0.2f, 0f, 0f, 0.2f)
            ],
            // beverages, food, baked goods, nothing, fish, animal products, crops
            ["Longhorn Steakhouse"] =
            [
                new Meal("CheeseBurger", 0.5f, 0.02f, 0.05f, 0f, 0f, 0.18f, 0.05f),
                new Meal("Grilled Chicken", 0.5f, 0.03f, 0f, 0f, 0f, 0.2f, 1.5f),
                new Meal("Shrimps", 0.5f, 0.02f, 0f, 0f, 0.03f, 0f, 0.3f),
                new Meal("Ribeye Steak", 0f, 0f, 0f, 0f, 0f, 0.6f)
            ],
            // beverages, food, baked goods, canned fish, animal products
            ["Sea View Restaurant"] =
            [
                new Meal("Fish Platter", 0.5f, 0.1f, 0.05f, 0.4f),
                new Meal("Fish Soup", 0.5f, 0.1f, 0.1f, 0.2f),
                new Meal("Fish Sandwich", 0.5f, 0.05f, 0.2f, 0.2f),
                new Meal("Steak", 0.5f, 0.1f, 0f, 0f, 0.4f)
            ]
        };

        // The assets have the resource numbers of the old More Transfer Reasons mod. Those are the numbers of people and
        // services in the game, which a restaurant never has as a resource, so they can only be the old ones.
        public static void UpdateSavedResources(RestaurantAI restaurantAI)
        {
            restaurantAI.m_inputResource1 = GetCurrentResource(restaurantAI.m_inputResource1);
            restaurantAI.m_inputResource2 = GetCurrentResource(restaurantAI.m_inputResource2);
            restaurantAI.m_inputResource3 = GetCurrentResource(restaurantAI.m_inputResource3);
            restaurantAI.m_inputResource4 = GetCurrentResource(restaurantAI.m_inputResource4);
            restaurantAI.m_inputResource5 = GetCurrentResource(restaurantAI.m_inputResource5);
            restaurantAI.m_inputResource6 = GetCurrentResource(restaurantAI.m_inputResource6);
            restaurantAI.m_inputResource7 = GetCurrentResource(restaurantAI.m_inputResource7);
            restaurantAI.m_inputResource8 = GetCurrentResource(restaurantAI.m_inputResource8);
            restaurantAI.m_outputResource1 = GetCurrentResource(restaurantAI.m_outputResource1);
            restaurantAI.m_outputResource2 = GetCurrentResource(restaurantAI.m_outputResource2);
        }

        private static CustomTransferReason.Reason GetCurrentResource(CustomTransferReason.Reason resource)
        {
            return (int)resource switch
            {
                0 => CustomTransferReason.Reason.MealsDeliveryLow,
                1 => CustomTransferReason.Reason.MealsDeliveryMedium,
                2 => CustomTransferReason.Reason.MealsDeliveryHigh,
                3 => CustomTransferReason.Reason.FoodProducts,
                4 => CustomTransferReason.Reason.BeverageProducts,
                5 => CustomTransferReason.Reason.BakedGoods,
                6 => CustomTransferReason.Reason.CannedFish,
                10 => CustomTransferReason.Reason.MealsLow,
                11 => CustomTransferReason.Reason.MealsMedium,
                12 => CustomTransferReason.Reason.MealsHigh,
                _ => resource
            };
        }

        public static void SetMissingRecipes(string name, RestaurantAI restaurantAI)
        {
            if (restaurantAI.m_mealRecipes.Any(amount => amount > 0f))
            {
                return;
            }
            foreach (var recipe in m_recipes)
            {
                if (!name.Contains(recipe.Key))
                {
                    continue;
                }
                for (int meal = 0; meal < recipe.Value.Length; meal++)
                {
                    restaurantAI.m_mealNames[meal] = recipe.Value[meal].m_name;
                    for (int i = 0; i < recipe.Value[meal].m_ingredients.Length; i++)
                    {
                        restaurantAI.SetRecipeIngredient(meal, i, recipe.Value[meal].m_ingredients[i]);
                    }
                }
                return;
            }
        }
    }
}
