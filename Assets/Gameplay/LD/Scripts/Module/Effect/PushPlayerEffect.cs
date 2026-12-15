using Gameplay.Controller;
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
            if (!IsServer) return;

            var nm = NetworkManager.Singleton;
            if (!nm.ConnectedClients.TryGetValue(activation.InstigatorClientId, out var client)) return;

            var playerObj = client.PlayerObject;
            if (playerObj == null) return;
            
            Vector3 dir = GetDirection(playerObj.transform.position);
            if (dir.sqrMagnitude < 1e-4f) return;

            PushRpc(dir, RpcTarget.Single(activation.InstigatorClientId, RpcTargetUse.Temp));
        }
        
        [Rpc(SendTo.SpecifiedInParams)]
        private void PushRpc(Vector3 dir, RpcParams rpcParams = default)
        {
            var playerObj = NetworkManager.Singleton.LocalClient?.PlayerObject;
            if (playerObj == null) return;

            if (!playerObj.TryGetComponent(out PlayerController player)) return;
            player.Motor.StopMoving();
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