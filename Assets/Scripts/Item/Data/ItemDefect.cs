using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    public enum DefectSeverity
    {
        Minor,
        Severe,
        Destroyed
    }

    [Serializable]
    public sealed class ItemDefect
    {
        [SerializeField] private string defectTypeId;
        [SerializeField] private string siteId;
        [SerializeField] private DefectSeverity severity;

        public string DefectTypeId => defectTypeId;
        public string SiteId => siteId;
        public DefectSeverity Severity => severity;
    }
}
