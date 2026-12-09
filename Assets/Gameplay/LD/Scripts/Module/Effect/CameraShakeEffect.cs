using Gameplay.IA;
using Gameplay.Items;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class CameraShakeEffect : LDEffectModule
    {
        [SerializeField, Range(0f, 1f)] private float shakeMagnitude = 0.3f;
        [SerializeField, Range(0f, 2f)] private float shakeDuration = 0.5f;
        [SerializeField] private bool sendToEveryone = true;
        
        public override void Activate(LDActivation activation)
        {
            
            ReplicateCameraShakeRpc(activation.InstigatorClientId);
        }

        [Rpc(SendTo.Everyone)]
        private void ReplicateCameraShakeRpc(ulong clientId)
        {
            InvokeEvent(new OnCameraShakeEvent()
            {
                PlayerClientId = clientId,
                Magnitude = 0.3f,
                Duration = 0.7f,
                Everyone = sendToEveryone,
            });
        }
    }
}