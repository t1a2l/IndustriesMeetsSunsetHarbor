using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.UI;
using UnityEngine;
using static TransferManagerCore.CustomTransferReason;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    class AtlasUtils
    {
        public static string[] NotificationSpriteNames =
        [
            "BuildingNotificationWaitingDeliveryCritical",
            "BuildingNotificationWaitingDelivery",
            "BuildingNotificationWaitingDeliveryFirst"
        ];

        public static string[] InfoIconRestaurantButton =
        [
            "InfoIconRestaurant",
	    "InfoIconRestaurantDisabled",
            "InfoIconRestaurantFocused",
            "InfoIconRestaurantHovered",
	    "InfoIconRestaurantPressed"
        ];

        public static string[] MealsSpriteNames =
        [
            "Meals",
            "OrderedMeals"
        ];

        // same order as the pictures in IndustriesMeetsSunsetHarborAtlas.png
        public static string[] ResourceSpriteNames =
        [
            "Algae",
            "Anchovy",
            "BakedGoods",
            "BeverageProducts",
            "CannedFish",
            "Cars",
            "ChemicalProducts",
            "Cloths",
            "Cotton",
            "Cows",
            "ElectronicProducts",
            "FishMeal",
            "FishOil",
            "FoodProducts",
            "Footwear",
            "Fruits",
            "Furnitures",
            "HighlandCows",
            "HouseParts",
            "IndustrialSteel",
            "Leather",
            "LiquidConcentrates",
            "Milk",
            "MixedResources",
            "Mussels",
            "PetroleumProducts",
            "Pigs",
            "Pork",
            "PrintedProducts",
            "ProcessedVegetableOil",
            "RawHides",
            "Salmon",
            "Seaweed",
            "Sheep",
            "Shellfish",
            "Ship",
            "TissuePaper",
            "Toys",
            "Trout",
            "Tuna",
            "Tupperware",
            "Vegetables",
            "Wool"
        ];

        public static void CreateAtlas()
        {
            if (TextureUtils.GetAtlas("DeliveryNotificationAtlas") == null)
            {
                TextureUtils.InitialiseAtlas("DeliveryNotificationAtlas");
                TextureUtils.AddSpriteToAtlas(new Rect(2, 2, 77, 78), NotificationSpriteNames[0], "DeliveryNotificationAtlas");
                TextureUtils.AddSpriteToAtlas(new Rect(83, 1, 80, 79), NotificationSpriteNames[1], "DeliveryNotificationAtlas");
                TextureUtils.AddSpriteToAtlas(new Rect(169, 3, 71, 77), NotificationSpriteNames[2], "DeliveryNotificationAtlas");

            }
            if (TextureUtils.GetAtlas("InfoIconRestaurantButtonAtlas") == null)
            {
                TextureUtils.InitialiseAtlas("InfoIconRestaurantButtonAtlas");
                for (int i = 0; i < InfoIconRestaurantButton.Length; i++)
                {
                    TextureUtils.AddSpriteToAtlas(new Rect(36 * i, 2, 34, 34), InfoIconRestaurantButton[i], "InfoIconRestaurantButtonAtlas");
                }
            }
            if (TextureUtils.GetAtlas("MealsAtlas") == null)
            {
                TextureUtils.InitialiseAtlas("MealsAtlas");
                for (int i = 0; i < MealsSpriteNames.Length; i++)
                {
                    TextureUtils.AddSpriteToAtlas(new Rect(32 * i + 2, 2, 30, 30), MealsSpriteNames[i], "MealsAtlas");
                }
            }
            if (TextureUtils.GetAtlas("RestaurantThumbnailAtlas") == null)
            {
                TextureUtils.InitialiseAtlas("RestaurantThumbnailAtlas");
                TextureUtils.AddSpriteToAtlas(new Rect(0, 0, 109, 100), "ItalianRestaurant", "RestaurantThumbnailAtlas");
            }
            if (TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas") == null)
            {
                TextureUtils.InitialiseAtlas("IndustriesMeetsSunsetHarborAtlas");
                for (int i = 0; i < ResourceSpriteNames.Length; i++)
                {
                    TextureUtils.AddSpriteToAtlas(new Rect(32 * i, 0, 32, 32), ResourceSpriteNames[i], "IndustriesMeetsSunsetHarborAtlas");
                }
            }
        }

        public static UITextureAtlas GetResourceAtlas(Reason reason)
        {
            if (reason != Reason.None)
            {
                if (reason >= Reason.MealsDeliveryLow)
                {
                    return TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                }
            }
            return UITextures.InGameAtlas;
        }

        public static string GetSpriteName(Reason transferReason, bool isStorageBuilding = false)
        {
            if (transferReason < Reason.MealsDeliveryLow)
            {
                return IndustryWorldInfoPanel.ResourceSpriteName((TransferManager.TransferReason)transferReason, isStorageBuilding);
            }

            return transferReason switch
            {
                Reason.Algae => "Algae",
                Reason.Anchovy => "Anchovy",
                Reason.BakedGoods => "BakedGoods",
                Reason.BeverageProducts => "BeverageProducts",
                Reason.CannedFish => "CannedFish",
                Reason.Cars or Reason.ElectricCars => "Cars",
                Reason.ChemicalProducts => "ChemicalProducts",
                Reason.Cloths => "Cloths",
                Reason.Cotton => "Cotton",
                Reason.Cows => "Cows",
                Reason.ElectronicProducts => "ElectronicProducts",
                Reason.FishMeal => "FishMeal",
                Reason.FishOil => "FishOil",
                Reason.FoodProducts => "FoodProducts",
                Reason.Footwear => "Footwear",
                Reason.Fruits => "Fruits",
                Reason.Furnitures => "Furnitures",
                Reason.HighlandCows => "HighlandCows",
                Reason.HouseParts => "HouseParts",
                Reason.IndustrialSteel => "IndustrialSteel",
                Reason.Leather => "Leather",
                Reason.LiquidConcentrates => "LiquidConcentrates",
                Reason.Milk => "Milk",
                Reason.Mussels => "Mussels",
                Reason.PetroleumProducts => "PetroleumProducts",
                Reason.Pigs => "Pigs",
                Reason.Pork => "Pork",
                Reason.PrintedProducts => "PrintedProducts",
                Reason.ProcessedVegetableOil => "ProcessedVegetableOil",
                Reason.RawHides => "RawHides",
                Reason.Salmon => "Salmon",
                Reason.Seaweed => "Seaweed",
                Reason.Sheep => "Sheep",
                Reason.Shellfish => "Shellfish",
                Reason.Ship => "Ship",
                Reason.TissuePaper => "TissuePaper",
                Reason.Toys => "Toys",
                Reason.Trout => "Trout",
                Reason.Tuna => "Tuna",
                Reason.Tupperware => "Tupperware",
                Reason.Vegetables => "Vegetables",
                Reason.Wool => "Wool",
                _ => "",
            };
        }
    }
}
