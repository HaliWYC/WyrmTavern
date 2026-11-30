using UnityEngine;

namespace WyrmTavern.Items
{
    public enum ItemQuality
    {
        [InspectorName("普遍")] Common = 0,
        [InspectorName("稀有")] Uncommon = 1,
        [InspectorName("罕见")] Rare = 2,
        [InspectorName("珍贵")] Precious = 3,
        [InspectorName("传说")] Legendary = 4,
        [InspectorName("稀世")] Peerless = 5
    }
}
