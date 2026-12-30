using System.Collections.Generic;
using System.Linq;
using ColossalFramework;
using ColossalFramework.Math;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    // Which vehicles a restaurant sends out with its deliveries
    public static class RestaurantVehicleManager
    {
        // names of the original vehicles, also of those that are missing now. Changed by the panel and read by the simulation, so use the lock.
        private static readonly Dictionary<ushort, List<string>> m_vehicles = [];

        public static void Init()
        {
            lock (m_vehicles)
            {
                m_vehicles.Clear();
            }
        }

        public static void Deinit()
        {
            Init();
        }

        public static string[] Get(ushort buildingID)
        {
            lock (m_vehicles)
            {
                return m_vehicles.TryGetValue(buildingID, out var names) ? names.ToArray() : [];
            }
        }

        public static KeyValuePair<ushort, string[]>[] GetAll()
        {
            lock (m_vehicles)
            {
                return m_vehicles.Select(item => new KeyValuePair<ushort, string[]>(item.Key, item.Value.ToArray())).ToArray();
            }
        }

        public static void Set(ushort buildingID, IEnumerable<string> names)
        {
            var list = names.Where(name => !string.IsNullOrEmpty(name)).Distinct().ToList();
            lock (m_vehicles)
            {
                if (list.Count == 0)
                {
                    m_vehicles.Remove(buildingID);
                }
                else
                {
                    m_vehicles[buildingID] = list;
                }
            }
        }

        public static void Remove(ushort buildingID)
        {
            if (Get(buildingID).Length > 0)
            {
                Set(buildingID, []);
                Update();
            }
        }

        public static HashSet<string> GetUsed()
        {
            return new HashSet<string>(GetAll().SelectMany(item => item.Value));
        }

        // The player ticks or unticks a vehicle
        public static void Select(ushort buildingID, string name, bool selected)
        {
            Set(buildingID, selected ? Get(buildingID).Concat([name]) : Get(buildingID).Where(item => item != name));
            Update();
        }

        // Gives the vehicles of this restaurant to all others of the same type, and returns how many that are
        public static int CopyToSameType(ushort buildingID)
        {
            var buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            var names = Get(buildingID);
            int count = 0;
            for (int i = 1; i < buildings.Length; i++)
            {
                if (i != buildingID && buildings[i].m_flags != 0 && buildings[i].m_infoIndex == buildings[buildingID].m_infoIndex)
                {
                    Set((ushort)i, names);
                    count++;
                }
            }
            Update();
            return count;
        }

        // The vehicles in a saved city can be unknown to the mod settings, for example on another computer. They start after the next load.
        public static void CityLoaded()
        {
            DeliveryVehicleManager.Mark(GetUsed());
            DeliveryVehicleManager.RefreshTraffic();
        }

        // One of the vehicles of this restaurant, or a normal one. Null when there are none at all.
        public static VehicleInfo Choose(ushort buildingID, ref Randomizer randomizer)
        {
            var vehicles = Get(buildingID).Select(DeliveryVehicleManager.GetDeliveryVehicle).Where(info => info != null).ToArray();
            return vehicles.Length > 0 ? vehicles[randomizer.Int32((uint)vehicles.Length)] : DeliveryVehicleManager.GetDefaultVehicle(ref randomizer);
        }

        private static void Update()
        {
            DeliveryVehicleManager.Mark(GetUsed());
            Singleton<SimulationManager>.instance.AddAction(DeliveryVehicleManager.RefreshTraffic);
        }
    }
}
