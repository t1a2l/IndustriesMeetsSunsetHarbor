using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.UI;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // Draws an icon above the homes that wait for a restaurant delivery, the same way as the game draws its problem icons.
    // The game draws all of its icons from one picture, so the icons of this mod are drawn after them, with their own picture.
    [HarmonyPatch(typeof(NotificationManager))]
    public static class NotificationManagerPatch
    {
        // how many icons the game's mesh has room for
        private const int IconsPerDraw = 16;

        // the game stops drawing the icon of a single building at this distance
        private const float MaxDistance = 1000f;

        private static readonly List<ushort> m_buildings = [];
        private static readonly List<NotificationManager.BufferedItem> m_icons = [];
        private static readonly Vector4[] m_atlasRegions = new Vector4[IconsPerDraw];
        private static readonly Vector4[] m_positions = new Vector4[IconsPerDraw];
        private static readonly Vector4[] m_params = new Vector4[IconsPerDraw];

        private static Material m_material;

        [HarmonyPrepare]
        public static bool Prepare()
        {
            bool found = AccessTools.Method(typeof(NotificationManager), "EndOverlayImpl") != null
                && AccessTools.Field(typeof(NotificationManager), "m_notificationAlpha") != null;
            if (!found)
            {
                LogHelper.Error("NotificationManagerPatch: the icons of the game were not found, homes that wait for a delivery get no icon");
            }
            return found;
        }

        [HarmonyPatch(typeof(NotificationManager), "EndOverlayImpl")]
        [HarmonyPostfix]
        public static void EndOverlayImpl(NotificationManager __instance, RenderManager.CameraInfo cameraInfo, float ___m_notificationAlpha)
        {
            if (!Mod.inGame || ___m_notificationAlpha < 0.001f || __instance.m_notificationMaterial == null || __instance.m_notificationMesh == null
                || (cameraInfo.m_layerMask & (1 << __instance.m_notificationLayer)) == 0)
            {
                return;
            }
            RestaurantManager.GetBuildingsWaitingForDelivery(m_buildings);
            if (m_buildings.Count == 0)
            {
                return;
            }
            UITextureAtlas atlas = TextureUtils.GetAtlas("DeliveryNotificationAtlas");
            if (atlas == null)
            {
                return;
            }
            m_icons.Clear();
            foreach (ushort buildingID in m_buildings)
            {
                AddIcon(__instance, cameraInfo, buildingID, ___m_notificationAlpha);
            }
            if (m_icons.Count == 0)
            {
                return;
            }
            // the far ones first, so that the near ones are on top
            m_icons.Sort(__instance.m_itemComparer);
            DrawIcons(__instance, cameraInfo, atlas);
        }

        private static void AddIcon(NotificationManager manager, RenderManager.CameraInfo cameraInfo, ushort buildingID, float alpha)
        {
            ref Building building = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID];
            BuildingInfo info = building.Info;
            if ((building.m_flags & (Building.Flags.Created | Building.Flags.Deleted | Building.Flags.Hidden)) != Building.Flags.Created
                || info == null || info.m_buildingAI is not ResidentialBuildingAI)
            {
                return;
            }
            // a problem that the game shows is more important, and would be at the same place
            if (Notification.RemoveProblems(building.m_problems, manager.NotificationsHidden).IsNotNone)
            {
                return;
            }
            building.CalculateMeshPosition(out Vector3 position, out _);
            position.y += info.m_size.y;
            float distanceSqr = Vector3.SqrMagnitude(position - cameraInfo.m_position);
            if (distanceSqr > MaxDistance * MaxDistance || !cameraInfo.Intersect(position, info.m_renderSize))
            {
                return;
            }
            if (manager.FadeAwayNotifications)
            {
                float fade = distanceSqr * 1E-06f;
                alpha *= Mathf.Max(0f, 1f - fade * fade);
            }
            int sprite = building.m_tempImport >= ResidentialBuildingAIPatch.VeryLongWait ? 0 : building.m_tempImport >= ResidentialBuildingAIPatch.LongWait ? 1 : 2;
            // size and speed of the movement are the game's ones, for a normal and for a major problem
            m_icons.Add(new NotificationManager.BufferedItem
            {
                m_position = new Vector4(position.x, position.y, position.z, 1f),
                m_params = sprite == 0 ? new Vector4(0.2f, alpha, 6f, 0f) : new Vector4(0.1f, alpha, 5f, 0f),
                m_distanceSqr = distanceSqr,
                m_regionIndex = sprite
            });
        }

        private static void DrawIcons(NotificationManager manager, RenderManager.CameraInfo cameraInfo, UITextureAtlas atlas)
        {
            if (m_material == null)
            {
                m_material = new Material(manager.m_notificationMaterial)
                {
                    mainTexture = atlas.texture
                };
            }
            for (int start = 0; start < m_icons.Count; start += IconsPerDraw)
            {
                for (int i = 0; i < IconsPerDraw; i++)
                {
                    if (start + i < m_icons.Count)
                    {
                        NotificationManager.BufferedItem icon = m_icons[start + i];
                        Rect region = atlas[AtlasUtils.NotificationSpriteNames[icon.m_regionIndex]].region;
                        m_atlasRegions[i] = new Vector4(region.xMin, region.yMin, region.xMax, region.yMax);
                        m_positions[i] = icon.m_position;
                        m_params[i] = icon.m_params;
                    }
                    else
                    {
                        // the mesh always has all the icons, so the unused ones go behind the camera
                        m_atlasRegions[i] = Vector4.zero;
                        m_positions[i] = cameraInfo.m_forward * -100000f;
                        m_params[i] = Vector4.zero;
                    }
                }
                m_material.SetVectorArray(manager.ID_AtlasRegions, m_atlasRegions);
                m_material.SetVectorArray(manager.ID_Positions, m_positions);
                m_material.SetVectorArray(manager.ID_Params, m_params);
                if (m_material.SetPass(0))
                {
                    Graphics.DrawMeshNow(manager.m_notificationMesh, Matrix4x4.identity);
                }
            }
        }
    }
}
