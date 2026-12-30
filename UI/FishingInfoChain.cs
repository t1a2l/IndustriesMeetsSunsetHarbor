using System;
using System.Collections.Generic;
using System.Linq;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using UnityEngine;
using Reason = TransferManagerCore.CustomTransferReason.Reason;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>
    /// Adds the production chain of fishing below the legend of the "Fishing" info view, in the look of the "Industry Areas" info view.
    /// Only materials and buyers of buildings that are in this city's build menu are shown.
    /// </summary>
    public static class FishingInfoChain
    {
        private const float Height = 168f;
        private const float IconSize = 28f;
        private const float IconStep = 32f;
        private const float Middle = 82f;
        private const int NamesInTooltip = 4;

        private static readonly Reason[] Catch =
        [
            Reason.Fish, Reason.Anchovy, Reason.Salmon, Reason.Shellfish, Reason.Tuna, Reason.Trout, Reason.Mussels, Reason.Algae, Reason.Seaweed
        ];

        private static UIPanel m_chain;

        // what one building asset takes and makes
        private class Building
        {
            public string m_name;
            public Reason[] m_inputs;
            public Reason[] m_outputs;
            public bool m_makesElectricity;
            public string m_buyer; // the kind of place, for buildings where the materials end up
        }

        public static void Refresh(FishingInfoViewPanel panel)
        {
            var root = panel.component as UIPanel;
            if (root == null)
            {
                return;
            }
            if (m_chain != null)
            {
                // the buildings stay the same while a city is loaded, and a new city has a new panel
                if (m_chain.parent == root)
                {
                    return;
                }
                m_chain = null;
            }

            var buildings = GetBuildings();
            var caught = Catch.Where(r => buildings.Any(b => b.m_outputs.Contains(r))).ToList();
            if (!caught.Any(r => r >= Reason.MealsDeliveryLow))
            {
                return; // nothing of the mod, the panel stays as the game made it
            }
            var factories = buildings.Where(b => b.m_buyer == null && b.m_inputs.Any(caught.Contains)).ToList();
            var products = factories.SelectMany(b => b.m_outputs).Where(r => !Catch.Contains(r) && HasIcon(r)).Distinct().OrderBy(r => (int)r).ToList();
            var electricity = factories.Where(b => b.m_makesElectricity).ToList();
            var ends = GetEnds(buildings, caught, products);

            m_chain = root.AddUIComponent<UIPanel>();
            m_chain.name = "FishingChain";
            m_chain.size = new Vector2(root.width, Height);
            var back = m_chain.AddUIComponent<UIPanel>();
            back.name = "Back";
            back.atlas = UITextures.InGameAtlas;
            back.backgroundSprite = "GenericPanelLight";
            back.color = new Color32(56, 56, 56, 255);
            back.size = new Vector2(root.width - 16f, Height - 8f);
            back.relativePosition = new Vector3(8f, 0f);

            // caught fish > arrow > products > arrow > buyers
            int catchColumns = caught.Count > 4 ? 3 : 1;
            int productCount = products.Count + (electricity.Count > 0 ? 1 : 0);
            int productColumns = productCount > 6 ? 3 : productCount > 3 ? 2 : 1;
            float catchWidth = catchColumns * IconStep + 6f;
            float productWidth = productCount > 0 ? productColumns * IconStep + 6f : 0f;
            const float endWidth = 88f;
            float arrowWidth = (back.width - catchWidth - productWidth - endWidth) / 2f;
            float productX = catchWidth + arrowWidth;
            float endX = back.width - endWidth;

            AddColumn(back, 0f, catchWidth);
            for (int i = 0; i < caught.Count; i++)
            {
                AddIcon(back, AtlasUtils.GetResourceAtlas(caught[i]), AtlasUtils.GetSpriteName(caught[i]), GetTooltip(caught[i], buildings), catchWidth / 2f, i, caught.Count, catchColumns);
            }
            if (productCount > 0)
            {
                AddColumn(back, productX, productWidth);
                for (int i = 0; i < products.Count; i++)
                {
                    AddIcon(back, AtlasUtils.GetResourceAtlas(products[i]), AtlasUtils.GetSpriteName(products[i]), GetTooltip(products[i], buildings), productX + productWidth / 2f, i, productCount, productColumns);
                }
                if (electricity.Count > 0)
                {
                    AddIcon(back, UITextures.InGameAtlas, "InfoIconElectricity", GetElectricityTooltip(electricity), productX + productWidth / 2f, products.Count, productCount, productColumns);
                }
                AddArrow(back, catchWidth, Middle, arrowWidth, new Color32(221, 196, 0, 255));
                if (ends.Any(e => e.Value.Any(products.Contains)))
                {
                    AddArrow(back, productX + productWidth, Middle, arrowWidth, new Color32(0, 209, 255, 255));
                }
            }
            if (ends.Any(e => e.Value.Any(caught.Contains)))
            {
                // what is sold as it was caught passes above the products
                AddArrow(back, catchWidth, productCount > 0 ? 20f : Middle, endX - catchWidth, new Color32(140, 255, 61, 255));
            }
            for (int i = 0; i < ends.Count; i++)
            {
                var label = AddLabel(back, ends[i].Key, endX, Middle + (i - (ends.Count - 1) / 2f) * 28f - 13f, endWidth - 4f, 26f);
                label.tooltip = ends[i].Key + Environment.NewLine + Environment.NewLine + "Takes: " + string.Join(", ", ends[i].Value.Select(GetName).ToArray());
            }
            AddLabel(back, "Catch", 0f, 137f, catchWidth, 18f);
            if (productCount > 0)
            {
                AddLabel(back, "Products", productX - 20f, 137f, productWidth + 40f, 18f);
            }
            AddLabel(back, "Used by", endX, 137f, endWidth - 4f, 18f);
        }

        private static List<Building> GetBuildings()
        {
            var buildings = new List<Building>();
            for (uint i = 0; i < PrefabCollection<BuildingInfo>.LoadedCount(); i++)
            {
                var info = PrefabCollection<BuildingInfo>.GetLoaded(i);
                // the parts of a building don't work on their own
                if (info == null || info.m_buildingAI == null || info.name.Contains("Sub"))
                {
                    continue;
                }
                var building = GetBuilding(info.m_buildingAI);
                if (building == null)
                {
                    continue;
                }
                building.m_inputs = building.m_inputs.Where(r => r != Reason.None).Distinct().ToArray();
                building.m_outputs = building.m_outputs.Where(r => r != Reason.None).Distinct().ToArray();
                building.m_name = info.GetUncheckedLocalizedTitle();
                buildings.Add(building);
            }
            return buildings;
        }

        private static Building GetBuilding(BuildingAI buildingAI)
        {
            switch (buildingAI)
            {
                case FishingHarborAI harbor:
                    return new Building { m_inputs = [], m_outputs = [(Reason)harbor.m_outputResource] };
                case FishFarmAI farm:
                    return new Building { m_inputs = [], m_outputs = [(Reason)farm.m_outputResource] };
                case AquacultureFarmAI dock:
                    return new Building { m_inputs = [], m_outputs = [dock.m_outputResource] };
                case ExtendedProcessingFacilityAI factory:
                    return new Building
                    {
                        m_inputs = new[] { factory.m_inputResource1, factory.m_inputResource2, factory.m_inputResource3, factory.m_inputResource4,
                            factory.m_inputResource5, factory.m_inputResource6, factory.m_inputResource7, factory.m_inputResource8 }
                            .Where(slot => slot != null).SelectMany(slot => slot).Concat([factory.m_lineInputResource]).ToArray(),
                        m_outputs = [factory.m_outputResource1, factory.m_outputResource2, factory.m_lineOutputResource]
                    };
                case ProcessingFacilityAI factory:
                    var building = new Building
                    {
                        m_inputs = [(Reason)factory.m_inputResource1, (Reason)factory.m_inputResource2, (Reason)factory.m_inputResource3, (Reason)factory.m_inputResource4],
                        m_outputs = [(Reason)factory.m_outputResource]
                    };
                    // the hatchery turns fishmeal into fish again
                    building.m_buyer = Catch.Contains((Reason)factory.m_outputResource) ? "Hatcheries" : null;
                    if (HatcheryManager.IsHatchery(factory.m_info))
                    {
                        building.m_outputs = [.. HatcheryManager.Products.Select(product => (Reason)product)];
                    }
                    return building;
                case PowerPlantAI powerPlant:
                    return new Building { m_inputs = [(Reason)powerPlant.m_resourceType], m_outputs = [], m_makesElectricity = true };
                case ResourceMarketAI market:
                    return new Building { m_inputs = market.m_incomingResources, m_outputs = [], m_buyer = "Markets" };
                case MarketAI market:
                    return new Building { m_inputs = [(Reason)market.m_incomingResource], m_outputs = [], m_buyer = "Markets" };
                case RestaurantAI restaurant:
                    return new Building
                    {
                        m_inputs = [restaurant.m_inputResource1, restaurant.m_inputResource2, restaurant.m_inputResource3, restaurant.m_inputResource4,
                            restaurant.m_inputResource5, restaurant.m_inputResource6, restaurant.m_inputResource7, restaurant.m_inputResource8],
                        m_outputs = [],
                        m_buyer = "Restaurants"
                    };
                default:
                    return null;
            }
        }

        // the kinds of places that take the materials, each with what it takes
        private static List<KeyValuePair<string, List<Reason>>> GetEnds(List<Building> buildings, List<Reason> caught, List<Reason> products)
        {
            var materials = caught.Concat(products).ToArray();
            var ends = buildings.Where(b => b.m_buyer != null).GroupBy(b => b.m_buyer)
                .Select(g => new KeyValuePair<string, List<Reason>>(g.Key, materials.Where(r => g.Any(b => b.m_inputs.Contains(r))).ToList())).ToList();
            ends.Add(new KeyValuePair<string, List<Reason>>("Shops", products.Where(IsSoldInShops).ToList()));
            return ends.Where(e => e.Value.Count > 0).OrderBy(e => e.Key).ToList();
        }

        private static bool IsSoldInShops(Reason reason)
        {
            // the fish factory of the game makes goods
            return reason == (Reason)TransferManager.TransferReason.Goods || ShopTypeManager.GetProducts(ShopTypeManager.ShopType.General).Contains(reason);
        }

        // the game's own name of goods is the one of the commercial zones
        private static string GetName(Reason reason)
        {
            return reason == (Reason)TransferManager.TransferReason.Goods ? "Goods" : IndustryInfoIcons.GetName(reason);
        }

        private static bool HasIcon(Reason reason)
        {
            var atlas = AtlasUtils.GetResourceAtlas(reason);
            string name = AtlasUtils.GetSpriteName(reason);
            return atlas != null && !string.IsNullOrEmpty(name) && atlas[name] != null;
        }

        private static string GetTooltip(Reason reason, List<Building> buildings)
        {
            string text = IndustryInfoIcons.GetTooltip(reason);
            text += GetNames("Made by: ", buildings.Where(b => b.m_outputs.Contains(reason)).Select(b => b.m_name));
            var users = buildings.Where(b => b.m_inputs.Contains(reason)).OrderBy(b => b.m_buyer != null).Select(b => b.m_buyer ?? b.m_name);
            return text + GetNames("Used by: ", IsSoldInShops(reason) ? users.Concat(["Shops"]) : users);
        }

        private static string GetElectricityTooltip(List<Building> powerPlants)
        {
            var fuel = powerPlants.SelectMany(b => b.m_inputs).Where(Catch.Contains).Distinct().Select(GetName).ToArray();
            return "Electricity" + Environment.NewLine + GetNames("Made by: ", powerPlants.Select(b => b.m_name)) + GetNames("Made from: ", fuel);
        }

        private static string GetNames(string title, IEnumerable<string> names)
        {
            var all = names.Distinct().ToArray();
            if (all.Length == 0)
            {
                return string.Empty;
            }
            string text = string.Join(", ", all.Take(NamesInTooltip).ToArray());
            return Environment.NewLine + title + text + (all.Length > NamesInTooltip ? " and " + (all.Length - NamesInTooltip) + " more" : string.Empty);
        }

        private static void AddColumn(UIPanel parent, float x, float width)
        {
            var column = parent.AddUIComponent<UIPanel>();
            column.name = "ResourceColumn";
            column.atlas = UITextures.InGameAtlas;
            column.backgroundSprite = "ResourceChainBack";
            column.color = new Color32(75, 75, 75, 255);
            column.size = new Vector2(width, parent.height);
            column.relativePosition = new Vector3(x, 0f);
            column.SendToBack();
        }

        private static void AddIcon(UIPanel parent, UITextureAtlas atlas, string spriteName, string tooltip, float center, int index, int count, int columns)
        {
            int rows = (count + columns - 1) / columns;
            int row = index / columns;
            int inRow = Mathf.Min(columns, count - row * columns);
            var sprite = parent.AddUIComponent<UISprite>();
            sprite.name = "Resource" + spriteName;
            sprite.atlas = atlas;
            sprite.spriteName = spriteName;
            sprite.size = new Vector2(IconSize, IconSize);
            sprite.relativePosition = new Vector3(center + (index % columns - (inRow - 1) / 2f) * IconStep - IconSize / 2f, Middle + (row - (rows - 1) / 2f) * IconStep - IconSize / 2f);
            sprite.tooltip = tooltip;
        }

        private static void AddArrow(UIPanel parent, float x, float y, float width, Color32 color)
        {
            var arrow = parent.AddUIComponent<UISprite>();
            arrow.name = "Arrow";
            arrow.atlas = UITextures.InGameAtlas;
            arrow.spriteName = "RightResourceArrow";
            arrow.color = color;
            arrow.size = new Vector2(width - 8f, 24f);
            arrow.relativePosition = new Vector3(x + 4f, y - 12f);
        }

        private static UILabel AddLabel(UIPanel parent, string text, float x, float y, float width, float height)
        {
            var label = parent.AddUIComponent<UILabel>();
            label.autoSize = false;
            label.size = new Vector2(width, height);
            label.textAlignment = UIHorizontalAlignment.Center;
            label.verticalAlignment = UIVerticalAlignment.Middle;
            label.relativePosition = new Vector3(x, y);
            UILabelUtils.SetFittedText(label, text, 0.75f, width, height);
            return label;
        }
    }
}
