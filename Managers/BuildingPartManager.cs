using ColossalFramework;
using IndustriesMeetsSunsetHarbor.AI;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>
    /// Some factories and fish farms are made of several buildings, and some of those parts are decoration buildings. The game marks every
    /// decoration building as a part of the map, which the mouse ignores, so only the main building could be clicked.
    /// Without the mark a click on a part selects the main building. The game sets the mark again each time it loads a city.
    /// </summary>
    public static class BuildingPartManager
    {
        // Runs in the simulation thread
        public static void MakeAllSelectable()
        {
            uint size = Singleton<BuildingManager>.instance.m_buildings.m_size;
            for (uint i = 1; i < size; i++)
            {
                MakeSelectable((ushort)i);
            }
        }

        public static void MakeSelectable(ushort buildingID)
        {
            Building[] buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            ref Building part = ref buildings[buildingID];
            // the game leads a click to the main building only from a part that is untouchable
            const Building.Flags markedPart = Building.Flags.Created | Building.Flags.Original | Building.Flags.Untouchable;
            if ((part.m_flags & (markedPart | Building.Flags.Deleted)) != markedPart || part.m_parentBuilding == 0
                || part.Info == null || part.Info.m_buildingAI is not DecorationBuildingAI)
            {
                return;
            }
            BuildingInfo mainInfo = buildings[Building.FindParentBuilding(buildingID)].Info;
            if (mainInfo != null && mainInfo.m_buildingAI is ExtendedProcessingFacilityAI or FishFarmAI)
            {
                part.m_flags &= ~Building.Flags.Original;
            }
        }
    }
}
