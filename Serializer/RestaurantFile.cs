using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.Serializer
{
    /// <summary>
    /// The Workshop buildings that become restaurants. It is next to the other settings, and only written when it does not exist yet.
    /// </summary>
    [XmlRoot("Restaurants")]
    public class RestaurantFile
    {
        public static readonly string FileName = Path.Combine(ColossalFramework.IO.DataLocation.localApplicationData, "IndustriesMeetsSunsetHarborRestaurants.xml");

        // Everything is text, so that a wrong number in one line does not break the others
        public class Restaurant
        {
            [XmlAttribute("name")]
            public string Name;

            [XmlAttribute("type")]
            public string Type;

            [XmlAttribute("title")]
            public string Title;

            [XmlAttribute("description")]
            public string Description;

            [XmlAttribute("workers")]
            public string Workers;

            [XmlAttribute("visitors")]
            public string Visitors;

            [XmlAttribute("deliveries")]
            public string Deliveries;

            [XmlAttribute("cost")]
            public string Cost;

            [XmlAttribute("upkeep")]
            public string Upkeep;

            [XmlAttribute("replaces")]
            public string Replaces;
        }

        public class DeliveryVehicle
        {
            [XmlAttribute("name")]
            public string Name;
        }

        // the first thing in the file, so that people know what to do
        [XmlElement("Help", Order = 0)]
        public string[] Help = [];

        [XmlElement("Restaurant", Order = 1)]
        public List<Restaurant> Restaurants = [];

        [XmlElement("DeliveryVehicle", Order = 2)]
        public List<DeliveryVehicle> DeliveryVehicles = [];

        public static RestaurantFile CreateDefault()
        {
            var file = new RestaurantFile
            {
                Help =
                [
                    "Each Restaurant line makes a restaurant that you can place, from a building that you are subscribed to. Load the city again after a change.",
                    "name: the number at the end of the Workshop link of the building. When there are more buildings behind that link, the game's log file shows the names to choose from.",
                    "type: what the restaurant cooks. One of " + string.Join(", ", RestaurantTypes.Names) + ".",
                    "The rest can be left out, then the type decides. title and description: the texts in the game. workers: uneducated, educated, well educated, highly educated. " +
                    "visitors: low, medium and high wealth. deliveries: how many delivery vehicles at the same time. cost: the price to build it. upkeep: the cost for each week.",
                    "replaces: a building that this restaurant takes the place of in a saved city, when that building is not there anymore.",
                    "Restaurants that you placed are missing in the city while their line or their building is missing.",
                    "DeliveryVehicle: used by restaurants without delivery vehicles of their own choice."
                ]
            };
            file.Add("1824589088.Chinese Restaurant_Data", "Chinese", "Chinese Fish Restaurant", "3006338518.Chinese Fish Restaurant_Data");
            file.Add("2892170265.Frank's Fish Market - Unique_Data", "FriedFish", "Frank's Fish Sticks Restaurant", "3006338518.Frank's Fish Sticks Restaurant_Data");
            file.Add("410697732.Italian Restaurant 3x2_Data", "Italian", "Italian Meat Restaurant", "3006338518.Italian Meat Restaurant_Data");
            file.Add("2477281494.Longhorn Steakhouse_Data", "Steakhouse", "Longhorn Steakhouse", "3006338518.Longhorn Steakhouse_Data");
            file.Add("511531222.Restaurant Seeblick_Data", "Seafood", "Sea View Restaurant", "3006338518.Sea View Restaurant_Data");
            foreach (var name in new[] { "650629793.Shady Delivery Wagon_Data", "652823073.Small delivery van_Data", "649955825.Pizza Wagon_Data" })
            {
                file.DeliveryVehicles.Add(new DeliveryVehicle { Name = name });
            }
            return file;
        }

        private void Add(string name, string type, string title, string replaces)
        {
            var values = RestaurantTypes.Find(type);
            Restaurants.Add(new Restaurant
            {
                Name = name,
                Type = type,
                Title = title,
                Workers = Join(values.Workers),
                Visitors = Join(values.Visitors),
                Deliveries = values.Deliveries.ToString(),
                Cost = values.Cost.ToString(),
                Upkeep = values.Upkeep.ToString(),
                Replaces = replaces
            });
        }

        private static string Join(int[] values) => string.Join(",", values.Select(value => value.ToString()).ToArray());

        // an exception when the file is broken
        public static RestaurantFile Load(string fileName)
        {
            using StreamReader reader = new(fileName);
            return (RestaurantFile)new XmlSerializer(typeof(RestaurantFile)).Deserialize(reader);
        }

        public void Save(string fileName)
        {
            // first the whole text, so that an error does not leave half a file
            using StringWriter text = new();
            new XmlSerializer(typeof(RestaurantFile)).Serialize(text, this);
            File.WriteAllText(fileName, text.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\""));
        }
    }
}
