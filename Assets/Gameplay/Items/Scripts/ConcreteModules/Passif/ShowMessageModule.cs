using System;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class ShowMessageModule : ItemModule, IPassif
    {
        public override string Emoji => "💬";

        [SerializeField] private string _keyEventAppear = "APPEAR_MESSAGE_DEBUG";
        [SerializeField] private string _keyEventDisappear = "DISAPPEAR_MESSAGE_DEBUG";
        
        public void OnCollide(Collision collision, ItemPickup item) { }

        public void OnThrow(Rigidbody rb) { }

        public void OnStartHolding()
        {
            Context.SendEventTo(Context.Core.OwnerClientId, new OnModuleDoAction_EVENT
            {
                KeyEvent = _keyEventAppear,
            });   
        }

        public void OnStopHolding()
        {
            Context.SendEventTo(Context.Core.OwnerClientId, new OnModuleDoAction_EVENT
            {
                KeyEvent = _keyEventDisappear,
            });
        }
    }
}