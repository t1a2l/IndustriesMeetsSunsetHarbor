using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using System;
using System.IO;
using System.Xml.Serialization;

namespace IndustriesMeetsSunsetHarbor.Serializer {

    /// <summary>
    /// Global mod settings.
    /// </summary>
    [XmlRoot("IndustriesMeetsSunsetHarborMod")]
    public class ModSettings {

        // Settings file name.
        [XmlIgnore]
        private static readonly string SettingsFileName = "IndustriesMeetsSunsetHarborMod.xml";

        // User settings directory.
        [XmlIgnore]
        private static readonly string UserSettingsDir = ColossalFramework.IO.DataLocation.localApplicationData;

        // Full userdir settings file name.
        [XmlIgnore]
        private static readonly string SettingsFile = Path.Combine(UserSettingsDir, SettingsFileName);

        [XmlElement("DeliveryChanceSlider")]
        public float DeliveryChance
        {
            get => Mod.DeliveryChance;

            set => Mod.DeliveryChance = value;
        } 

        [XmlElement("VisitChanceSlider")]
        public float VisitChance
        {
            get => Mod.VisitChance;

            set => Mod.VisitChance = value;
        } 

        [XmlElement("ImportCostSlider")]
        public float ImportCost
        {
            get => Mod.ImportCost;

            set => Mod.ImportCost = Math.Max(Mod.MinImportCost, Math.Min(Mod.MaxImportCost, value));
        }

        [XmlElement("ImportSpecialProducts")]
        public bool ImportSpecialProducts
        {
            get => Mod.ImportSpecialProducts;

            set => Mod.ImportSpecialProducts = value;
        }

        [XmlElement("GoodsImportFeeSlider")]
        public float GoodsImportFee
        {
            get => Mod.GoodsImportFee;

            set => Mod.GoodsImportFee = Math.Max(0f, Math.Min(Mod.MaxGoodsImportFee, value));
        }

        // changed in the panel of a restaurant
        [XmlArray("DeliveryVehicles")]
        [XmlArrayItem("Vehicle")]
        public string[] DeliveryVehicles
        {
            get => DeliveryVehicleManager.MarkedVehicles;

            set => DeliveryVehicleManager.MarkedVehicles = value;
        }

        /// <summary>
        /// Load settings from XML file.
        /// </summary>
        internal static void Load()
        {
            try
            {
                // Attempt to read new settings file (in user settings directory).
                string fileName = SettingsFile;
                if (!File.Exists(fileName))
                {
                    // No settings file in user directory; use application directory instead.
                    fileName = SettingsFileName;

                    if (!File.Exists(fileName))
                    {
                        LogHelper.Information("no settings file found");
                        return;
                    }
                }

                // Read settings file.
                using StreamReader reader = new(fileName);
                XmlSerializer xmlSerializer = new(typeof(ModSettings));
                if (xmlSerializer.Deserialize(reader) is not ModSettings settingsFile)
                {
                    LogHelper.Error("couldn't deserialize settings file");
                }

            }
            catch (Exception e)
            {
                LogHelper.Error("exception reading XML settings file", e);
            }
        }


        /// <summary>
        /// Save settings to XML file.
        /// </summary>
        internal static void Save()
        {
            try
            {
                // Pretty straightforward.
                using (StreamWriter writer = new(SettingsFile))
                {
                    XmlSerializer xmlSerializer = new(typeof(ModSettings));
                    xmlSerializer.Serialize(writer, new ModSettings());
                }

                // Cleaning up after ourselves - delete any old config file in the application direcotry.
                if (File.Exists(SettingsFileName))
                {
                    File.Delete(SettingsFileName);
                }
            }
            catch (Exception e)
            {
                LogHelper.Error("exception saving XML settings file", e);
            }
        }
    }
}