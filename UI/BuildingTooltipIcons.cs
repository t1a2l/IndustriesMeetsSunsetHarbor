using System.Collections.Generic;
using System.Linq;
using ColossalFramework.DataBinding;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>
    /// The materials in the big tooltip of the build menu. The game has four places for inputs and one for the output,
    /// and it only knows its own icons: a harbor that catches Anchovy asks for "resourceIcon153", which doesn't exist.
    /// </summary>
    public static class BuildingTooltipIcons
    {
        private const char Separator = ','; // the game splits the text at & and |
        private const string GamePrefix = "resourceIcon";
        private const string StorageSuffix = "Storage";

        private static readonly Dictionary<BindPropertyByKey, Row[]> m_tooltips = [];

        /// <summary>One group of icons that share the space of the game's own icons.</summary>
        private class Row
        {
            public string[] m_keys;
            public UIComponent[] m_boxes;   // what is shown or hidden, may be the sprite itself
            public UISprite[] m_sprites;
            public UITextureAtlas m_gameAtlas;
            public readonly List<UIComponent> m_extraBoxes = [];
            public Vector3[] m_positions;
            public Vector2 m_boxSize;
            public Vector2 m_spriteSize;
            public Vector3 m_spritePosition;
            public bool m_shrunk;
        }

        /// <summary>Makes the same fields as the game's own factories. The last place holds everything that doesn't fit.</summary>
        public static string Format(CustomTransferReason.Reason[] inputs, CustomTransferReason.Reason[] outputs)
        {
            var names = inputs.Select(r => AtlasUtils.GetSpriteName(r)).ToArray();
            string Input(int i) => i < 3 ? names.ElementAtOrDefault(i) ?? string.Empty : string.Join(Separator.ToString(), names.Skip(3).ToArray());
            return TooltipHelper.Append(
                TooltipHelper.Format("arrowVisible", "true", "input1Visible", (names.Length > 0).ToString(), "input2Visible", (names.Length > 1).ToString(),
                    "input3Visible", (names.Length > 2).ToString(), "input4Visible", (names.Length > 3).ToString(), "outputVisible", "true"),
                TooltipHelper.Format("input1", Input(0), "input2", Input(1), "input3", Input(2), "input4", Input(3),
                    "output", string.Join(Separator.ToString(), outputs.Select(r => AtlasUtils.GetSpriteName(r)).ToArray())));
        }

        public static void Refresh(BindPropertyByKey tooltip, string text)
        {
            if (tooltip.FindBinding("input1") == null || string.IsNullOrEmpty(text))
            {
                return;
            }
            if (!m_tooltips.TryGetValue(tooltip, out var rows))
            {
                // the tooltips of an earlier city are gone
                foreach (var old in m_tooltips.Keys.Where(k => k == null).ToArray())
                {
                    m_tooltips.Remove(old);
                }
                rows = new[] { MakeRow(tooltip, "input1", "input2", "input3", "input4"), MakeRow(tooltip, "output") }.Where(r => r != null).ToArray();
                m_tooltips.Add(tooltip, rows);
            }
            var values = new Dictionary<string, string>();
            foreach (string entry in text.Split(BindPropertyByKey.entrySeparator))
            {
                string[] pair = entry.Split(BindPropertyByKey.keyValueSeparator);
                if (pair.Length > 1)
                {
                    values[pair[0]] = pair[1];
                }
            }
            foreach (var row in rows)
            {
                if (row.m_keys.All(values.ContainsKey))
                {
                    Fill(row, row.m_keys.Select(k => values[k]).ToArray());
                }
            }
        }

        private static Row MakeRow(BindPropertyByKey tooltip, params string[] keys)
        {
            var sprites = keys.Select(k => tooltip.FindBinding(k)?.target.component as UISprite).ToArray();
            var boxes = keys.Select(k => tooltip.FindBinding(k + "Visible")?.target.component as UIComponent).ToArray();
            if (sprites.Any(s => s == null) || boxes.Any(b => b == null))
            {
                LogHelper.Information("The tooltip " + tooltip.name + " is built differently, no own icons there: " + string.Join(", ", keys.SelectMany(k => new[] { k, k + "Visible" })
                    .Select(k => k + " " + (tooltip.FindBinding(k)?.target.component?.GetType().Name ?? "missing")).ToArray()));
                return null;
            }
            return new Row
            {
                m_keys = keys,
                m_sprites = sprites,
                m_boxes = boxes,
                m_gameAtlas = sprites[0].atlas,
                m_positions = boxes.Select(b => b.relativePosition).ToArray(),
                m_boxSize = boxes[0].size,
                m_spriteSize = sprites[0].size,
                m_spritePosition = sprites[0].relativePosition
            };
        }

        private static void Fill(Row row, string[] names)
        {
            int last = names.Length - 1;
            string[] lastNames = names[last].Split(Separator);
            for (int i = 0; i < last; i++)
            {
                SetIcon(row, row.m_sprites[i], names[i]);
            }
            SetIcon(row, row.m_sprites[last], lastNames[0]);

            int extra = lastNames.Length - 1;
            while (row.m_extraBoxes.Count < extra)
            {
                var box = Object.Instantiate(row.m_boxes[last].gameObject, row.m_boxes[last].transform.parent, false).GetComponent<UIComponent>();
                box.name = "ExtraResource" + row.m_extraBoxes.Count;
                row.m_extraBoxes.Add(box);
            }
            for (int i = 0; i < row.m_extraBoxes.Count; i++)
            {
                row.m_extraBoxes[i].isVisible = i < extra;
                if (i < extra)
                {
                    SetIcon(row, GetSprite(row, row.m_extraBoxes[i]), lastNames[i + 1]);
                }
            }

            if (extra > 0 || row.m_shrunk)
            {
                SetLayout(row, extra);
            }
        }

        // all icons get smaller, so that they fit in the space of the game's own ones
        private static void SetLayout(Row row, int extra)
        {
            const float gap = 2f;
            int count = row.m_boxes.Length + extra;
            row.m_shrunk = extra > 0;
            bool automatic = row.m_boxes[0].parent is UIPanel { autoLayout: true };
            float left = row.m_positions[0].x;
            float width = automatic ? row.m_boxes.Length * row.m_boxSize.x : row.m_positions.Last().x + row.m_boxSize.x - left;
            float scale = extra > 0 ? Mathf.Min(1f, (width - (count - 1) * gap) / count / row.m_boxSize.x) : 1f;
            var boxes = row.m_boxes.Concat(row.m_extraBoxes.Take(extra)).ToArray();
            for (int i = 0; i < boxes.Length; i++)
            {
                var sprite = i < row.m_sprites.Length ? row.m_sprites[i] : GetSprite(row, boxes[i]);
                boxes[i].size = row.m_boxSize * scale;
                if (sprite != boxes[i])
                {
                    sprite.size = row.m_spriteSize * scale;
                    sprite.relativePosition = row.m_spritePosition * scale;
                }
                if (automatic)
                {
                    if (i >= row.m_boxes.Length)
                    {
                        boxes[i].zOrder = row.m_boxes.Last().zOrder + 1 + i - row.m_boxes.Length;
                    }
                }
                else
                {
                    boxes[i].relativePosition = extra == 0 ? row.m_positions[i]
                        : new Vector3(left + i * (row.m_boxSize.x * scale + gap), row.m_positions[0].y + row.m_boxSize.y * (1f - scale) / 2f);
                }
            }
        }

        private static UISprite GetSprite(Row row, UIComponent box)
        {
            return row.m_sprites[0] == row.m_boxes[0] ? (UISprite)box : box.Find<UISprite>(row.m_sprites.Last().name);
        }

        private static void SetIcon(Row row, UISprite sprite, string name)
        {
            sprite.atlas = row.m_gameAtlas;
            if (string.IsNullOrEmpty(name) || row.m_gameAtlas[name] == null)
            {
                string ownName = GetOwnName(name);
                var ownAtlas = TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                if (!string.IsNullOrEmpty(ownName) && ownAtlas != null && ownAtlas[ownName] != null)
                {
                    sprite.atlas = ownAtlas;
                    name = ownName;
                }
            }
            sprite.spriteName = name;
        }

        // the game writes the number of a material that it doesn't know: "resourceIcon153", or "resourceIcon153Storage" for a warehouse
        private static string GetOwnName(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith(GamePrefix))
            {
                return name;
            }
            string id = name.Substring(GamePrefix.Length);
            if (id.EndsWith(StorageSuffix))
            {
                id = id.Substring(0, id.Length - StorageSuffix.Length);
            }
            return int.TryParse(id, out int reason) && reason >= (int)CustomTransferReason.Reason.MealsDeliveryLow ? AtlasUtils.GetSpriteName((CustomTransferReason.Reason)reason) : name;
        }
    }
}
