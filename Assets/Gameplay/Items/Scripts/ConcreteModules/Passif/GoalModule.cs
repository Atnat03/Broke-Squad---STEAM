using System;
using Gameplay.IA;
using MyPrint;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class GoalModule : ItemModule, IPassif
    {
        public override string Emoji => "🎯";
        
        public void OnCollide(Collision collision, ItemPickup item) { }

        public void OnThrow(Rigidbody rb) { }

        public void OnStartHolding() { }

        public void OnStopHolding() { } }
}