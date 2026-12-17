using System.Collections;
using Bus;
using Gameplay.Controller;
using MyPrint;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking.PlayerConnection;

namespace Gameplay.Other
{
    public class PlayerDataInGameManager : NetworkBusListener
    {
        private NetworkList<PlayerDataInGame> _playerDataInGameList = new();
        private NetworkVariable<int> _numberMaxSuccess = new();

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ListenToEvent<OnPlayerSpawnPersonalisation>(AddNewPlayerInList);
                ListenToEvent<Win_EVENT>(WinSoDisplayPlayerData);
                
                ListenToEvent<OnAddKill_EVENT>(PlayerDoKill);
                ListenToEvent<OnAddDeath_EVENT>(PlayerDie);
                ListenToEvent<OnAddSuccess_EVENT>(PlayersDoSuccess);
            }
        }

        private void AddNewPlayerInList(OnPlayerSpawnPersonalisation data)
        {
            _playerDataInGameList.Add(new PlayerDataInGame
            {
                ClientID =  data.ClientId,
                PlayerName = data.PlayerName,
                NumberDeath = 0,
                NumberKill = 0,
                Participation = 0
            });
            }
        
        private void WinSoDisplayPlayerData(Win_EVENT data)
        {
            if(!IsServer) return;
            
            StartCoroutine(BufferShow());
        }

        private IEnumerator BufferShow()
        {
            yield return new WaitForEndOfFrame();
            
            DisplayPlayerDataRpc();
        }


        [Rpc(SendTo.Everyone)]
        private void DisplayPlayerDataRpc()
        {
            InvokeEvent(new OnDisplayRecapDataPlayer_EVENT()
            {
                MaxParticipation = _numberMaxSuccess.Value,
                PlayerDataInGameList = _playerDataInGameList
            });
        }
        
        #region Add Data
        
        private void PlayerDie(OnAddDeath_EVENT data)
        {
            for (int i = 0; i < _playerDataInGameList.Count; i++)
            {
                PlayerDataInGame player = _playerDataInGameList[i];

                if (player.ClientID == data.ClientID)
                {
                    player.NumberDeath++;

                    _playerDataInGameList[i] = player;
                    break;
                }
            }
        }

        private void PlayerDoKill(OnAddKill_EVENT data)
        {
            for (int i = 0; i < _playerDataInGameList.Count; i++)
            {
                PlayerDataInGame player = _playerDataInGameList[i];

                if (player.ClientID == data.ClientID)
                {
                    player.NumberKill++;

                    _playerDataInGameList[i] = player;
                    break;
                }
            }
        }

        private void PlayersDoSuccess(OnAddSuccess_EVENT data)
        {
            if(!IsServer) return;
            
            for (int i = 0; i < _playerDataInGameList.Count; i++)
            {
                PlayerDataInGame player = _playerDataInGameList[i];

                if (player.ClientID == data.ClientID)
                {
                    player.Participation += data.Value;
                    _playerDataInGameList[i] = player;
                    
                    _numberMaxSuccess.Value += data.Value;
                    
                    break;
                }
            }
        }
        
        #endregion
    }
}