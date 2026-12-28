using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(ResidentialBuildingAI))]
    public static class ResidentialBuildingAIPatch
    {
        // simulation steps that a home waits for a delivery, until it is a long wait and a very long one
        public const int LongWait = 64, VeryLongWait = 128;

        private delegate void GetHomeBehaviourCommonBuildingAIDelegate(CommonBuildingAI __instance, ushort buildingID, ref Building buildingData, ref Citizen.BehaviourData behaviour, ref int aliveCount, ref int totalCount, ref int homeCount, ref int aliveHomeCount, ref int emptyHomeCount);
        private static readonly GetHomeBehaviourCommonBuildingAIDelegate GetHomeBehaviour = AccessTools.MethodDelegate<GetHomeBehaviourCommonBuildingAIDelegate>(typeof(CommonBuildingAI).GetMethod("GetHomeBehaviour", BindingFlags.Instance | BindingFlags.NonPublic), null, false);

        [HarmonyPatch(typeof(ResidentialBuildingAI), "SimulationStepActive")]
        [HarmonyPrefix]
        public static void SimulationStepActive(ResidentialBuildingAI __instance, ushort buildingID, ref Building buildingData, ref Building.Frame frameData)
        {
            Citizen.BehaviourData behaviourData = default;
	    int aliveCount = 0;
	    int totalCount = 0;
	    int homeCount = 0;
	    int aliveHomeCount = 0;
	    int emptyHomeCount = 0;
	    GetHomeBehaviour(__instance, buildingID, ref buildingData, ref behaviourData, ref aliveCount, ref totalCount, ref homeCount, ref aliveHomeCount, ref emptyHomeCount);
            HandleFoodDelivery(__instance, buildingID, ref buildingData, ref behaviourData, totalCount);
        }

        // The happiness of the home is lowered right where the game calculates it, so the home and the averages of the district and the city all get it.
        // It is not a problem of the building, as that would also stop it from leveling up.
        [HarmonyPatch(typeof(ResidentialBuildingAI), "SimulationStepActive")]
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> SimulationStepActiveTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getHappiness = AccessTools.Method(typeof(Citizen), nameof(Citizen.GetHappiness), [typeof(int), typeof(int)]);
            bool found = false;
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (getHappiness != null && instruction.Calls(getHappiness))
                {
                    found = true;
                    yield return new CodeInstruction(OpCodes.Ldarg_2);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ResidentialBuildingAIPatch), nameof(LowerHappiness)));
                }
            }
            if (!found)
            {
                LogHelper.Error("ResidentialBuildingAIPatch: the happiness of homes was not found, a long wait for a delivery does not lower it");
            }
        }

        // as much as a normal and a major problem lower it in the game
        public static int LowerHappiness(int happiness, ref Building buildingData)
        {
            if (buildingData.m_tempImport >= VeryLongWait)
            {
                return happiness - (happiness >> 1);
            }
            return buildingData.m_tempImport >= LongWait ? happiness - (happiness >> 2) : happiness;
        }

        private static void HandleFoodDelivery(ResidentialBuildingAI __instance, ushort buildingID, ref Building buildingData, ref Citizen.BehaviourData behaviour, int citizenCount)
        {
            // the icon above the home is drawn by NotificationManagerPatch, saved cities can still have the game's one
            buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.NoGoods);
            var waiting_delivery = RestaurantManager.IsBuildingWaitingForDelivery(buildingID);
            if(waiting_delivery)
            {
                // how long the home waits, for the icon and the happiness
                buildingData.m_tempImport = (byte)Mathf.Min(255, buildingData.m_tempImport + 1);
            }
            else
            {
                buildingData.m_tempImport = 0;
            }
        }
    }
}
