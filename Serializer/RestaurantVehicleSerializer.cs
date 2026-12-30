using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.Serializer
{
    public class RestaurantVehicleSerializer
    {
        private const ushort iRESTAURANT_VEHICLE_DATA_VERSION = 1;

        public static void SaveData(FastList<byte> Data)
        {
            // Write out metadata
            StorageData.WriteUInt16(iRESTAURANT_VEHICLE_DATA_VERSION, Data);

            var restaurants = RestaurantVehicleManager.GetAll();
            StorageData.WriteInt32(restaurants.Length, Data);
            foreach (var kvp in restaurants)
            {
                StorageData.WriteUInt16(kvp.Key, Data);
                StorageData.WriteInt32(kvp.Value.Length, Data);
                foreach (var name in kvp.Value)
                {
                    StorageData.WriteString(name, Data);
                }
            }
        }

        public static void LoadData(int iGlobalVersion, byte[] Data, ref int iIndex)
        {
            if (Data != null && Data.Length > iIndex)
            {
                int iRestaurantVehicleVersion = StorageData.ReadUInt16(Data, ref iIndex);
                LogHelper.Information("Global: " + iGlobalVersion + " RestaurantVehicleVersion: " + iRestaurantVehicleVersion + " DataLength: " + Data.Length + " Index: " + iIndex);

                if (iRestaurantVehicleVersion <= iRESTAURANT_VEHICLE_DATA_VERSION)
                {
                    int iCount = StorageData.ReadInt32(Data, ref iIndex);
                    for (int i = 0; i < iCount; i++)
                    {
                        ushort buildingId = StorageData.ReadUInt16(Data, ref iIndex);
                        var names = new string[StorageData.ReadInt32(Data, ref iIndex)];
                        for (int j = 0; j < names.Length; j++)
                        {
                            names[j] = StorageData.ReadString(Data, ref iIndex);
                        }
                        RestaurantVehicleManager.Set(buildingId, names);
                    }
                }
            }
        }
    }
}
