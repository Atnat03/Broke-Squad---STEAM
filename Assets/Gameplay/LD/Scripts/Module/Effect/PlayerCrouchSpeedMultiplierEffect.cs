using Gameplay.Controller;
using Gameplay.IA;
using Gameplay.Items;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class PlayerCrouchSpeedMultiplierEffect : LDEffectModule
    {
        [SerializeField] private float speedMultiplier = 1.5f;
        public override void Activate(LDActivation activation)
        {
            if(!Context.IsServer) return;

            NetworkManager nm = NetworkManager.Singleton;
            
            if (nm.ConnectedClients[activation.InstigatorClientId].PlayerObject.TryGetComponent(out PlayerController player))
            {
                player.Motor.CrouchSpeedMultiplier = player.IsCrouching ? speedMultiplier : 1f;
            }

        }
    }
}