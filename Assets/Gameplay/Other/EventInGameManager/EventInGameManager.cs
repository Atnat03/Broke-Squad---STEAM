using System;
using System.Collections;
using System.Collections.Generic;
using Bus;
using MyPrint;
using Unity.Collections;
using Unity.Netcode;

namespace Gameplay.Other
{
    public class EventInGameManager : NetworkBusListener
    {
        private NetworkList<EventInGame> _eventInGameList = new NetworkList<EventInGame>();
        
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ListenToEvent<OnAdd_EventInGame_EVENT>(AddEventInList);
                ListenToEvent<Win_EVENT>(WinSoDisplayMissionReport);
            }
        }

        private void AddEventInList(OnAdd_EventInGame_EVENT data)
        {
            ABPrint.Print(GameManager.instance.GameTime.ToString("F1"), ABColor.Pink);
            
            EventInGame eventInGame = new EventInGame
            {
                Time = GameManager.instance.GameTime,
                Message = new FixedString128Bytes(data.Message),
            };
            
            _eventInGameList.Add(eventInGame);

            DisplayMessageDebugClientRpc(_eventInGameList[^1].Message);
        }

        [Rpc(SendTo.Everyone)]
        private void DisplayMessageDebugClientRpc(FixedString128Bytes message)
        {
            InvokeEvent(new OnWantToDisplayEIG_EVENT
            {
                Message = new FixedString128Bytes(message.Value),
            });
        }
        
        private void WinSoDisplayMissionReport(Win_EVENT data)
        {
            if(!IsServer) return;
            
            DisplayMissionReportRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void DisplayMissionReportRpc()
        {
            InvokeEvent(new DisplayMissionReport_EVENT
            {
                EventInGameList = _eventInGameList
            });
        }
    }
}