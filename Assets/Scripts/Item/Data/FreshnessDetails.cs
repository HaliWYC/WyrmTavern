using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class FreshnessDetails
    {
        [SerializeField, Range(0, 100)] private int freshness = 100;

        public int Freshness => Mathf.Clamp(freshness, 0, 100);

        // The calendar and storage rules will settle freshness by day and storage conditions.
    }
}
