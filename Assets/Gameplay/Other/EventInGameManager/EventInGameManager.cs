using System;
using System.Collections;
using Bus;
using MyPrint;
using Unity.Collections;
using Unity.Netcode;

namespace Gameplay.Other
{
    public class EventInGameManager : NetworkBusListener
    {
        private readonly NetworkList<EventInGame> _eventInGameList = new NetworkList<EventInGame>();
        
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ListenToEvent<OnAdd_EventInGame_EVENT>(AddEventInList);
            }
        }

        private void AddEventInList(OnAdd_EventInGame_EVENT data)
        {
            EventInGame eventInGame = new EventInGame
            {
                ID = _eventInGameList.Count,
                Message = new FixedString128Bytes(data.Message),
            };
            
            _eventInGameList.Add(eventInGame);

            DisplayMessageDebugClientRpc(_eventInGameList[^1].Message);
        }

        [Rpc(SendTo.Everyone)]
        private void DisplayMessageDebugClientRpc(FixedString128Bytes message)
        {
            ABPrint.Print(message.Value, ABColor.Orange);
            InvokeEvent(new OnWantToDisplayEIG_EVENT
            {
                Message = new FixedString128Bytes(message.Value),
            });
        }
    }
}