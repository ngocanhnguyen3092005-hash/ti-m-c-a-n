using System;
using System.Collections.Generic;
using System.Linq;

namespace EnBubbleTea.Services
{
    [Serializable]
    internal sealed class CartDraft
    {
        public const int MaxQuantity = 20;
        public Dictionary<int, int> Quantities { get; } = new Dictionary<int, int>();
        public Guid CheckoutKey { get; private set; } = Guid.NewGuid();
        public int ItemCount => Quantities.Values.Sum();

        public void ChangeQuantity(int drinkId, int quantity)
        {
            if (quantity == 0)
                Quantities.Remove(drinkId);
            else
                Quantities[drinkId] = quantity;

            CheckoutKey = Guid.NewGuid();
        }

        public void Clear()
        {
            Quantities.Clear();
            CheckoutKey = Guid.NewGuid();
        }
    }
}
