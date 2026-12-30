using ColossalFramework;
using ColossalFramework.Math;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    // Which truck carries which of the added products
    public static class TruckUtils
    {
        // The added products that are moved by truck
        public static bool IsTruckMaterial(TransferManager.TransferReason material)
        {
            return material >= (TransferManager.TransferReason)CustomTransferReason.Reason.Anchovy &&
                   material <= (TransferManager.TransferReason)CustomTransferReason.Reason.HouseParts;
        }

        public static VehicleInfo GetTruck(TransferManager.TransferReason material, ItemClass.Level level, ref Randomizer randomizer)
        {
            ItemClass.Service service = ItemClass.Service.Industrial;
            ItemClass.SubService subService = ItemClass.SubService.None;
            switch (material)
            {
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Anchovy:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Salmon:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Shellfish:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Tuna:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Algae:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Seaweed:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Mussels:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Trout:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.FishMeal:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.FishOil:
                    // The class also has fishing boats, so we have to ask for a truck
                    return Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref randomizer, ItemClass.Service.Fishing, ItemClass.SubService.None, ItemClass.Level.Level1, VehicleInfo.VehicleType.Car);
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Milk:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.RawHides:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Pork:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Fruits:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Vegetables:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Wool:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Cotton:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.ProcessedVegetableOil:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.LiquidConcentrates:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.ChemicalProducts:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Leather:
                    subService = ItemClass.SubService.IndustrialFarming;
                    break;
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Cows:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.HighlandCows:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Sheep:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Pigs:
                    service = ItemClass.Service.PlayerIndustry;
                    subService = ItemClass.SubService.PlayerIndustryFarming;
                    break;
                case (TransferManager.TransferReason)CustomTransferReason.Reason.FoodProducts:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.BeverageProducts:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.BakedGoods:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.CannedFish:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Furnitures:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.ElectronicProducts:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Tupperware:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Toys:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.PrintedProducts:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.TissuePaper:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Cloths:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Footwear:
                case TransferManager.TransferReason.LuxuryProducts: // only for imports, the game sends the local trucks
                    service = ItemClass.Service.PlayerIndustry;
                    level = ItemClass.Level.Level1;
                    break;
                case (TransferManager.TransferReason)CustomTransferReason.Reason.Cars:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.ElectricCars:
                case (TransferManager.TransferReason)CustomTransferReason.Reason.HouseParts:
                    service = ItemClass.Service.PlayerIndustry;
                    level = ItemClass.Level.Level2;
                    break;
                case (TransferManager.TransferReason)CustomTransferReason.Reason.IndustrialSteel:
                    service = ItemClass.Service.PlayerIndustry;
                    level = ItemClass.Level.Level3;
                    VehicleInfo steelTruck = Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref randomizer, service, subService, level);
                    if (steelTruck != null)
                    {
                        return steelTruck;
                    }
                    // the game has no truck of this level, without a custom one use the truck of the unique factories
                    level = ItemClass.Level.Level2;
                    break;
                case (TransferManager.TransferReason)CustomTransferReason.Reason.PetroleumProducts:
                    service = ItemClass.Service.Industrial;
                    subService = ItemClass.SubService.IndustrialOil;
                    level = ItemClass.Level.Level1;
                    break;
                default:
                    return Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref randomizer, service, subService, level);
            }
            return Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref randomizer, service, subService, level);
        }
    }
}
