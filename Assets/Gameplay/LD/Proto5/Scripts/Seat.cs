using System;
using Gameplay.Controller;
using Gameplay.Items;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class Seat : NetworkBehaviour, IInteractable
    {
        
        private const ulong NoPlayer = ulong.MaxValue;

        [SerializeField] private Transform sitPoint;   
        [SerializeField] private Transform exitPoint; 
        [SerializeField] private float maxSitDistance = 3f;
        [SerializeField] private Outline _outline;
        
        
        private readonly NetworkVariable<bool> _canLeaveSeat = new(true);
        private readonly NetworkVariable<ulong> _currentOccupant = new(NoPlayer);
        
        public Transform SitPoint => sitPoint;
        public Transform ExitPoint => exitPoint != null ? exitPoint : sitPoint;
        public bool IsFree => _currentOccupant.Value == NoPlayer;
        public bool CanLeaveSeat => _canLeaveSeat.Value;
        public Outline outline => _outline;
        

        public override void OnNetworkSpawn()
        {
            if (IsServer) NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }
        
        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null)
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        }
        
        private void OnClientDisconnected(ulong id)
        {
            if(_currentOccupant.Value == id) _currentOccupant.Value = NoPlayer;
        }

        
        public Tooltip GetTooltip(ItemModule[] playerModules)
        {
            return new Tooltip
            {
                Message = IsFree ? "Sit" : "Occupied",
                Icon = null
            };
        }

        


        public void SetOutline(StartOutliningData data)
        {
            if (outline != null) outline.enabled = data.State && IsFree;
        }

        public void Interact(ulong clientId)
        {
            if (!IsFree) return;
            RequestSitRpc();
        }

        [Rpc(SendTo.Server)]
        private void RequestSitRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (!IsFree) return;

            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return;
            
            if ((client.PlayerObject.transform.position - transform.position).sqrMagnitude > maxSitDistance * maxSitDistance) return;

            _currentOccupant.Value = sender;
            ConfirmSitRpc(sender);
        }

        [Rpc(SendTo.Everyone)]
        private void ConfirmSitRpc(ulong clientId)
        {
            if (clientId != NetworkManager.LocalClientId) return;
            var player = NetworkManager.LocalClient.PlayerObject.GetComponent<PlayerController>();
            player.SitDown(this);
        }

        [Rpc(SendTo.Server)]
        public void LeaveRpc(RpcParams rpcParams = default)
        {
            if (!_canLeaveSeat.Value) return;

            if (_currentOccupant.Value == rpcParams.Receive.SenderClientId)
                _currentOccupant.Value = NoPlayer;
        }

        
        
        public void SetCanLeaveSeat(bool canLeave)
        {
            if (!IsServer)
            {
                SetCanLeaveServerRPC(canLeave);
                return;
            }

            _canLeaveSeat.Value = canLeave;
        }
        
        [Rpc(SendTo.Server)]
        public void SetCanLeaveServerRPC(bool canLeave)
        {
            _canLeaveSeat.Value = canLeave;
        }
        
    }
    
}