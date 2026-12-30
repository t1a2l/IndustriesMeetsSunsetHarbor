using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ColossalFramework.Math;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using TransferManagerCore.CustomManager;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    // What a shop orders besides Goods
    public static class ShopTypeManager
    {
        // the numbers are saved with the city, so only add new ones at the end
        public enum ShopType : byte
        {
            General = 0,
            Grocery = 1,
            Clothes = 2,
            Home = 3,
            Electronics = 4
        }

        // the names in the dropdown, in the order of ShopType
        public static readonly string[] Names =
        [
            "General (a bit of everything)",
            "Grocery",
            "Clothes",
            "Home",
            "Electronics and leisure"
        ];

        // Cars are not in here, the shops do not sell them
        private static readonly CustomTransferReason.Reason[][] m_products =
        [
            [
                CustomTransferReason.Reason.BakedGoods,
                CustomTransferReason.Reason.BeverageProducts,
                CustomTransferReason.Reason.CannedFish,
                CustomTransferReason.Reason.Cloths,
                CustomTransferReason.Reason.ElectronicProducts,
                CustomTransferReason.Reason.FoodProducts,
                CustomTransferReason.Reason.Footwear,
                CustomTransferReason.Reason.Furnitures,
                CustomTransferReason.Reason.HouseParts,
                CustomTransferReason.Reason.LuxuryProducts, // Jewelry
                CustomTransferReason.Reason.PrintedProducts,
                CustomTransferReason.Reason.Toys,
                CustomTransferReason.Reason.Tupperware,
                CustomTransferReason.Reason.TissuePaper
            ],
            [CustomTransferReason.Reason.FoodProducts, CustomTransferReason.Reason.BeverageProducts, CustomTransferReason.Reason.BakedGoods, CustomTransferReason.Reason.CannedFish],
            [CustomTransferReason.Reason.Cloths, CustomTransferReason.Reason.Footwear, CustomTransferReason.Reason.LuxuryProducts],
            [CustomTransferReason.Reason.Furnitures, CustomTransferReason.Reason.Tupperware, CustomTransferReason.Reason.TissuePaper],
            [CustomTransferReason.Reason.ElectronicProducts, CustomTransferReason.Reason.Toys, CustomTransferReason.Reason.PrintedProducts]
        ];

        // Words in the name of a building asset. Each one is the start of a word, with a space at the end it is the whole word. The first match counts.
        private static readonly KeyValuePair<ShopType, string[]>[] m_keywords =
        [
            new(ShopType.Clothes, ["cloth", "fashion", "shoe", "sneaker", "footwear", "boutique", "apparel", "jewel"]),
            new(ShopType.Home, ["furniture", "ikea", "home depot", "homeware", "hardware", "household"]),
            new(ShopType.Electronics, ["electronic", "computer", "toy ", "toys ", "bookstore", "bookshop", "books "]),
            new(ShopType.Grocery, ["grocer", "supermarket", "market ", "bakery", "butcher", "deli ", "convenience", "food", "liquor"])
        ];

        // only the shops that the player changed, changed by the simulation and also read by the panel, so use the lock
        private static readonly Dictionary<ushort, ShopType> ShopTypes = [];

        private static MethodInfo m_getRealTimeType;

        public static void Init()
        {
            lock (ShopTypes)
            {
                ShopTypes.Clear();
            }
        }

        public static void Deinit()
        {
            Init();
            m_getRealTimeType = null;
        }

        // Real Time knows if people go to a shop for food. There is no reference to that mod, so without it, or when it changes, the shop is just a general one.
        public static void ConnectRealTime(Assembly realTime)
        {
            m_getRealTimeType = realTime?.GetType("RealTime.Managers.CommercialBuildingTypesManager")
                ?.GetMethod("GetCommercialBuildingType", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(ushort)], null);
        }

        public static bool IsShop(BuildingInfo info)
        {
            return info != null && info.m_buildingAI is CommercialBuildingAI ai && ai.m_incomingResource is TransferManager.TransferReason.Goods or TransferManager.TransferReason.Food;
        }

        public static ShopType GetShopType(ushort buildingID, BuildingInfo info)
        {
            lock (ShopTypes)
            {
                if (ShopTypes.TryGetValue(buildingID, out ShopType shopType))
                {
                    return shopType;
                }
            }
            return GetDefault(buildingID, info);
        }

        public static void SetShopType(ushort buildingID, ShopType shopType)
        {
            lock (ShopTypes)
            {
                ShopTypes[buildingID] = shopType;
            }
        }

        public static void Remove(ushort buildingID)
        {
            lock (ShopTypes)
            {
                ShopTypes.Remove(buildingID);
            }
        }

        public static KeyValuePair<ushort, ShopType>[] GetChanged()
        {
            lock (ShopTypes)
            {
                return [.. ShopTypes];
            }
        }

        public static CustomTransferReason.Reason[] GetProducts(ShopType shopType)
        {
            return m_products[(int)shopType];
        }

        // The special product that the shop orders, None when it has to order Goods. Another one each week.
        public static CustomTransferReason.Reason GetSpecialOrder(ushort buildingID, BuildingInfo info, uint week)
        {
            var products = m_products[(int)GetShopType(buildingID, info)];
            var rng = new Randomizer(buildingID ^ week);

            // from the own factories and warehouses first
            int localCount = products.Count(ImportProducts.HasLocalSupply);
            if (localCount != 0)
            {
                return products.Where(ImportProducts.HasLocalSupply).ElementAtOrDefault(rng.Int32((uint)localCount));
            }

            var product = products[rng.Int32((uint)products.Length)];
            return ImportProducts.CanShopImport(buildingID, product) ? product : CustomTransferReason.Reason.None;
        }

        private static ShopType GetDefault(ushort buildingID, BuildingInfo info)
        {
            // "2x2_ToyStore01" becomes " x toy store "
            string name = " " + string.Join(" ", [.. Regex.Matches(info.name, "[A-Z]?[a-z]+|[A-Z]+").Cast<Match>().Select(m => m.Value.ToLowerInvariant())]) + " ";
            foreach (var keywords in m_keywords)
            {
                if (keywords.Value.Any(word => name.Contains(" " + word)))
                {
                    return keywords.Key;
                }
            }
            return IsOnlyFoodInRealTime(buildingID) ? ShopType.Grocery : ShopType.General;
        }

        private static bool IsOnlyFoodInRealTime(ushort buildingID)
        {
            const int food = 4;
            if (m_getRealTimeType == null)
            {
                return false;
            }
            try
            {
                return Convert.ToInt32(m_getRealTimeType.Invoke(null, [buildingID])) == food;
            }
            catch (Exception e)
            {
                LogHelper.Warning("the shop types of Real Time can't be read: {0}", e.Message);
                m_getRealTimeType = null;
                return false;
            }
        }
    }
}
