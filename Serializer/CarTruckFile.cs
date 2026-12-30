using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace IndustriesMeetsSunsetHarbor.Serializer
{
    /// <summary>
    /// How many cars each truck carries. It is next to the other settings, an update of the mod does not touch it.
    /// </summary>
    [XmlRoot("CarTrucks")]
    public class CarTruckFile
    {
        public static readonly string FileName = Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "IndustriesMeetsSunsetHarborCarTrucks.xml");

        public class Truck
        {
            [XmlAttribute("name")]
            public string Name;

            [XmlAttribute("cars")]
            public int Cars;

            // what the cargo capacity of the truck itself gives, when cars is another number the player has changed it
            [XmlAttribute("calculated")]
            public int Calculated;
        }

        // the first thing in the file, so that people know what to do
        [XmlElement("Help", Order = 0)]
        public string Help = HelpText;

        [XmlElement("Truck", Order = 1)]
        public List<Truck> Trucks = [];

        private const string HelpText = "Change cars to the number of cars that you see on the truck, from 1 to 24, and load the city again. " +
            "calculated is only for information: it comes from the Cargo Capacity of the truck, and it is used as long as cars is the same number.";

        // an exception when the file is broken
        public static CarTruckFile Load(string fileName)
        {
            if (!File.Exists(fileName))
            {
                return new CarTruckFile();
            }
            using StreamReader reader = new(fileName);
            var file = (CarTruckFile)new XmlSerializer(typeof(CarTruckFile)).Deserialize(reader);
            file.Help = HelpText;
            return file;
        }

        public void Save(string fileName)
        {
            // first the whole text, so that an error does not leave half a file
            using StringWriter text = new();
            new XmlSerializer(typeof(CarTruckFile)).Serialize(text, this);
            File.WriteAllText(fileName, text.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\""));
        }
    }
}
