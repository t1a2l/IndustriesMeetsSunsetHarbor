using System;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    public static class RestaurantInfo
    {
        // first free slot after the vanilla info modes, the same slot InfoPropertiesPatch adds to m_modeProperties
        public static readonly InfoManager.InfoMode Mode = (InfoManager.InfoMode)Enum.GetNames(typeof(InfoManager.InfoMode)).Length;

        // first free service after the vanilla services
        public const ItemClass.Service Service = (ItemClass.Service)29;
    }
}
