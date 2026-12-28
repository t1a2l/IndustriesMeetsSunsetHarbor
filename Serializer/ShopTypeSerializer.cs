using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.Serializer
{
    public class ShopTypeSerializer
    {
        private const ushort iSHOP_TYPE_DATA_VERSION = 1;

        public static void SaveData(FastList<byte> Data)
        {
            // Write out metadata
            StorageData.WriteUInt16(iSHOP_TYPE_DATA_VERSION, Data);

            var shopTypes = ShopTypeManager.GetChanged();
            StorageData.WriteInt32(shopTypes.Length, Data);
            foreach (var kvp in shopTypes)
            {
                StorageData.WriteUInt16(kvp.Key, Data);
                StorageData.WriteByte((byte)kvp.Value, Data);
            }
        }

        public static void LoadData(int iGlobalVersion, byte[] Data, ref int iIndex)
        {
            if (Data != null && Data.Length > iIndex)
            {
                int iShopTypeVersion = StorageData.ReadUInt16(Data, ref iIndex);
                LogHelper.Information("Global: " + iGlobalVersion + " ShopTypeVersion: " + iShopTypeVersion + " DataLength: " + Data.Length + " Index: " + iIndex);

                if (iShopTypeVersion <= iSHOP_TYPE_DATA_VERSION)
                {
                    int iCount = StorageData.ReadInt32(Data, ref iIndex);
                    for (int i = 0; i < iCount; i++)
                    {
                        ushort buildingId = StorageData.ReadUInt16(Data, ref iIndex);
                        byte shopType = StorageData.ReadByte(Data, ref iIndex);
                        if (shopType < ShopTypeManager.Names.Length)
                        {
                            ShopTypeManager.SetShopType(buildingId, (ShopTypeManager.ShopType)shopType);
                        }
                    }
                }
            }
        }
    }
}
