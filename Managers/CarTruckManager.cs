using System;
using System.Collections.Generic;
using System.Linq;
using IndustriesMeetsSunsetHarbor.Serializer;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>
    /// The number of cars that each truck carries. The same trucks also bring other products, so the cargo capacity
    /// of the truck stays as it is and only a load of cars gets another one.
    /// </summary>
    public static class CarTruckManager
    {
        // by prefab index, only the trucks that the player has changed. Always replaced as a whole, as the simulation reads it.
        private static volatile Dictionary<int, int> s_loads = [];

        public static void Init()
        {
            Init(CarTruckFile.FileName);
        }

        public static void Init(string fileName)
        {
            s_loads = [];
            try
            {
                Load(fileName);
            }
            catch (Exception e)
            {
                // the file is not saved then, so nothing that the player wrote is lost
                LogHelper.Error("the file with the cars per truck can not be used, all trucks use their own cargo capacity: " + fileName, e);
            }
        }

        public static void Deinit()
        {
            s_loads = [];
        }

        private static void Load(string fileName)
        {
            var file = CarTruckFile.Load(fileName);
            var loads = new Dictionary<int, int>();
            bool changed = false;

            foreach (var info in FindTrucks(file))
            {
                int calculated = ResourceUnits.GetCars(((CargoTruckAI)info.m_vehicleAI).m_cargoCapacity);
                var truck = file.Trucks.FirstOrDefault(entry => entry.Name == info.name);
                if (truck == null)
                {
                    truck = new CarTruckFile.Truck { Name = info.name, Cars = calculated, Calculated = calculated };
                    file.Trucks.Add(truck);
                    changed = true;
                }
                else if (truck.Calculated != calculated)
                {
                    // the asset has another capacity now, a number of the player stays
                    if (truck.Cars == truck.Calculated || truck.Cars <= 0)
                    {
                        truck.Cars = calculated;
                    }
                    truck.Calculated = calculated;
                    changed = true;
                }

                if (truck.Cars > 0 && truck.Cars != calculated)
                {
                    loads[info.m_prefabDataIndex] = ResourceUnits.GetLoad(truck.Cars);
                }
            }

            s_loads = loads;
            if (changed)
            {
                file.Save(fileName);
            }
        }

        // The trucks that the game can send with cars, and the ones that the player added to the file
        private static List<VehicleInfo> FindTrucks(CarTruckFile file)
        {
            var trucks = new List<VehicleInfo>();
            for (uint i = 0; i < PrefabCollection<VehicleInfo>.PrefabCount(); i++)
            {
                var info = PrefabCollection<VehicleInfo>.GetPrefab(i);
                if (info == null || info.m_vehicleAI is not CargoTruckAI)
                {
                    continue;
                }
                // Transfer Manager Extended picks one of this class
                bool isCarTruck = info.m_placementStyle == ItemClass.Placement.Automatic && info.m_class.m_service == ItemClass.Service.PlayerIndustry &&
                    info.m_class.m_subService == ItemClass.SubService.None && info.m_class.m_level == ItemClass.Level.Level2;
                if (isCarTruck || file.Trucks.Any(entry => entry.Name == info.name))
                {
                    trucks.Add(info);
                }
            }
            return trucks;
        }

        /// <summary>What fits in this truck with its material.</summary>
        public static int GetCapacity(CargoTruckAI truckAI, ref Vehicle data)
        {
            return ResourceUnits.IsCar((CustomTransferReason.Reason)data.m_transferType) && s_loads.TryGetValue(truckAI.m_info.m_prefabDataIndex, out int load)
                ? load
                : truckAI.m_cargoCapacity;
        }
    }
}
