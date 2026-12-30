using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.Math;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Serializer;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    // Makes delivery vehicles and delivery people out of vehicles and citizens that are already in the game
    public static class DeliveryVehicleManager
    {
        // saved cities find a copy by its name, so do not change this
        public const string CopyPrefix = "Restaurant Delivery ";

        // longer ones are trucks
        private const float MaxLength = 8f;

        // for restaurants without vehicles of their own
        private static readonly string[] DefaultVehicles = ["Scooter", "Hatchback", "Van"];

        // winter maps have their own citizens
        private static readonly string[] Citizens =
        [
            "Young Adult Male", "Young Adult Male 2", "Young Adult Male 3",
            "Young Adult Female", "Young Adult Female 2", "Young Adult Female 3",
            "Young Adult Male Winter", "Young Adult Male Winter 2", "Young Adult Male Winter 3",
            "Young Adult Female Winter", "Young Adult Female Winter 2", "Young Adult Female Winter 3"
        ];

        // the panel, the loading and the simulation run on different threads, so use this lock for everything below
        private static readonly object m_lock = new();

        // Names of the vehicles that were ever chosen for a restaurant, in any city. They get a copy each time a city loads. Saved in the mod settings,
        // because a city needs the copies before its own data is read.
        private static readonly HashSet<string> m_marked = [];

        // by the name of the original
        private static readonly Dictionary<string, VehicleInfo> m_copies = [];

        private static readonly Dictionary<string, CitizenInfo> m_people = [];

        // originals that are kept out of the traffic, with their own setting
        private static readonly Dictionary<VehicleInfo, ItemClass.Placement> m_hidden = [];

        public static string[] MarkedVehicles
        {
            get
            {
                lock (m_lock)
                {
                    return m_marked.OrderBy(name => name, StringComparer.Ordinal).ToArray();
                }
            }
            set
            {
                lock (m_lock)
                {
                    m_marked.Clear();
                    m_marked.UnionWith((value ?? []).Where(name => !string.IsNullOrEmpty(name)));
                }
            }
        }

        // Called while a city loads, when all assets are there and before the city looks for its vehicles. Copies that exist already are kept.
        public static void CreateCopies()
        {
            if (!IsCity())
            {
                return;
            }
            RemoveDestroyed(m_copies);
            RemoveDestroyed(m_people);
            foreach (var name in DefaultVehicles.Concat(RestaurantBuildingManager.DeliveryVehicles).Concat(MarkedVehicles).Distinct())
            {
                Create(m_copies, name, CreateVehicle);
            }
            foreach (var name in Citizens)
            {
                Create(m_people, name, CreatePerson);
            }
            LocaleManager.eventLocaleChanged -= AddNames;
            LocaleManager.eventLocaleChanged += AddNames;
            AddNames();
        }

        // Called before the game makes its lists for the traffic
        public static void KeepOutOfTraffic()
        {
            // only what this city uses, another city can have the same vehicle in its traffic
            var used = IsCity() ? RestaurantVehicleManager.GetUsed() : [];
            lock (m_lock)
            {
                foreach (var hidden in m_hidden.ToArray())
                {
                    if (hidden.Key != null && used.Contains(hidden.Key.name))
                    {
                        continue;
                    }
                    if (hidden.Key != null)
                    {
                        hidden.Key.m_placementStyle = hidden.Value;
                    }
                    m_hidden.Remove(hidden.Key);
                }
                foreach (var name in used)
                {
                    var info = m_copies.ContainsKey(name) ? Find<VehicleInfo>(name) : null;
                    // the vehicles of the game itself stay in the traffic too
                    if (info != null && IsWorkshop(info) && info.m_placementStyle == ItemClass.Placement.Automatic && !IsLastOfItsKind(info))
                    {
                        if (!m_hidden.ContainsKey(info))
                        {
                            m_hidden[info] = info.m_placementStyle;
                        }
                        info.m_placementStyle = ItemClass.Placement.Procedural;
                    }
                }
            }
        }

        public static void Mark(IEnumerable<string> names)
        {
            int count;
            lock (m_lock)
            {
                count = m_marked.Count;
                m_marked.UnionWith(names);
                if (m_marked.Count == count)
                {
                    return;
                }
            }
            ModSettings.Save();
        }

        // On the simulation thread
        public static void RefreshTraffic()
        {
            typeof(VehicleManager).GetField("m_vehiclesRefreshed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Singleton<VehicleManager>.instance, false);
            Singleton<VehicleManager>.instance.RefreshTransferVehicles();
        }

        // The vehicle that makes the deliveries. Null when the asset is missing, or was marked after this city was loaded.
        public static VehicleInfo GetDeliveryVehicle(string name)
        {
            lock (m_lock)
            {
                if (m_copies.TryGetValue(name, out var copy) && copy != null)
                {
                    return copy;
                }
            }
            var info = Find<VehicleInfo>(name);
            return info != null && info.m_vehicleAI is RestaurantDeliveryVehicleAI ? info : null;
        }

        public static VehicleInfo GetDefaultVehicle(ref Randomizer randomizer)
        {
            // vehicles that were made for restaurants come first
            var vehicles = GetLoaded().Where(IsDeliveryAsset).ToList();
            if (vehicles.Count == 0)
            {
                vehicles = GetListed().ToList();
            }
            if (vehicles.Count == 0)
            {
                vehicles = DefaultVehicles.Select(GetDeliveryVehicle).Where(info => info != null).ToList();
            }
            return vehicles.Count == 0 ? null : vehicles[randomizer.Int32((uint)vehicles.Count)];
        }

        public static bool HasDeliveryAssets()
        {
            return GetLoaded().Any(IsDeliveryAsset);
        }

        // from the file with the restaurants
        public static IEnumerable<VehicleInfo> GetListed()
        {
            return RestaurantBuildingManager.DeliveryVehicles.Select(GetDeliveryVehicle).Where(info => info != null);
        }

        // Everything that the player can choose
        public static List<VehicleInfo> GetChoices()
        {
            return GetLoaded().Where(info => IsDeliveryAsset(info) || IsUsable(info)).ToList();
        }

        public static bool IsWorkshop(VehicleInfo info)
        {
            return info.m_isCustomContent || info.name.Contains(".");
        }

        // The game gives errors for vehicles and people without an asset, for example after a vehicle was deleted, so remove those of the restaurants.
        // Called on the simulation thread after a city is loaded, before the simulation starts.
        public static void RemoveLostDeliveries()
        {
            var vehicleManager = Singleton<VehicleManager>.instance;
            var vehicles = vehicleManager.m_vehicles.m_buffer;
            int count = 0;
            for (int i = 1; i < vehicles.Length; i++)
            {
                if (vehicles[i].m_flags == 0 || vehicles[i].Info != null || !IsDelivery(ref vehicles[i]))
                {
                    continue;
                }
                ushort vehicleID = (ushort)i;
                RestaurantManager.RemoveDeliveries(vehicles[i].m_sourceBuilding, item => item.deliveryVehicleId == vehicleID);
                vehicleManager.ReleaseVehicle(vehicleID);
                count++;
            }
            var citizenManager = Singleton<CitizenManager>.instance;
            var instances = citizenManager.m_instances.m_buffer;
            for (int i = 1; i < instances.Length; i++)
            {
                if (instances[i].m_flags == CitizenInstance.Flags.None || instances[i].Info != null || !IsDeliveryPerson(instances[i].m_infoIndex))
                {
                    continue;
                }
                uint citizen = instances[i].m_citizen;
                citizenManager.ReleaseCitizenInstance((ushort)i);
                if (citizen != 0)
                {
                    // made for this delivery only
                    citizenManager.ReleaseCitizen(citizen);
                }
                count++;
            }
            if (count > 0)
            {
                LogHelper.Information("Removed " + count + " delivery vehicles and people without an asset");
            }
        }

        // for a missing asset, the game searches in all packages and writes a warning each time
        private static T Find<T>(string name) where T : PrefabInfo
        {
            return PrefabCollection<T>.LoadedExists(name) ? PrefabCollection<T>.FindLoaded(name) : null;
        }

        public static bool IsCity()
        {
            return Singleton<SimulationManager>.instance.m_metaData?.m_updateMode is SimulationManager.UpdateMode.LoadGame
                or SimulationManager.UpdateMode.NewGameFromMap or SimulationManager.UpdateMode.NewGameFromScenario;
        }

        // The Loading Screen Mod takes every name with a dot for a Workshop asset, and would report the copy as missing
        private static string GetCopyName(string name)
        {
            return CopyPrefix + name.Replace('.', ' ');
        }

        private static void RemoveDestroyed<T>(Dictionary<string, T> copies) where T : PrefabInfo
        {
            lock (m_lock)
            {
                foreach (var copy in copies.Where(copy => copy.Value == null || !copy.Value.m_prefabInitialized).ToArray())
                {
                    if (copy.Value != null)
                    {
                        Object.Destroy(copy.Value.gameObject);
                    }
                    copies.Remove(copy.Key);
                }
            }
        }

        private static void Create<T>(Dictionary<string, T> copies, string name, Func<T, T> create) where T : PrefabInfo
        {
            lock (m_lock)
            {
                if (copies.ContainsKey(name))
                {
                    return;
                }
            }
            var original = Find<T>(name);
            if (original == null)
            {
                return;
            }
            T copy = null;
            try
            {
                copy = create(original);
            }
            catch (Exception e)
            {
                LogHelper.Error("could not make a delivery copy of " + name, e);
            }
            if (copy == null)
            {
                return;
            }
            if (!copy.m_prefabInitialized)
            {
                Object.Destroy(copy.gameObject);
                return;
            }
            lock (m_lock)
            {
                copies[name] = copy;
            }
        }

        private static T Copy<T>(T original) where T : PrefabInfo
        {
            var gameObject = Object.Instantiate(original.gameObject);
            gameObject.SetActive(false);
            gameObject.name = GetCopyName(original.name);
            Object.DontDestroyOnLoad(gameObject);
            foreach (var ai in gameObject.GetComponents<PrefabAI>())
            {
                Object.DestroyImmediate(ai);
            }
            return gameObject.GetComponent<T>();
        }

        private static VehicleInfo CreateVehicle(VehicleInfo original)
        {
            if (!IsUsable(original))
            {
                return null;
            }
            var copy = Copy(original);
            copy.gameObject.AddComponent<RestaurantDeliveryVehicleAI>();
            // only the restaurants use it
            copy.m_placementStyle = ItemClass.Placement.Procedural;
            // its own list, because the next step changes it
            copy.m_subMeshes = original.m_subMeshes?.Select(mesh => new VehicleInfo.MeshInfo(mesh)).ToArray();
            copy.m_doors = original.m_doors;
            copy.m_effects = original.m_effects;
            LetRiderGetOff(copy);
            PrefabCollection<VehicleInfo>.InitializePrefabs("Restaurant Delivery", copy, null);
            if (original.m_hasLodData)
            {
                // the game kept the assets of the city before, so it does not prepare the far away models again
                copy.m_lodMeshCombined1 = original.m_lodMeshCombined1;
                copy.m_lodMeshCombined4 = original.m_lodMeshCombined4;
                copy.m_lodMeshCombined8 = original.m_lodMeshCombined8;
                copy.m_lodMeshCombined16 = original.m_lodMeshCombined16;
                copy.m_lodMaterialCombined = original.m_lodMaterialCombined;
                copy.m_lodMeshData = original.m_lodMeshData;
                copy.m_hasLodData = true;
            }
            return copy;
        }

        private static CitizenInfo CreatePerson(CitizenInfo original)
        {
            var copy = Copy(original);
            copy.gameObject.AddComponent<RestaurantDeliveryPersonAI>();
            PrefabCollection<CitizenInfo>.InitializePrefabs("Restaurant Delivery", copy, null);
            return copy;
        }

        // A scooter has one model with a rider and one without, for when it is parked. Use the second one while the delivery person is at the door.
        private static void LetRiderGetOff(VehicleInfo copy)
        {
            var ridden = copy.m_subMeshes?.FirstOrDefault(mesh => mesh.m_subInfo == null && mesh.m_parkedFlagsRequired == VehicleParked.Flags.None);
            var parked = copy.m_subMeshes?.Where(mesh => mesh.m_subInfo != null && mesh.m_parkedFlagsRequired != VehicleParked.Flags.None).ToArray();
            if (ridden == null || parked.Length == 0)
            {
                return;
            }
            ridden.m_vehicleFlagsForbidden |= Vehicle.Flags.Stopped;
            foreach (var mesh in parked)
            {
                mesh.m_parkedFlagsRequired = VehicleParked.Flags.None;
                mesh.m_vehicleFlagsRequired |= Vehicle.Flags.Stopped;
            }
        }

        private static void AddNames()
        {
            KeyValuePair<string, string>[] names;
            lock (m_lock)
            {
                names = m_copies.Where(copy => copy.Value != null)
                    .Select(copy => new KeyValuePair<string, string>("VEHICLE_TITLE", copy.Key))
                    .Concat(m_people.Where(copy => copy.Value != null).Select(copy => new KeyValuePair<string, string>("SERVICEPERSON_TITLE", copy.Key))).ToArray();
            }
            var locale = (Locale)typeof(LocaleManager).GetField("m_Locale", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(SingletonLite<LocaleManager>.instance);
            foreach (var name in names)
            {
                var key = new Locale.Key { m_Identifier = name.Key, m_Key = GetCopyName(name.Value) };
                if (locale != null && !locale.Exists(key))
                {
                    var original = name.Key == "VEHICLE_TITLE" ? Find<VehicleInfo>(name.Value) : null;
                    locale.AddLocalizedString(key, original != null ? original.GetUncheckedLocalizedTitle() : "Delivery person");
                }
            }
        }

        private static IEnumerable<VehicleInfo> GetLoaded()
        {
            int count = PrefabCollection<VehicleInfo>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                var info = PrefabCollection<VehicleInfo>.GetLoaded(i);
                if (info != null && info.m_prefabInitialized && info.m_class != null)
                {
                    yield return info;
                }
            }
        }

        // an asset with the restaurant delivery AI of this mod
        private static bool IsDeliveryAsset(VehicleInfo info)
        {
            return info.m_vehicleAI is RestaurantDeliveryVehicleAI && !info.name.StartsWith(CopyPrefix);
        }

        // cars, vans and scooters
        private static bool IsUsable(VehicleInfo info)
        {
            return info.m_vehicleType == VehicleInfo.VehicleType.Car
                && info.m_vehicleAI is PassengerCarAI or CargoTruckAI
                && (info.m_trailers == null || info.m_trailers.Length == 0)
                && info.m_generatedInfo != null && info.m_generatedInfo.m_size.z <= MaxLength
                // the vans of the unique factories, with the advertisement of a factory
                && (info.m_subMeshes == null || info.m_subMeshes.All(mesh => mesh.m_variationMask == 0));
        }

        // without any vehicle of a kind, the game cannot send one
        private static bool IsLastOfItsKind(VehicleInfo info)
        {
            return !GetLoaded().Any(other => other != info && other.m_placementStyle == ItemClass.Placement.Automatic && other.m_vehicleType == info.m_vehicleType
                && other.m_class.m_service == info.m_class.m_service && other.m_class.m_subService == info.m_class.m_subService && other.m_class.m_level == info.m_class.m_level);
        }

        private static bool IsDelivery(ref Vehicle vehicle)
        {
            string name = PrefabCollection<VehicleInfo>.PrefabName(vehicle.m_infoIndex);
            return name != null && name.StartsWith(CopyPrefix)
                || vehicle.m_transferType == (byte)CustomTransferReason.Reason.MealsDeliveryLow
                || vehicle.m_transferType == (byte)CustomTransferReason.Reason.MealsDeliveryMedium
                || vehicle.m_transferType == (byte)CustomTransferReason.Reason.MealsDeliveryHigh;
        }

        private static bool IsDeliveryPerson(ushort infoIndex)
        {
            string name = PrefabCollection<CitizenInfo>.PrefabName(infoIndex);
            // the second one is the asset of the restaurant pack
            return name != null && (name.StartsWith(CopyPrefix) || name.EndsWith("DeliveryGuy_Data"));
        }
    }
}
