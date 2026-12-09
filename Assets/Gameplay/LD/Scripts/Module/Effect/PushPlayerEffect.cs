using System.Collections;
using Gameplay.Controller;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class PushPlayerEffect : LDEffectModule
    {
        public enum PushMode { AwayFromCenter, FixedDirection }

        [Header("Direction")]
        [SerializeField] private PushMode mode = PushMode.AwayFromCenter;
        [SerializeField] private Vector3 localDirection = Vector3.forward;
        [SerializeField] private Transform pivot;

        [Header("Force")]
        [SerializeField] private float pushSpeed = 12f;
        [SerializeField] private float upwardSpeed = 0f;
        [SerializeField] private float decay = 15f;
        
        public override void Activate(LDActivation activation)
        {
            var nm = NetworkManager.Singleton;
            var player = nm.ConnectedClients[activation.InstigatorClientId].PlayerObject.GetComponent<PlayerController>();
            TryPush(player);
        }
        
        private void TryPush(PlayerController other)
        {
            var player = other;
            if (player == null) return;
            
            Vector3 dir = GetDirection(player.transform.position);
            if (dir.sqrMagnitude < 1e-4f) return;

            player.Push(dir * pushSpeed, upwardSpeed, decay);
        }

        private Vector3 GetDirection(Vector3 playerPos)
        {
            Vector3 dir;
            if (mode == PushMode.FixedDirection)
            {
                dir = transform.TransformDirection(localDirection);
            }
            else
            {
                Vector3 origin = pivot != null ? pivot.position : transform.position;
                dir = playerPos - origin;
            }
            dir.y = 0f;
            return dir.normalized;
        }
    }
}