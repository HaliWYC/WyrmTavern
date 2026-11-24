using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class DurabilityDetails
    {
        [SerializeField, Min(1)] private int max = 1;
        [SerializeField, Min(0)] private int current = 1;

        public int Max => Mathf.Max(1, max);
        public int Current => Mathf.Clamp(current, 0, Max);

        public DurabilityDetails(int maxDurability)
        {
            max = Mathf.Max(1, maxDurability);
            current = max;
        }

        internal void ApplyWear(int points)
        {
            if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
            current = Mathf.Max(0, Current - points);
        }
    }
}
