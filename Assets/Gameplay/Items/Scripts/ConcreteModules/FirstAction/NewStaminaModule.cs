using System;
using System.Collections;
using Gameplay.UI;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class NewStaminaModule : ActionModule, IFirstAction
    {
        public override string Emoji => "🏃‍♀️";
        
        [SerializeField] float newRegenParSecond;
        [SerializeField] float effectDuration;
        [SerializeField] float regenDelay;
        
        [Header("Popup")]
        [SerializeField] string popupMessage = "Infinite Stamina";
        [SerializeField] private Color popupColor = Color.forestGreen;
        [SerializeField] private int priority = 1;
        
        
        private Coroutine _regenCoroutine;
        public ICondition Condition => ConditionParent;
        
        public void StartFirstAction()
        {
            if(_regenCoroutine != null) Context.StopCoroutine(_regenCoroutine);
            _regenCoroutine = Context.StartCoroutine(OverrideStaminaRegenTimer(newRegenParSecond, effectDuration));
            ConsumeCondition(new OnModuleDoAction_EVENT());
            Context.Inventory.InvokeEvent(new OnShowPopupInfo_EVENT()
            {
                KeyEvent = "BOOST_STAMINA_EVENT",
                Message = popupMessage,
                ColorBackground =  popupColor,
                Duration = effectDuration,
                Priority = priority
            });
        }

        public void StopFirstAction()
        {
            
        }

        public void OnNotInHand() { }
        public void OnThrow()
        {
            
        }

        IEnumerator OverrideStaminaRegenTimer(float newRegen, float duration)
        {
            Context.Inventory.Controller.Stamina.OverrideStaminaRegenAndDelay(newRegen, regenDelay);
            yield return new WaitForSeconds(duration);
            Context.Inventory.Controller.Stamina.OverrideStaminaRegenAndDelay(-1, -1);
        }
    }
}