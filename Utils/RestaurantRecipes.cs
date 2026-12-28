using IndustriesMeetsSunsetHarbor.AI;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    // Updates restaurant assets that were saved with an older version of the mod
    public static class RestaurantRecipes
    {
        // The assets have the resource numbers of the old More Transfer Reasons mod. Those are the numbers of people and
        // services in the game, which a restaurant never has as a resource, so they can only be the old ones.
        public static void UpdateSavedResources(RestaurantAI restaurantAI)
        {
            restaurantAI.m_inputResource1 = GetCurrentResource(restaurantAI.m_inputResource1);
            restaurantAI.m_inputResource2 = GetCurrentResource(restaurantAI.m_inputResource2);
            restaurantAI.m_inputResource3 = GetCurrentResource(restaurantAI.m_inputResource3);
            restaurantAI.m_inputResource4 = GetCurrentResource(restaurantAI.m_inputResource4);
            restaurantAI.m_inputResource5 = GetCurrentResource(restaurantAI.m_inputResource5);
            restaurantAI.m_inputResource6 = GetCurrentResource(restaurantAI.m_inputResource6);
            restaurantAI.m_inputResource7 = GetCurrentResource(restaurantAI.m_inputResource7);
            restaurantAI.m_inputResource8 = GetCurrentResource(restaurantAI.m_inputResource8);
            restaurantAI.m_outputResource1 = GetCurrentResource(restaurantAI.m_outputResource1);
            restaurantAI.m_outputResource2 = GetCurrentResource(restaurantAI.m_outputResource2);
        }

        private static CustomTransferReason.Reason GetCurrentResource(CustomTransferReason.Reason resource)
        {
            return (int)resource switch
            {
                0 => CustomTransferReason.Reason.MealsDeliveryLow,
                1 => CustomTransferReason.Reason.MealsDeliveryMedium,
                2 => CustomTransferReason.Reason.MealsDeliveryHigh,
                3 => CustomTransferReason.Reason.FoodProducts,
                4 => CustomTransferReason.Reason.BeverageProducts,
                5 => CustomTransferReason.Reason.BakedGoods,
                6 => CustomTransferReason.Reason.CannedFish,
                10 => CustomTransferReason.Reason.MealsLow,
                11 => CustomTransferReason.Reason.MealsMedium,
                12 => CustomTransferReason.Reason.MealsHigh,
                _ => resource
            };
        }
    }
}
