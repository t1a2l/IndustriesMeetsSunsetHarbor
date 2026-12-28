using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    public static class RestaurantInfo
    {
        // first free slot after the vanilla info modes, the same slot InfoPropertiesPatch adds to m_modeProperties
        public static readonly InfoManager.InfoMode Mode = (InfoManager.InfoMode)Enum.GetNames(typeof(InfoManager.InfoMode)).Length;

        // first free service after the vanilla services
        public const ItemClass.Service Service = (ItemClass.Service)29;

        private static readonly Dictionary<string, ItemClass> m_itemClasses = [];

        // The game shares one ItemClass between all prefabs of a class, so a restaurant prefab gets a copy and the vanilla class stays as it is.
        // The copy keeps the vanilla name, because that name is what an asset is saved with.
        public static ItemClass GetItemClass(ItemClass source)
        {
            if (source.m_service == Service)
            {
                return source;
            }
            if (!m_itemClasses.TryGetValue(source.name, out ItemClass itemClass) || itemClass == null)
            {
                itemClass = Object.Instantiate(source);
                itemClass.name = source.name;
                itemClass.m_service = Service;
                itemClass.m_subService = ItemClass.SubService.None;
                itemClass.m_level = ItemClass.Level.Level3;
                m_itemClasses[source.name] = itemClass;
            }
            return itemClass;
        }
    }
}
