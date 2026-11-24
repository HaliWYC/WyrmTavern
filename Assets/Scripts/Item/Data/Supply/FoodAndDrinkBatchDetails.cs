using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class FoodAndDrinkBatchDetails
    {
        [SerializeField] private string batchId;
        [SerializeField, Min(1)] private int producedServings;

        public string BatchId => batchId;
        public int ProducedServings => producedServings;

        internal FoodAndDrinkBatchDetails(int producedServings)
        {
            if (producedServings < 1)
                throw new ArgumentOutOfRangeException(nameof(producedServings));

            batchId = Guid.NewGuid().ToString("N");
            this.producedServings = producedServings;
        }
    }
}
