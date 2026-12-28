using ColossalFramework;

namespace IndustriesMeetsSunsetHarbor.AI
{
    public class ExtendedUniqueFactoryAI : ExtendedProcessingFacilityAI
    {
        // for a factory that was a monument, with the names of MonumentAI so that the values are copied from it
        [CustomizableProperty("Entertainment Accumulation")]
        public int m_entertainmentAccumulation;

        [CustomizableProperty("Entertainment Radius")]
        public float m_entertainmentRadius;

        [CustomizableProperty("Attractiveness Accumulation")]
        public int m_attractivenessAccumulation;

        protected override void ProduceGoods(ushort buildingID, ref Building buildingData, ref Building.Frame frameData, int productionRate, int finalProductionRate, ref Citizen.BehaviourData behaviour, int aliveWorkerCount, int totalWorkerCount, int workPlaceCount, int aliveVisitorCount, int totalVisitorCount, int visitPlaceCount)
        {
            base.ProduceGoods(buildingID, ref buildingData, ref frameData, productionRate, finalProductionRate, ref behaviour, aliveWorkerCount, totalWorkerCount, workPlaceCount, aliveVisitorCount, totalVisitorCount, visitPlaceCount);
            int entertainment = productionRate * m_entertainmentAccumulation / 100;
            if (entertainment != 0 && m_entertainmentRadius > 0f)
            {
                Singleton<ImmaterialResourceManager>.instance.AddResource(ImmaterialResourceManager.Resource.Entertainment, entertainment, buildingData.m_position, m_entertainmentRadius);
            }
            int attractiveness = productionRate * m_attractivenessAccumulation / 100;
            if (attractiveness != 0)
            {
                // for the whole city and, 15 times as much, around the building, as monuments do
                Singleton<ImmaterialResourceManager>.instance.AddResource(ImmaterialResourceManager.Resource.Attractiveness, attractiveness);
                Singleton<ImmaterialResourceManager>.instance.AddResource(ImmaterialResourceManager.Resource.Attractiveness, attractiveness * 15, buildingData.m_position, buildingData.Length * 8f);
            }
        }

        public override void PlacementSucceeded()
        {
            Singleton<BuildingManager>.instance.m_uniqueFactoryNotUsed?.Disable();
        }

        public override void UpdateGuide(GuideController guideController)
        {
            Singleton<BuildingManager>.instance.m_uniqueFactoryNotUsed?.Activate(guideController.m_uniqueFactoryNotUsed, m_info);
            base.UpdateGuide(guideController);
        }

        public override bool CanBeBuiltOnlyOnce()
        {
            return true;
        }
    }

}
