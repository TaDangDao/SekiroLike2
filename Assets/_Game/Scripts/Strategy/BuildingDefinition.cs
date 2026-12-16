using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // BuildingDefinition stores upgrade/economy/defense tuning separately from prefab visuals.
    [CreateAssetMenu(menuName = "SekiroLike/Strategy/Building Definition", fileName = "BuildingDefinition")]
    public class BuildingDefinition : ScriptableObject
    {
        public string buildingId = "building";
        public string displayName = "Building";
        public BuildingKind kind;
        public BuildingLevelDefinition[] levels = Array.Empty<BuildingLevelDefinition>();

        public BuildingLevelDefinition GetLevel(int index)
        {
            if (levels == null || levels.Length == 0)
            {
                return null;
            }

            return levels[Mathf.Clamp(index, 0, levels.Length - 1)];
        }
    }
}
