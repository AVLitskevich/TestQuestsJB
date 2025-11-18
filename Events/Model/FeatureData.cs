namespace Models.Events
{
    public class FeatureData
    {
        public readonly int FeatureId;
        public readonly string PrefabName;

        public FeatureData(int featureId, string prefabName)
        {
            FeatureId = featureId;
            PrefabName = prefabName;
        }
    }
}