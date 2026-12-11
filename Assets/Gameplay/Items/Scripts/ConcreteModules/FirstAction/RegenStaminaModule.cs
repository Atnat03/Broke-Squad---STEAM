using System;
using Gameplay.UI;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class RegenStaminaModule : ActionModule, IFirstAction
    {
        public override string Emoji => "🚴";
        
        [SerializeField] public float staminaGainAmount;
        public ICondition Condition => ConditionParent;
        public void StartFirstAction()
        {
            Context.Inventory.Controller.Stamina.GainStamina(staminaGainAmount);
            
            ConsumeCondition(new OnModuleDoAction_EVENT());
        }

        public void StopFirstAction()
        {
            
        }

        public void OnNotInHand() { }
        public void OnThrow()
        {
            
        }
    }
}