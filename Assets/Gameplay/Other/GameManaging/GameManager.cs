using Bus;
using Gameplay.PlayerData;
using MyPrint;
using Unity.Netcode;

namespace Gameplay.Other
{
    public struct OnGameEnded_EVENT
    {
        public bool Win;
        public int TotalMoney;
    }
    
    public class GameManager : NetworkBusListener
    {
        private readonly NetworkVariable<bool> _win = new();
        private readonly NetworkVariable<bool> _loose = new();
        
        private readonly NetworkVariable<int> _totalMoneyInTruck = new();
        
        public override void OnNetworkSpawn()
        {
            _win.OnValueChanged += OnWin;
            _loose.OnValueChanged += OnLoose;
            
            if (IsServer)
            {
                ListenToEvent<OnTryToWin_EVENT>(TryToWin);
                ListenToEvent<DownedChanged_EVENT>(_ => CheckAllPlayersDown());
                
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            }
        }
        
        public override void OnNetworkDespawn()
        {
            _win.OnValueChanged -= OnWin;
            _loose.OnValueChanged -= OnLoose;
            
            if (IsServer)
            {
                if (NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            base.OnNetworkDespawn();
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

            ABPrint.Print("All players are down", ABColor.Red);
            _loose.Value = true;
        }
        
        private void OnWin(bool previous, bool current)
        {
            if (current) InvokeEvent(new OnGameEnded_EVENT
            {
                Win = true,
                TotalMoney = _totalMoneyInTruck.Value
            });
        }

        private void OnLoose(bool previous, bool current)
        {
            if (current) InvokeEvent(new OnGameEnded_EVENT
            {
                Win = false,
                TotalMoney = _totalMoneyInTruck.Value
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
            
            ABPrint.Print("Number gold : " + _totalMoneyInTruck.Value);
            
            if (data.HasGoal)
            {
                ABPrint.Print("WIN !!", ABColor.Green);
                _win.Value = true;
            }
            else
            {
                ABPrint.Print("U cant win, u dont have the goal !!", ABColor.Red);
            }
        }
    }
}