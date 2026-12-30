using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Globalization;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Serializer;
using IndustriesMeetsSunsetHarbor.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>
    /// Makes restaurants that the player can place, out of the Workshop buildings in the restaurant file. The restaurant is a building of its own:
    /// the original can already stand in the city as a normal shop, and that shop stays what it is.
    /// </summary>
    public static class RestaurantBuildingManager
    {
        // saved cities find a restaurant by its name, so do not change these
        private const string CopyPrefix = "Restaurant ";

        private const string PartPrefix = "Restaurant Part ";

        private const int MaxVisitors = 500;

        private const int MaxWorkers = 200;

        private class Copy
        {
            public BuildingInfo Info;

            public string Title;

            public string Description;
        }

        // the simulation asks for these while the main thread loads the city
        private static readonly object m_lock = new();

        // by the name of the original
        private static readonly Dictionary<string, Copy> m_copies = [];

        // originals that do not grow anymore and are not in the build menu
        private static readonly HashSet<BuildingInfo> m_stopped = [];

        // the ones of m_stopped that came from the build menu
        private static readonly HashSet<BuildingInfo> m_hidden = [];

        private static string[] m_deliveryVehicles = [];

        // Vehicles for restaurants without a choice of their own, as they are written in the file
        public static string[] DeliveryVehicles => m_deliveryVehicles;

        public static void CreateRestaurants()
        {
            CreateRestaurants(RestaurantFile.FileName);
        }

        // Called while a city loads, when all assets are there and before the city looks for its buildings
        public static void CreateRestaurants(string fileName)
        {
            var file = GetFile(fileName);
            lock (m_lock)
            {
                RemoveDestroyed();
                foreach (var info in m_hidden.Where(info => info != null))
                {
                    info.m_placementStyle = ItemClass.Placement.Manual;
                }
                m_hidden.Clear();
                m_stopped.Clear();
                foreach (var copy in m_copies.Values)
                {
                    // only the ones that are still in the file come back
                    copy.Info.m_placementStyle = ItemClass.Placement.Procedural;
                }
                var used = new HashSet<string>();
                foreach (var line in file.Restaurants)
                {
                    try
                    {
                        Create(line, used);
                    }
                    catch (Exception e)
                    {
                        LogHelper.Error("could not make a restaurant of " + line.Name, e);
                    }
                }
                m_deliveryVehicles = file.DeliveryVehicles.Select(vehicle => FindName<VehicleInfo>(vehicle.Name)).Where(name => name != null).Distinct().ToArray();
            }
            LocaleManager.eventLocaleChanged -= AddTexts;
            LocaleManager.eventLocaleChanged += AddTexts;
            AddTexts();
        }

        // Takes the originals out of a list of buildings that can grow
        public static void RemoveStopped(BuildingInfo[] infos)
        {
            lock (m_lock)
            {
                if (m_stopped.Count == 0)
                {
                    return;
                }
                for (int i = 0; i < infos.Length; i++)
                {
                    if (infos[i] is not null && m_stopped.Contains(infos[i]))
                    {
                        // the game skips empty places
                        infos[i] = null;
                    }
                }
            }
        }

        private static RestaurantFile GetFile(string fileName)
        {
            try
            {
                if (File.Exists(fileName))
                {
                    return RestaurantFile.Load(fileName);
                }
                var file = RestaurantFile.CreateDefault();
                file.Save(fileName);
                return file;
            }
            catch (Exception e)
            {
                // not saved, so nothing that the player wrote is lost
                LogHelper.Error("the file with the restaurants can not be used, only the restaurants of the mod itself are there: " + fileName, e);
                return RestaurantFile.CreateDefault();
            }
        }

        private static void Create(RestaurantFile.Restaurant line, HashSet<string> used)
        {
            var type = RestaurantTypes.Find(line.Type);
            if (type == null)
            {
                LogHelper.Warning("restaurant " + line.Name + ": there is no type " + line.Type + ", use one of " + string.Join(", ", RestaurantTypes.Names));
                return;
            }
            string name = FindName<BuildingInfo>(line.Name);
            if (name == null)
            {
                LogHelper.Information("restaurant " + line.Name + ": the building is not there, or it is switched off");
                return;
            }
            var original = PrefabCollection<BuildingInfo>.FindLoaded(name);
            if (original == null || !original.m_prefabInitialized || original.m_buildingAI == null || original.m_buildingAI is RestaurantAI)
            {
                // a restaurant asset does not need this
                return;
            }
            if (!used.Add(name))
            {
                LogHelper.Warning("restaurant " + line.Name + " is in the file more than once, only the first line is used");
                return;
            }
            if (!m_copies.TryGetValue(name, out var copy))
            {
                var info = CreateCopy(original, type, line);
                if (info == null)
                {
                    return;
                }
                copy = m_copies[name] = new Copy { Info = info };
            }
            // again for a copy of the city before, the player can have changed the line
            SetValues((RestaurantAI)copy.Info.m_buildingAI, type, line);
            copy.Info.m_placementStyle = ItemClass.Placement.Manual;
            copy.Title = string.IsNullOrEmpty(line.Title) ? null : line.Title;
            copy.Description = string.IsNullOrEmpty(line.Description) ? GetDescription((RestaurantAI)copy.Info.m_buildingAI) : line.Description;

            m_stopped.Add(original);
            if (original.m_placementStyle == ItemClass.Placement.Manual)
            {
                m_hidden.Add(original);
                original.m_placementStyle = ItemClass.Placement.Procedural;
            }
        }

        private static BuildingInfo CreateCopy(BuildingInfo original, RestaurantType type, RestaurantFile.Restaurant line)
        {
            var copy = Instantiate(original, CopyPrefix);
            var ai = copy.gameObject.AddComponent<RestaurantAI>();
            SetValues(ai, type, line);
            copy.m_placementStyle = ItemClass.Placement.Manual;
            copy.m_availableIn |= ItemClass.Availability.Game;
            copy.m_autoRemove = false;
            // the same tab as the restaurants that are assets
            typeof(PrefabInfo).GetField("m_UICategory", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(copy, PrefabInfo.kDefaultCategory);
            SetThumbnail(copy);
            // a saved city with the old building gets this one, but only when nothing else has that name
            string replaces = line.Replaces?.Trim();
            if (string.IsNullOrEmpty(replaces) || PrefabCollection<BuildingInfo>.LoadedExists(replaces))
            {
                replaces = null;
            }
            return Initialize(copy, original, replaces) ? copy : null;
        }

        private static BuildingInfo Instantiate(BuildingInfo original, string prefix)
        {
            var gameObject = Object.Instantiate(original.gameObject);
            gameObject.SetActive(false);
            // The Loading Screen Mod takes every name with a dot for a Workshop asset, and would report the copy as missing
            gameObject.name = prefix + original.name.Replace('.', ' ');
            Object.DontDestroyOnLoad(gameObject);
            foreach (var ai in gameObject.GetComponents<PrefabAI>())
            {
                Object.DestroyImmediate(ai);
            }
            var copy = gameObject.GetComponent<BuildingInfo>();
            var source = ItemClassCollection.FindClass("Monument Facility");
            copy.m_class = RestaurantInfo.GetItemClass(source != null ? source : original.m_class);
            // its own lists, as the game changes them for each building
            copy.m_props = original.m_props?.Select(prop => new BuildingInfo.Prop(prop)).ToArray();
            copy.m_subMeshes = original.m_subMeshes?.Select(mesh => new BuildingInfo.MeshInfo(mesh)).ToArray();
            copy.m_subBuildings = original.m_subBuildings?.Select(part => new BuildingInfo.SubInfo(part)).ToArray();
            foreach (var part in copy.m_subBuildings ?? [])
            {
                if (part.m_buildingInfo != null && part.m_buildingInfo.GetComponent<PrefabAI>() is PrivateBuildingAI)
                {
                    part.m_buildingInfo = GetPart(part.m_buildingInfo);
                }
            }
            return copy;
        }

        // A part that can grow by itself would still be a shop with customers, and disappear without a zone. So the restaurant gets only its look.
        private static BuildingInfo GetPart(BuildingInfo original)
        {
            string name = PartPrefix + original.name.Replace('.', ' ');
            if (PrefabCollection<BuildingInfo>.LoadedExists(name))
            {
                return PrefabCollection<BuildingInfo>.FindLoaded(name);
            }
            var part = Instantiate(original, PartPrefix);
            part.gameObject.AddComponent<DummyBuildingAI>();
            part.m_placementStyle = ItemClass.Placement.Procedural;
            if (!Initialize(part, original, null))
            {
                throw new InvalidOperationException("a part of the building can not be used: " + original.name);
            }
            return part;
        }

        private static bool Initialize(BuildingInfo copy, BuildingInfo original, string replaces)
        {
            copy.m_isCustomContent = original.m_isCustomContent;
            PrefabCollection<BuildingInfo>.InitializePrefabs("Restaurant", copy, replaces);
            if (!copy.m_prefabInitialized)
            {
                Object.Destroy(copy.gameObject);
                return false;
            }
            // the game did this for all other buildings already: it finds the doors, the parking places and the props
            copy.CheckReferences();
            if (original.m_hasLodData)
            {
                // the game kept the assets of the city before, so it does not prepare the far away models again
                copy.m_lodMeshCombined1 = original.m_lodMeshCombined1;
                copy.m_lodMeshCombined4 = original.m_lodMeshCombined4;
                copy.m_lodMeshCombined8 = original.m_lodMeshCombined8;
                copy.m_lodMaterialCombined = original.m_lodMaterialCombined;
                copy.m_lodMeshData = original.m_lodMeshData;
                copy.m_lodMeshBase = original.m_lodMeshBase;
                copy.m_collapsedInfo = original.m_collapsedInfo;
                copy.m_collapsedRotations = original.m_collapsedRotations;
                copy.m_hasLodData = true;
            }
            return true;
        }

        private static void SetThumbnail(BuildingInfo copy)
        {
            if (copy.m_Atlas != null && !string.IsNullOrEmpty(copy.m_Thumbnail) && copy.m_Atlas[copy.m_Thumbnail] != null)
            {
                return;
            }
            // this one has no picture of its own
            var atlas = copy.name.EndsWith("Italian Restaurant 3x2_Data") ? TextureUtils.GetAtlas("RestaurantThumbnailAtlas") : null;
            copy.m_Atlas = atlas;
            copy.m_Thumbnail = atlas != null ? "ItalianRestaurant" : null;
        }

        private static void SetValues(RestaurantAI ai, RestaurantType type, RestaurantFile.Restaurant line)
        {
            type.Apply(ai);
            RestaurantType.SetValues(ai,
                GetNumbers(line, "workers", line.Workers, type.Workers, MaxWorkers),
                GetNumbers(line, "visitors", line.Visitors, type.Visitors, MaxVisitors),
                GetNumbers(line, "deliveries", line.Deliveries, [type.Deliveries], 50)[0],
                GetNumbers(line, "cost", line.Cost, [type.Cost], 10000000)[0],
                GetNumbers(line, "upkeep", line.Upkeep, [type.Upkeep], 100000)[0]);
        }

        private static int[] GetNumbers(RestaurantFile.Restaurant line, string attribute, string text, int[] normal, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
            {
                return normal;
            }
            var parts = text.Split(',');
            var numbers = new int[normal.Length];
            for (int i = 0; i < numbers.Length; i++)
            {
                if (parts.Length != numbers.Length || !int.TryParse(parts[i].Trim(), out numbers[i]) || numbers[i] < 0)
                {
                    LogHelper.Warning("restaurant " + line.Name + ": " + attribute + "=\"" + text + "\" needs " + numbers.Length + " whole number(s), the normal value of the type is used");
                    return normal;
                }
                numbers[i] = Math.Min(numbers[i], max);
            }
            return numbers;
        }

        // The full name of an asset. The player can leave out the Workshop number, "_Data" and capital letters. Null when it is not there.
        private static string FindName<T>(string text) where T : PrefabInfo
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            if (PrefabCollection<T>.LoadedExists(text))
            {
                return text;
            }
            if (text.All(char.IsDigit))
            {
                return FindNumber<T>(text);
            }
            string found = null;
            int count = PrefabCollection<T>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                var info = PrefabCollection<T>.GetLoaded(i);
                // only assets, and not the restaurants that this class made
                if (info == null || !info.name.Contains("."))
                {
                    continue;
                }
                string name = info.name.Substring(info.name.IndexOf('.') + 1);
                if (IsSame(info.name, text) || IsSame(name, text))
                {
                    // the restaurant pack has buildings with the same name, those are restaurants already
                    if (info is BuildingInfo building && building.m_buildingAI is RestaurantAI)
                    {
                        continue;
                    }
                    found ??= info.name;
                }
            }
            return found;
        }

        // The Workshop number alone is enough when there is only one building or vehicle in that Workshop item
        private static string FindNumber<T>(string number) where T : PrefabInfo
        {
            var names = new List<string>();
            var parts = new HashSet<string>();
            int count = PrefabCollection<T>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                var info = PrefabCollection<T>.GetLoaded(i);
                if (info == null || !info.name.StartsWith(number + "."))
                {
                    continue;
                }
                names.Add(info.name);
                if (info is BuildingInfo building && building.m_subBuildings != null)
                {
                    parts.UnionWith(building.m_subBuildings.Where(sub => sub?.m_buildingInfo != null).Select(sub => sub.m_buildingInfo.name));
                }
                if (info is VehicleInfo vehicle && vehicle.m_trailers != null)
                {
                    parts.UnionWith(vehicle.m_trailers.Where(trailer => trailer.m_info != null && trailer.m_info != vehicle).Select(trailer => trailer.m_info.name));
                }
            }
            names.RemoveAll(parts.Contains);
            if (names.Count > 1)
            {
                LogHelper.Warning("restaurant list: the Workshop item " + number + " has more than one, write one of these names in the file: " + string.Join(", ", names.ToArray()));
            }
            return names.Count == 1 ? names[0] : null;
        }

        private static bool IsSame(string name, string text)
        {
            return string.Equals(name, text, StringComparison.OrdinalIgnoreCase) || string.Equals(name, text + "_Data", StringComparison.OrdinalIgnoreCase);
        }

        private static void RemoveDestroyed()
        {
            foreach (var copy in m_copies.Where(copy => copy.Value.Info == null || !copy.Value.Info.m_prefabInitialized).ToArray())
            {
                if (copy.Value.Info != null)
                {
                    Object.Destroy(copy.Value.Info.gameObject);
                }
                m_copies.Remove(copy.Key);
            }
        }

        private static string GetDescription(RestaurantAI ai)
        {
            var meals = ai.m_mealNames.Where(meal => !string.IsNullOrEmpty(meal)).ToArray();
            return "A restaurant that also delivers. On the menu: " + string.Join(", ", meals) + ".";
        }

        private static void AddTexts()
        {
            KeyValuePair<string, Copy>[] copies;
            lock (m_lock)
            {
                copies = m_copies.Where(copy => copy.Value.Info != null).ToArray();
            }
            var locale = (Locale)typeof(LocaleManager).GetField("m_Locale", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(SingletonLite<LocaleManager>.instance);
            if (locale == null)
            {
                return;
            }
            foreach (var copy in copies)
            {
                string title = copy.Value.Title;
                if (title == null && PrefabCollection<BuildingInfo>.LoadedExists(copy.Key))
                {
                    title = PrefabCollection<BuildingInfo>.FindLoaded(copy.Key).GetUncheckedLocalizedTitle();
                }
                SetText(locale, "BUILDING_TITLE", copy.Value.Info.name, title ?? copy.Key);
                SetText(locale, "BUILDING_DESC", copy.Value.Info.name, copy.Value.Description);
                SetText(locale, "BUILDING_SHORT_DESC", copy.Value.Info.name, copy.Value.Description);
            }
        }

        private static void SetText(Locale locale, string identifier, string name, string text)
        {
            var key = new Locale.Key { m_Identifier = identifier, m_Key = name };
            var texts = (Dictionary<Locale.Key, string>)typeof(Locale).GetField("m_LocalizedStrings", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(locale);
            texts[key] = text;
        }
    }
}
