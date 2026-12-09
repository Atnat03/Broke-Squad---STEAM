using Bus;
using Gameplay.Items;
using UnityEngine;

namespace Gameplay.LD.Proto5.Scripts
{
    public class PlaySoundFromAnim : MonoBusListener
    {
        [SerializeField, SoundName] private string _soundName;
        
        public void PlaySound()
        {
            InvokeEvent(new OnPlaySoundEvent
            {
                SoundName = _soundName,
                Position = transform.position,
            });
        }
    }
}