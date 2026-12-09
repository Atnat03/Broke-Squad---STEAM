using Gameplay.IA;
using System;
using System.Collections.Generic;
using System.Text;
using Gameplay.Other;
using UnityEngine;

namespace Gameplay.LD
{
    public class LockDownEffect : LDEffectModule
    {
        [Header("Message")]
        [SerializeField] [TextArea] private string _messageToDisplayWhenTrigger = " was detected !";
        
        public override void Activate(LDActivation activation)
        {
            if(!Context.IsServer) return;
            
            if (LockDownManager.instance.IsLockDown) return;
            if (LockDownManager.instance == null) return;
            
            string message = EventInGame_Utils.GetPlayerNameWithColor(activation.TriggerPlayerName.Value, activation.TriggerPlayerColorId) + _messageToDisplayWhenTrigger;
            
            InvokeEvent(new OnLockDownStart_EVENT
            {
                Message = message
            });
        }
    }
}
