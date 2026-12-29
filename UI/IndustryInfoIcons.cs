using System;
using System.Collections.Generic;
using System.Linq;
using ColossalFramework.Globalization;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;
using UnityEngine;
using Reason = TransferManagerCore.CustomTransferReason.Reason;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>
    /// Adds the materials of the mod to the production chains in the "Industry Areas" info view.
    /// Only materials that a building in this city can really make are shown.
    /// </summary>
    public static class IndustryInfoIcons
    {
        private const int RowsPerColumn = 4;
        private const float IconStep = 34f;

        private static readonly ItemClass.SubService[] Tabs =
        [
            ItemClass.SubService.PlayerIndustryForestry, ItemClass.SubService.PlayerIndustryFarming, ItemClass.SubService.PlayerIndustryOre, ItemClass.SubService.PlayerIndustryOil
        ];

        // Most products need materials of several industries. Each one is shown once, at the industry that it belongs to most.
        // Canned fish and fishmeal belong to fishing, which has no tab.
        private static readonly Dictionary<Reason, ItemClass.SubService> Products = new()
        {
            { Reason.Furnitures, ItemClass.SubService.PlayerIndustryForestry },
            { Reason.Toys, ItemClass.SubService.PlayerIndustryForestry },
            { Reason.PrintedProducts, ItemClass.SubService.PlayerIndustryForestry },
            { Reason.TissuePaper, ItemClass.SubService.PlayerIndustryForestry },
            { Reason.HouseParts, ItemClass.SubService.PlayerIndustryForestry },
            { Reason.FoodProducts, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.BeverageProducts, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.BakedGoods, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.Cloths, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.Footwear, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.ElectronicProducts, ItemClass.SubService.PlayerIndustryOre },
            { Reason.IndustrialSteel, ItemClass.SubService.PlayerIndustryOre },
            { Reason.Cars, ItemClass.SubService.PlayerIndustryOre },
            { Reason.ElectricCars, ItemClass.SubService.PlayerIndustryOre },
            { Reason.Ship, ItemClass.SubService.PlayerIndustryOre },
            { Reason.PetroleumProducts, ItemClass.SubService.PlayerIndustryOil },
            { Reason.Tupperware, ItemClass.SubService.PlayerIndustryOil }
        };

        // half-finished materials that may come from a factory outside the industry areas
        private static readonly Dictionary<Reason, ItemClass.SubService> Intermediates = new()
        {
            { Reason.ProcessedVegetableOil, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.LiquidConcentrates, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.Leather, ItemClass.SubService.PlayerIndustryFarming },
            { Reason.ChemicalProducts, ItemClass.SubService.PlayerIndustryOil }
        };

        // four kinds of animals would fill the column, so they share one icon
        private static readonly Reason[] Animals = [Reason.Cows, Reason.HighlandCows, Reason.Sheep, Reason.Pigs];

        private static Reason[] m_shownAnimals = [];

        private static Layout m_layout;

        private class Column
        {
            public UIComponent m_panel;
            public UISprite[] m_gameSprites;
            public Vector3[] m_gamePositions;
            public readonly List<UISprite> m_extraSprites = [];
        }

        private class Layout
        {
            public IndustryInfoViewPanel m_panel;
            public Column[] m_columns;
            public UIComponent[] m_arrowColumns;
            public UISprite[][] m_arrows;
            public float[][] m_arrowWidths;
            public UILabel[] m_labels;
            public float[] m_labelScales;
            public float[] m_labelHeights;
            public float[] m_labelTops;
            public float m_columnWidth;
            public float m_arrowColumnWidth;
            public float m_arrowLess;
        }

        public static void Refresh(IndustryInfoViewPanel panel)
        {
            if (m_layout == null || m_layout.m_panel != panel)
            {
                m_layout = MakeLayout(panel);
            }
            var tabstrip = panel.Find<UITabstrip>("Tabstrip");
            if (m_layout == null || tabstrip == null || tabstrip.selectedIndex < 0 || tabstrip.selectedIndex >= Tabs.Length)
            {
                return;
            }
            Collect(Tabs[tabstrip.selectedIndex], out var raw, out var processed, out var products, out bool hasLuxury);

            // the game has just set its own icons, the others come after them
            var extra = new[] { raw, processed, products };
            for (int i = 0; i < extra.Length; i++)
            {
                var shown = m_layout.m_columns[i].m_gameSprites.Select(s => s.spriteName).ToArray();
                extra[i] = extra[i].Where(r => !shown.Contains(AtlasUtils.GetSpriteName(r))).ToList();
            }
            // the diamond makes place for the real products, unless there is a factory that still makes luxury goods
            m_layout.m_columns[2].m_gameSprites[0].isVisible = hasLuxury || products.Count == 0;

            int added = m_layout.m_columns.Select((c, i) => GetGridColumns(GetIconCount(c, extra[i])) - 1).Sum();
            SetArrowWidth(added * IconStep / m_layout.m_arrowColumns.Length);
            for (int i = 0; i < extra.Length; i++)
            {
                Fill(m_layout.m_columns[i], extra[i]);
            }
        }

        private static Layout MakeLayout(IndustryInfoViewPanel panel)
        {
            var raw = panel.Find<UISprite>("RawResource");
            var refined1 = panel.Find<UISprite>("RefinedResource1");
            var refined2 = panel.Find<UISprite>("RefinedResource2");
            var luxury = panel.Find<UISprite>("LuxuryGoods");
            var chain = panel.Find<UIPanel>("ProductionChainPanel");
            if (raw == null || refined1 == null || refined2 == null || luxury == null || chain == null)
            {
                return null;
            }
            var arrowColumns = chain.components.Where(c => c.name.StartsWith("ArrowColumn")).ToArray();
            var arrows = arrowColumns.Select(c => c.components.OfType<UISprite>().Where(s => s.name.StartsWith("Arrow")).ToArray()).ToArray();
            var labels = arrowColumns.SelectMany(c => c.components.OfType<UILabel>()).ToArray();
            return new Layout
            {
                m_panel = panel,
                m_columns = new[] { new[] { raw }, new[] { refined1, refined2 }, new[] { luxury } }.Select(sprites => new Column
                {
                    m_panel = sprites[0].parent,
                    m_gameSprites = sprites,
                    m_gamePositions = sprites.Select(s => s.relativePosition).ToArray()
                }).ToArray(),
                m_arrowColumns = arrowColumns,
                m_arrows = arrows,
                m_arrowWidths = arrows.Select(a => a.Select(s => s.width).ToArray()).ToArray(),
                m_labels = labels,
                m_labelScales = labels.Select(l => l.textScale).ToArray(),
                m_labelHeights = labels.Select(l => l.height).ToArray(),
                m_labelTops = labels.Select(l => l.relativePosition.y).ToArray(),
                m_columnWidth = raw.parent.width,
                m_arrowColumnWidth = arrowColumns[0].width
            };
        }

        private static void Collect(ItemClass.SubService tab, out List<Reason> raw, out List<Reason> processed, out List<Reason> products, out bool hasLuxury)
        {
            var rawSet = new HashSet<Reason>();
            var processedSet = new HashSet<Reason>();
            var productSet = new HashSet<Reason>();
            hasLuxury = false;
            for (uint i = 0; i < PrefabCollection<BuildingInfo>.LoadedCount(); i++)
            {
                var info = PrefabCollection<BuildingInfo>.GetLoaded(i);
                if (info == null || info.m_class == null)
                {
                    continue;
                }
                if (info.m_buildingAI is ExtractingFacilityAI extractor)
                {
                    if (info.m_class.m_subService == tab)
                    {
                        rawSet.Add((Reason)extractor.m_outputResource);
                    }
                    continue;
                }
                var outputs = info.m_buildingAI switch
                {
                    ExtendedProcessingFacilityAI factory => new[] { factory.m_outputResource1, factory.m_outputResource2, factory.m_lineOutputResource },
                    ProcessingFacilityAI factory => [(Reason)factory.m_outputResource],
                    _ => []
                };
                foreach (var output in outputs)
                {
                    if (output == (Reason)TransferManager.TransferReason.LuxuryProducts)
                    {
                        hasLuxury = true;
                    }
                    else if (Products.TryGetValue(output, out var industry))
                    {
                        if (industry == tab)
                        {
                            productSet.Add(output);
                        }
                    }
                    else if (Intermediates.TryGetValue(output, out industry) ? industry == tab : info.m_class.m_subService == tab)
                    {
                        processedSet.Add(output);
                    }
                }
            }
            raw = Sort(rawSet);
            m_shownAnimals = Animals.Where(processedSet.Contains).ToArray();
            processed = Sort(processedSet);
            products = Sort(productSet);
        }

        private static List<Reason> Sort(HashSet<Reason> reasons)
        {
            // the first animal stands for all of them
            var hidden = Animals.Where(reasons.Contains).Skip(1).ToArray();
            return reasons.Where(r => r != Reason.None && !hidden.Contains(r) && !string.IsNullOrEmpty(AtlasUtils.GetSpriteName(r))).OrderBy(r => (int)r).ToList();
        }

        private static int GetIconCount(Column column, List<Reason> extra)
        {
            return column.m_gameSprites.Count(s => s.isVisibleSelf) + extra.Count;
        }

        private static int GetGridColumns(int icons)
        {
            return Mathf.Max(1, (icons + RowsPerColumn - 1) / RowsPerColumn);
        }

        // the resource columns get wider, so the arrows between them get shorter: the panel keeps its size
        private static void SetArrowWidth(float less)
        {
            if (less == m_layout.m_arrowLess)
            {
                return;
            }
            m_layout.m_arrowLess = less;
            for (int i = 0; i < m_layout.m_arrowColumns.Length; i++)
            {
                m_layout.m_arrowColumns[i].width = m_layout.m_arrowColumnWidth - less;
                for (int j = 0; j < m_layout.m_arrows[i].Length; j++)
                {
                    m_layout.m_arrows[i][j].width = m_layout.m_arrowWidths[i][j] - less;
                }
            }
            for (int i = 0; i < m_layout.m_labels.Length; i++)
            {
                // a label that was too narrow for a moment gets a second line and moves down, so the place is set again
                var label = m_layout.m_labels[i];
                label.textScale = m_layout.m_labelScales[i] * (1f - less / m_layout.m_arrowColumnWidth) * (less > 0f ? 0.98f : 1f);
                label.size = new Vector2(m_layout.m_arrowColumnWidth - less, m_layout.m_labelHeights[i]);
                label.relativePosition = new Vector3(0f, m_layout.m_labelTops[i]);
            }
        }

        private static void Fill(Column column, List<Reason> extra)
        {
            while (column.m_extraSprites.Count < extra.Count)
            {
                var sprite = UnityEngine.Object.Instantiate(column.m_gameSprites[0].gameObject, column.m_panel.transform, false).GetComponent<UISprite>();
                sprite.name = "ExtraResource" + column.m_extraSprites.Count;
                sprite.anchor = UIAnchorStyle.None;
                column.m_extraSprites.Add(sprite);
            }
            for (int i = 0; i < column.m_extraSprites.Count; i++)
            {
                var sprite = column.m_extraSprites[i];
                sprite.isVisible = i < extra.Count;
                if (sprite.isVisible)
                {
                    bool isGameResource = extra[i] < Reason.MealsDeliveryLow;
                    sprite.atlas = isGameResource ? column.m_gameSprites[0].atlas : AtlasUtils.GetResourceAtlas(extra[i]);
                    sprite.spriteName = AtlasUtils.GetSpriteName(extra[i]);
                    sprite.tooltip = GetTooltip(extra[i]);
                }
            }

            var icons = column.m_gameSprites.Where(s => s.isVisibleSelf).Concat(column.m_extraSprites.Take(extra.Count)).ToArray();
            int gridColumns = GetGridColumns(icons.Length);
            float width = m_layout.m_columnWidth + (gridColumns - 1) * IconStep;
            if (column.m_panel.width != width)
            {
                column.m_panel.width = width;
            }
            if (extra.Count == 0)
            {
                for (int i = 0; i < column.m_gameSprites.Length; i++)
                {
                    if (column.m_gameSprites[i].relativePosition != column.m_gamePositions[i])
                    {
                        column.m_gameSprites[i].relativePosition = column.m_gamePositions[i];
                    }
                }
                return;
            }
            float size = column.m_gameSprites[0].width;
            float middle = m_layout.m_columns[0].m_gamePositions[0].y + size / 2f;
            int rows = (icons.Length + gridColumns - 1) / gridColumns;
            for (int i = 0; i < icons.Length; i++)
            {
                int row = i / gridColumns;
                int inRow = Mathf.Min(gridColumns, icons.Length - row * gridColumns);
                icons[i].relativePosition = new Vector3(
                    column.m_panel.width / 2f + (i % gridColumns - (inRow - 1) / 2f) * IconStep - size / 2f,
                    middle + (row - (rows - 1) / 2f) * IconStep - size / 2f);
            }
        }

        private static string GetTooltip(Reason reason)
        {
            if (reason < Reason.MealsDeliveryLow)
            {
                return WarehouseWorldInfoPanel.GenerateResourceDescription((TransferManager.TransferReason)reason);
            }
            string name = m_shownAnimals.Contains(reason)
                ? string.Join(", ", m_shownAnimals.Select(GetName).ToArray())
                : GetName(reason);
            return name + Environment.NewLine + Environment.NewLine + Locale.Get("RESOURCEDESCRIPTION", ((TransferManager.TransferReason)reason).ToString());
        }

        private static string GetName(Reason reason)
        {
            return UILabelUtils.GetReadableName(UILabelUtils.GetResourceName(reason));
        }
    }
}
