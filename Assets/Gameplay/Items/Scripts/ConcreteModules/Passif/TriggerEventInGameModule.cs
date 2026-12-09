using System;
using Gameplay.Controller;
using Gameplay.LD;
using Gameplay.Other;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class TriggerEventInGameModule : ItemModule, IPassif, IServerAction, IReplicatedModule
    {
        public override string Emoji => "🎬";
        
        private int _hasBeenTriggered = 0;
        
        [SerializeField] private TypeMessage _type;
        [SerializeField] [TextArea] private string _message;
        
        public void OnCollide(Collision collision, ItemPickup item) { }

        public void OnThrow(Rigidbody rb) { }

        public void OnStartHolding()
        {
            Context.SendToServer(this, new OnModuleDoAction_EVENT
            {
                ClientId = Context.Inventory.OwnerClientId,
            });
        }

        public void OnStopHolding() { }
        
        public void ServerExecute(OnModuleDoAction_EVENT data)
        {
            if (_hasBeenTriggered > 0) return;

            SendMessageEventInGame(data.ClientId);
            
            _hasBeenTriggered = 1;
        }

        private void SendMessageEventInGame(ulong clientId)
        {
            string message = string.Empty;

            switch (_type)
            {
                case TypeMessage.Team:
                    message = $"The team {_message}";
                    break;
                case TypeMessage.Player:
                    PlayerController player = NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject.GetComponent<PlayerController>();
                    
                    if(player != null)
                    {
                        message = $"{EventInGame_Utils.GetPlayerNameWithColor(player.PlayerName, player.PlayerColorId)} {_message}";
                        break;
                    }         
                    
                    message = $"{_message}";
                    
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            
            Context.Inventory.InvokeEvent(new OnAdd_EventInGame_EVENT
            {
                Message = message
            });
        }

        public int GetState()
        {
            return _hasBeenTriggered;
        }

        public void SetState(int state)
        {
            _hasBeenTriggered = state;
        }
    }
}