using Bus;
using Gameplay.Controller;
using NUnit.Framework;
using Unity.Netcode;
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
                ListenToEvent<OnPlayerSpawn>(AddNewPlayerInList);
                ListenToEvent<Win_EVENT>(WinSoDisplayPlayerData);
                
                ListenToEvent<OnAddKill_EVENT>(PlayerDoKill);
                ListenToEvent<OnAddDeath_EVENT>(PlayerDie);
                ListenToEvent<OnAddSuccess_EVENT>(PlayersDoSuccess);
            }
        }

        private void AddNewPlayerInList(OnPlayerSpawn data)
        {
            if (AlreadyHavePlayer(data.ClientId))
            {
                _playerDataInGameList.Add(new PlayerDataInGame
                {
                    ClientID =  data.ClientId,
                    PlayerName = NetworkManager.Singleton.ConnectedClients[data.ClientId].PlayerObject.GetComponent<PlayerController>().PlayerName,
                    NumberDeath = 0,
                    NumberKill = 0,
                    Participation = 0
                });
            }
        }

        private bool AlreadyHavePlayer(ulong clientId)
        {
            foreach (var player in _playerDataInGameList)
            {
                if(player.ClientID == clientId)
                    return true;
            }

            return false;
        }
        
        private void WinSoDisplayPlayerData(Win_EVENT data)
        {
            if(!IsServer) return;
            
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
                    player.Participation++;
                    _playerDataInGameList[i] = player;
                    
                    _numberMaxSuccess.Value++;
                    
                    break;
                }
            }
        }
        
        #endregion
    }
}