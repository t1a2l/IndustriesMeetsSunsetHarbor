using System;
using System.Runtime.CompilerServices;
using TransferManagerCore;
using TransferManagerCore.CustomManager;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    /// <summary>
    /// The one place that decides how the amount of a material is written: tons, barrels, heads or cars.
    /// It is only for the texts, the buildings and trucks always work with the plain amount.
    /// </summary>
    public static class ResourceUnits
    {
        public enum Unit
        {
            Tons,
            Barrels,
            Heads,
            Cars
        }

        // The car carrier of the game has a load of 8000 and shows 3 cars. This can not be divided, so there is no
        // rounded number of units per car, everything is calculated from these two numbers.
        private const int CarrierLoad = 8000;
        private const int CarrierCars = 3;

        // The load of a vehicle can not be more than 65535
        public const int MaxCarsPerTruck = 24;

        private static readonly CustomTransferReason.Reason[] s_counted =
        [
            CustomTransferReason.Reason.Cars,
            CustomTransferReason.Reason.ElectricCars,
            CustomTransferReason.Reason.Cows,
            CustomTransferReason.Reason.HighlandCows,
            CustomTransferReason.Reason.Sheep,
            CustomTransferReason.Reason.Pigs
        ];

        public static Unit GetUnit(CustomTransferReason.Reason material)
        {
            return material switch
            {
                CustomTransferReason.Reason.Cars or CustomTransferReason.Reason.ElectricCars => Unit.Cars,
                CustomTransferReason.Reason.Cows or CustomTransferReason.Reason.HighlandCows or CustomTransferReason.Reason.Sheep or CustomTransferReason.Reason.Pigs => Unit.Heads,
                CustomTransferReason.Reason.Oil or CustomTransferReason.Reason.Petroleum or CustomTransferReason.Reason.Petrol => Unit.Barrels,
                _ => Unit.Tons
            };
        }

        public static bool IsCounted(CustomTransferReason.Reason material) => GetUnit(material) is Unit.Cars or Unit.Heads;

        public static bool IsCar(CustomTransferReason.Reason material) => GetUnit(material) == Unit.Cars;

        // a small rest is still a car
        public static int GetCars(long amount) => amount <= 0 ? 0 : Math.Max(1, (int)((amount * CarrierCars + CarrierLoad / 2) / CarrierLoad));

        // In whole hundreds, as warehouses of the game do not keep less than that: 3 cars are 8000, 5 cars are 13300
        public static int GetLoad(int cars) => (Mathf.Clamp(cars, 1, MaxCarsPerTruck) * CarrierLoad / CarrierCars + 50) / 100 * 100;

        // one animal is 1000, what the game shows as a ton
        public static int GetCount(CustomTransferReason.Reason material, long amount) => IsCar(material) ? GetCars(amount) : Mathf.RoundToInt(amount * 0.001f);

        /// <summary>"3 cars", or an empty text for a material that is weighed.</summary>
        public static string FormatCounted(CustomTransferReason.Reason material, long amount)
        {
            if (!IsCounted(material))
            {
                return "";
            }
            int count = GetCount(material, amount);
            string unit = !IsCar(material) ? "heads" : count == 1 ? "car" : "cars";
            return count.ToString("N0") + " " + unit;
        }

        /// <summary>Only the number, for texts like "2 / 3 cars".</summary>
        public static string FormatAmount(CustomTransferReason.Reason material, long amount)
        {
            return IsCounted(material) ? GetCount(material, amount).ToString("N0") : IndustryWorldInfoPanel.FormatResource((ulong)amount);
        }

        // Transfer Manager Extended uses these texts in its own panels. Without them it shows the plain amounts.
        public static void Register()
        {
            try
            {
                RegisterTexts();
            }
            catch (Exception e)
            {
                LogHelper.Error("Transfer Manager Extended can not show cars and animals as a number, is it an older version?", e);
            }
        }

        public static void Unregister()
        {
            try
            {
                UnregisterTexts();
            }
            catch (Exception e)
            {
                LogHelper.Error("the texts for cars and animals could not be removed", e);
            }
        }

        // separate methods, so that a version without this class ends in the catch above
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterTexts()
        {
            foreach (var material in s_counted)
            {
                AmountTexts.Register(material, (reason, amount, withUnit) => withUnit ? FormatCounted(reason, amount) : FormatAmount(reason, amount));
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void UnregisterTexts()
        {
            foreach (var material in s_counted)
            {
                AmountTexts.Unregister(material);
            }
        }
    }
}
