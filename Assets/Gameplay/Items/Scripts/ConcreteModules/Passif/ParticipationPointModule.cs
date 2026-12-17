using System;
using Gameplay.Other;
using MyPrint;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class ParticipationPointModule : ItemModule, IPassif, IReplicatedModule, IServerAction
    {
        public override string Emoji { get; }

        [SerializeField] private int _valueGain = 50;

        private int _alreadyTrigger = 0;
        
        public void OnCollide(Collision collision, ItemPickup item) { }

        public void OnThrow(Rigidbody rb) { }

        public void OnStartHolding()
        {
            if (_alreadyTrigger != 0) return;
            
            ABPrint.Print("Start holding", ABColor.Pink);
            
            Context.SendToServer(this, new OnModuleDoAction_EVENT()
            {
                ClientId = Context.Inventory.OwnerClientId,
                ValueI = _valueGain
            });

            _alreadyTrigger = 1;
        }

        public void OnStopHolding() { }
        
        public int GetState()
        {
            return _alreadyTrigger;
        }

        public void SetState(int state)
        {
            _alreadyTrigger = state;
        }

        public void ServerExecute(OnModuleDoAction_EVENT data)
        {
            Context.Inventory.InvokeEvent(new OnAddSuccess_EVENT
            {
                ClientID = data.ClientId,
                Value = data.ValueI,
            });
        }
    }
}