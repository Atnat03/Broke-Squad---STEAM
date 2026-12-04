using System;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class TreasureModule : ItemModule, IPassif
    {
        public override string Emoji => "🪙";

        public int MoneyValue => _moneyValue;
        [SerializeField] private int _moneyValue = 100;
        
        public void OnCollide(Collision collision, ItemPickup item) { }
        public void OnThrow(Rigidbody rb) { }
        public void OnStartHolding() { }
        public void OnStopHolding() { }
    }
}