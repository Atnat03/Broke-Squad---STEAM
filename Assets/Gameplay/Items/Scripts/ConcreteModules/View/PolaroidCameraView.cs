using Bus;
using UnityEngine;

namespace Gameplay.Items
{
    public class PolaroidCameraView : ItemModuleView
    {
        private string _keyEvent = "On_TAKE_PHOTO_EVENT";
        
        [SerializeField] private ParticleSystem _flashParticle;

        void OnEnable()
        {
            ListenToEvent<OnModuleDoAction_EVENT>(FlashPhoto);
        }

        private void FlashPhoto(OnModuleDoAction_EVENT data)
        {
            if (data.KeyEvent != _keyEvent) return;
            if (data.InstanceId != GetInstance().InstanceId) return;
            
            _flashParticle.Play();
        }
    }
}