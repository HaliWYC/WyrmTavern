using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Tool/Serving Container")]
    public sealed class ServingContainerDefinitionDataSO : DurableToolDefinitionDataSO
    {
        [SerializeField, Min(1)] private int capacityServings = 1;
        [SerializeField, Tooltip("Leave empty for a general-purpose container.")]
        private ItemDefinitionDataSO[] allowedContents = Array.Empty<ItemDefinitionDataSO>();

        public int CapacityServings => Mathf.Max(1, capacityServings);
        public IReadOnlyList<ItemDefinitionDataSO> AllowedContents => allowedContents;
        public override ItemBranch Branch => ItemBranch.ServingContainer;

        // Serving and crafting will track contents, remaining portions and the original batch.
    }
}
