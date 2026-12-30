using System;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.Serializer
{
    public class HatcherySerializer
    {
        private const ushort iHATCHERY_DATA_VERSION = 1;

        public static void SaveData(FastList<byte> Data)
        {
            // Write out metadata
            StorageData.WriteUInt16(iHATCHERY_DATA_VERSION, Data);

            var products = HatcheryManager.GetChosenProducts();
            StorageData.WriteInt32(products.Length, Data);
            foreach (var kvp in products)
            {
                StorageData.WriteUInt16(kvp.Key, Data);
                StorageData.WriteByte((byte)kvp.Value, Data);
            }
        }

        public static void LoadData(int iGlobalVersion, byte[] Data, ref int iIndex)
        {
            if (Data != null && Data.Length > iIndex)
            {
                int iHatcheryVersion = StorageData.ReadUInt16(Data, ref iIndex);
                LogHelper.Information("Global: " + iGlobalVersion + " HatcheryVersion: " + iHatcheryVersion + " DataLength: " + Data.Length + " Index: " + iIndex);

                if (iHatcheryVersion <= iHATCHERY_DATA_VERSION)
                {
                    int iCount = StorageData.ReadInt32(Data, ref iIndex);
                    for (int i = 0; i < iCount; i++)
                    {
                        ushort buildingId = StorageData.ReadUInt16(Data, ref iIndex);
                        var product = (TransferManager.TransferReason)StorageData.ReadByte(Data, ref iIndex);
                        if (Array.IndexOf(HatcheryManager.Products, product) != -1)
                        {
                            HatcheryManager.SetChosenProduct(buildingId, product);
                        }
                    }
                }
            }
        }
    }
}
