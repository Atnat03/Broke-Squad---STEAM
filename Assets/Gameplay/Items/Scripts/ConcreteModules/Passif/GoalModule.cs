using System;
using Gameplay.IA;
using MyPrint;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class GoalModule : ItemModule, IPassif, IServerAction
    {
        public override string Emoji => "🎯";

        [SerializeField] [TextArea] private string _message = " grab the GOAL !!"; 
        
        public void OnCollide(Collision collision, ItemPickup item) { }

        public void OnThrow(Rigidbody rb) { }

        public void OnStartHolding()
        {
            Context.SendToServer(this, new OnModuleDoAction_EVENT
            {
                ValueB = true,
                ValueS = Context.Inventory.Controller.PlayerName + _message
            });
        }

        public void OnStopHolding()
        { }
        
        public void ServerExecute(OnModuleDoAction_EVENT data)
        {
            if (data.ValueB)
            {
                LockDownManager.instance.StartLockDown(data.ValueS.Value, true);
                Context.Inventory.InvokeEvent(new OnGrabGoal_EVENT());
            }
        }
    }
}