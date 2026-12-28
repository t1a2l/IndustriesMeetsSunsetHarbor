using System.Collections.Generic;
using UnityEngine;
using Reason = TransferManagerCore.CustomTransferReason.Reason;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>The game has colors for its own resources only, and shows all the others in gray.</summary>
    public static class ResourceColors
    {
        private static readonly Dictionary<Reason, Color> m_colors = new()
        {
            // farming
            { Reason.Fruits, new Color(0.78f, 0.22f, 0.20f) },
            { Reason.Vegetables, new Color(0.28f, 0.58f, 0.18f) },
            { Reason.Cotton, new Color(0.50f, 0.68f, 0.82f) },
            { Reason.Cows, new Color(0.58f, 0.36f, 0.20f) },
            { Reason.HighlandCows, new Color(0.82f, 0.45f, 0.10f) },
            { Reason.Sheep, new Color(0.70f, 0.66f, 0.50f) },
            { Reason.Pigs, new Color(0.85f, 0.50f, 0.56f) },
            { Reason.Milk, new Color(0.62f, 0.74f, 0.88f) },
            { Reason.Wool, new Color(0.62f, 0.54f, 0.74f) },
            { Reason.Pork, new Color(0.76f, 0.30f, 0.40f) },
            { Reason.RawHides, new Color(0.74f, 0.56f, 0.30f) },
            { Reason.Leather, new Color(0.50f, 0.27f, 0.10f) },
            // fishing
            { Reason.Anchovy, new Color(0.35f, 0.52f, 0.72f) },
            { Reason.Salmon, new Color(0.90f, 0.50f, 0.38f) },
            { Reason.Shellfish, new Color(0.82f, 0.36f, 0.26f) },
            { Reason.Tuna, new Color(0.20f, 0.34f, 0.58f) },
            { Reason.Algae, new Color(0.18f, 0.56f, 0.42f) },
            { Reason.Seaweed, new Color(0.34f, 0.46f, 0.14f) },
            { Reason.Mussels, new Color(0.32f, 0.28f, 0.50f) },
            { Reason.Trout, new Color(0.52f, 0.60f, 0.36f) },
            { Reason.FishMeal, new Color(0.66f, 0.52f, 0.36f) },
            { Reason.FishOil, new Color(0.84f, 0.64f, 0.16f) },
            // processed
            { Reason.ProcessedVegetableOil, new Color(0.80f, 0.70f, 0.14f) },
            { Reason.LiquidConcentrates, new Color(0.88f, 0.48f, 0.14f) },
            { Reason.ChemicalProducts, new Color(0.46f, 0.66f, 0.20f) },
            // factory products
            { Reason.FoodProducts, new Color(0.80f, 0.40f, 0.20f) },
            { Reason.BeverageProducts, new Color(0.20f, 0.58f, 0.74f) },
            { Reason.BakedGoods, new Color(0.80f, 0.58f, 0.28f) },
            { Reason.CannedFish, new Color(0.30f, 0.58f, 0.66f) },
            { Reason.Furnitures, new Color(0.56f, 0.38f, 0.18f) },
            { Reason.ElectronicProducts, new Color(0.16f, 0.50f, 0.46f) },
            { Reason.IndustrialSteel, new Color(0.38f, 0.48f, 0.62f) },
            { Reason.Tupperware, new Color(0.30f, 0.62f, 0.78f) },
            { Reason.Toys, new Color(0.84f, 0.30f, 0.50f) },
            { Reason.PrintedProducts, new Color(0.44f, 0.36f, 0.64f) },
            { Reason.TissuePaper, new Color(0.66f, 0.72f, 0.80f) },
            { Reason.Cloths, new Color(0.60f, 0.30f, 0.62f) },
            { Reason.PetroleumProducts, new Color(0.42f, 0.30f, 0.16f) },
            { Reason.Cars, new Color(0.72f, 0.16f, 0.16f) },
            { Reason.ElectricCars, new Color(0.22f, 0.60f, 0.34f) },
            { Reason.Footwear, new Color(0.64f, 0.34f, 0.18f) },
            { Reason.HouseParts, new Color(0.70f, 0.42f, 0.30f) },
            { Reason.Ship, new Color(0.18f, 0.40f, 0.66f) },
            // meals
            { Reason.MealsLow, new Color(0.84f, 0.60f, 0.18f) },
            { Reason.MealsMedium, new Color(0.84f, 0.44f, 0.16f) },
            { Reason.MealsHigh, new Color(0.72f, 0.24f, 0.28f) },
            { Reason.MealsDeliveryLow, new Color(0.84f, 0.60f, 0.18f) },
            { Reason.MealsDeliveryMedium, new Color(0.84f, 0.44f, 0.16f) },
            { Reason.MealsDeliveryHigh, new Color(0.72f, 0.24f, 0.28f) }
        };

        public static Color Get(TransferManager.TransferReason reason)
        {
            return m_colors.TryGetValue((Reason)reason, out Color color) ? color : IndustryWorldInfoPanel.instance.GetResourceColor(reason);
        }

        // the colors of buildings in the outside connections view, the game's list is too short for the added resources
        public static void AddToGame(ref Color[] gameColors)
        {
            if (gameColors == null)
            {
                return;
            }
            int oldLength = gameColors.Length;
            if (oldLength < 256)
            {
                Color[] colors = new Color[256];
                gameColors.CopyTo(colors, 0);
                for (int i = oldLength; i < colors.Length; i++)
                {
                    colors[i] = Color.gray;
                }
                gameColors = colors;
            }
            foreach (var pair in m_colors)
            {
                gameColors[(int)pair.Key] = pair.Value;
            }
        }
    }
}
