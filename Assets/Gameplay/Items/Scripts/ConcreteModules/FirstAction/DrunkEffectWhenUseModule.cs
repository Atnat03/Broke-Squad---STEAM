using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gameplay.Items
{
    [Serializable]
    public class DrunkEffectWhenUseModule : ActionModule, IFirstAction
    {
        public override string Emoji => "🍺";

        [SerializeField] private Material _drunkMaterial;
        [SerializeField] private float _drunkDuration = 5f;
        
        [SerializeField, SoundName] private string _sfxName;
        [SerializeField, SoundName] private float _volume = 0.5f;

        private Coroutine _drunkCoroutine;
        
        public ICondition Condition => ConditionParent;
        public void StartFirstAction()
        {
            if (_drunkCoroutine != null)
            {
                Context.Inventory.StopCoroutine(_drunkCoroutine);
            }
            _drunkCoroutine = Context.Inventory.StartCoroutine(DrunkRoutine());
        }

        public void StopFirstAction() { }
        public void OnNotInHand(){ }
        public void OnThrow()
        {
            
        }

        private IEnumerator DrunkRoutine()
        {
            float duration = 0.25f;
            float t = 0;
            
            Context.Inventory.InvokeEvent(new OnPlaySoundEvent
            {
                Position = Context.Core.transform.position,
                Volume = _volume,
                SoundName = _sfxName
            });
            
            while (t < duration)
            {
                t +=  Time.deltaTime;
                
                _drunkMaterial.SetFloat("_PourTonCodeAntoine", Mathf.Lerp(0, 1, t /duration));
                
                yield return null;
            }
            
            _drunkMaterial.SetFloat("_PourTonCodeAntoine", 1);

            yield return new WaitForSeconds(_drunkDuration);
            
            while (t > 0)
            {
                t -= Time.deltaTime;
                
                _drunkMaterial.SetFloat("_PourTonCodeAntoine", Mathf.Lerp(0, 1, t /duration));
                
                yield return null;
            }
            
            _drunkMaterial.SetFloat("_PourTonCodeAntoine", 0);
        }
    }
}