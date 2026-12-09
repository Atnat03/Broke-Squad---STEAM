using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.LD
{
    public class EventEffect : LDEffectModule
    {
        [SerializeField] private UnityEvent _onActivate;
        [SerializeField, SoundName] private string _sfxActivate;
        
        public override EffectTarget RunsOn => EffectTarget.AllClients;

        public override void Activate(LDActivation activation) 
        {
            _onActivate.Invoke();
         
            InvokeEvent(new OnPlaySoundEvent
            {
                SoundName = _sfxActivate,
                Position = transform.position,
            });
        }
    }
}
