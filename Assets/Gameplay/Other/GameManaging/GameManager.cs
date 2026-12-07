using Bus;
using Gameplay.PlayerData;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Other
{
    public struct OnGameEnded_EVENT
    {
        public bool Win;
        public int TotalMoney;
    }
    
    public struct Win_EVENT{}
    
    public class GameManager : NetworkBusListener
    {
        public static GameManager instance;
        
        public float GameTime => _gameTimer.Value;
        
        private readonly NetworkVariable<bool> _win = new();
        private readonly NetworkVariable<bool> _loose = new();
        
        private readonly NetworkVariable<int> _totalMoneyInTruck = new();
        
        private readonly NetworkVariable<float> _gameTimer = new();
        
        public override void OnNetworkSpawn()
        {
            _loose.OnValueChanged += OnLoose;
            
            if (IsServer)
            {
                instance = this;
                
                ListenToEvent<OnTryToWin_EVENT>(TryToWin);
                ListenToEvent<DownedChanged_EVENT>(_ => CheckAllPlayersDown());
                
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            }
        }
        
        public override void OnNetworkDespawn()
        {
            _loose.OnValueChanged -= OnLoose;
            
            if (IsServer)
            {
                if (NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            base.OnNetworkDespawn();
        }

        void Update()
        {
            if (!IsServer) return;
            if (_win.Value) return;
            if (_loose.Value) return;
            
            _gameTimer.Value += Time.deltaTime;
        }
        
        
        private void OnClientDisconnected(ulong clientId) => CheckAllPlayersDown();

        private void CheckAllPlayersDown()
        {
            if (!IsServer || _loose.Value || _win.Value) return;
            
            int total = 0;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                var playerObject = client.PlayerObject;
                if (playerObject == null) continue;  
                if (!playerObject.TryGetComponent(out PlayerHealth health)) continue;

                total++;
                if (!health.IsDowned) return;         
            }

            if (total == 0) return;

            _loose.Value = true;
        }

        private void OnLoose(bool previous, bool current)
        {
            if (current) InvokeEvent(new OnGameEnded_EVENT
            {
                Win = false
            });
        }
        
        //Server only
        void TryToWin(OnTryToWin_EVENT data)
        {
            TryWin(data);
        }
        
        void TryWin(OnTryToWin_EVENT data)
        {
            if (!IsServer) return;

            _totalMoneyInTruck.Value = data.TotalMoney;
            
            if (data.HasGoal && !_win.Value)
            {
                _win.Value = true;
                
                InvokeEvent(new Win_EVENT());
                
                GameEndedClientRpc(true, _totalMoneyInTruck.Value);
            }
            else
            {
                ABPrint.Print("U cant win, u dont have the goal !!", ABColor.Red);
            }
        }
        
        [ClientRpc]
        private void GameEndedClientRpc(bool win, int totalMoney)
        {
            InvokeEvent(new OnGameEnded_EVENT
            {
                Win = win,
                TotalMoney = totalMoney
            });
        }
    }
}