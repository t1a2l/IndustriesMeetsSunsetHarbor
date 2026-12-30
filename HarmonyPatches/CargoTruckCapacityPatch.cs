using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // A truck with cars uses the number of cars that is set for it. Everywhere that the game reads "m_cargoCapacity"
    // it now calls "CarTruckManager.GetCapacity(this, ref data)", for all other materials that is the same number.
    [HarmonyPatch]
    public static class CargoTruckCapacityPatch
    {
        private static readonly string[] s_methods = ["GetBufferStatus", "GetSize", "SetSource", "SetTarget", "ArriveAtTarget"];

        public static IEnumerable<MethodBase> TargetMethods()
        {
            // the vehicle is the second argument in all of them
            return AccessTools.GetDeclaredMethods(typeof(CargoTruckAI)).Where(method => s_methods.Contains(method.Name) &&
                method.GetParameters().Length > 1 && method.GetParameters()[1].ParameterType == typeof(Vehicle).MakeByRefType()).Cast<MethodBase>();
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var capacity = AccessTools.Field(typeof(CargoTruckAI), nameof(CargoTruckAI.m_cargoCapacity));
            bool found = false;
            foreach (var instruction in instructions)
            {
                if (instruction.LoadsField(capacity))
                {
                    found = true;
                    yield return new CodeInstruction(OpCodes.Ldarg_2) { labels = instruction.labels, blocks = instruction.blocks };
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CarTruckManager), nameof(CarTruckManager.GetCapacity)));
                }
                else
                {
                    yield return instruction;
                }
            }
            if (!found)
            {
                LogHelper.Error("cars per truck: no cargo capacity in " + original.Name + ", it stays as it is");
            }
        }
    }
}
