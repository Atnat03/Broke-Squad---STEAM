using Gameplay.IA;
using Gameplay.Items;
using UnityEngine;

namespace Gameplay.LD
{
    public class ActivateGoalEffect : LDEffectModule
    {
        [Header("Message")]
        [SerializeField] [TextArea] private string _messageToDisplayWhenTrigger = " was detected !";
        
        public override void Activate(LDActivation activation)
        {
            if(!Context.IsServer) return;

            if (LockDownManager.instance == null) return;
            if (LockDownManager.instance.IsLockDown) return;
            
            LockDownManager.instance.StartLockDown(activation.TriggerPlayerName + _messageToDisplayWhenTrigger, true);
            InvokeEvent(new OnGrabGoal_EVENT());
        }
    }
}