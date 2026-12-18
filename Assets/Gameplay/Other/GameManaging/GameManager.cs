using System;
using System.Collections;
using System.Collections.Generic;
using Bus;
using Gameplay.Controller;
using Gameplay.PlayerData;
using Gameplay.UI;
using MyPrint;
using Network.Connections;
using Network.HUB;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.Other
{
    public struct OnGameEnded_EVENT
    {
        public bool Win;
        public int TotalMoney;
    }
    
    public struct OnStartTheGame{}
    public struct Win_EVENT{}
    
    public class GameManager : NetworkBusListener
    {
        public static GameManager instance;
        
        public float GameTime => _gameTimer.Value;

        [SerializeField] private string _cinematicDialogueKey = "BriefingCinematic";
        
        public bool HasStarted => _isGameStated.Value;
        private readonly NetworkVariable<bool> _isGameStated = new(false);
        private bool _startSequenceStarted;
        
        private readonly HashSet<ulong> _readyClients = new();
        
        private readonly NetworkVariable<bool> _win = new();
        private readonly NetworkVariable<bool> _loose = new();
        
        private readonly NetworkVariable<int> _totalMoneyInTruck = new();
        
        private readonly NetworkVariable<float> _gameTimer = new();

        [Header("Event to activate for late players")] 
        [SerializeField] private UnityEvent _eventStartGame;
        
        public override void OnNetworkSpawn()
        {
            instance = this;
            _loose.OnValueChanged += OnLoose;
            
            switch (PlayerLocalData.instance.TypeConnection)
            {
                case ConnectionType.Lobby:
                    break;
                case ConnectionType.Dev:
                    if(IsServer)
                        PlayStartEventsClientRpc();
                    break;
                case ConnectionType.LateJoin:
                    if (HasStarted)
                        PlayStartEvents();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            
            if (IsServer)
            {
                ListenToEvent<OnTryToWin_EVENT>(TryToWin);
                ListenToEvent<DownedChanged_EVENT>(_ => CheckAllPlayersDown());
                
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;

                ListenToEvent<OnPlayerSetUp_EVENT>(_ => CheckIfTotalPlayerAreHere());
            }
        }

        private void PlayStartEvents()
        {
            _eventStartGame?.Invoke();
        }

        [Rpc(SendTo.Everyone)]
        private void PlayStartEventsClientRpc()
        {
            _eventStartGame?.Invoke();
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
            if (!_isGameStated.Value) return;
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
        
        private void CheckIfTotalPlayerAreHere()
        {
            if (!IsServer) return;
            
            if (PlayerLocalData.instance.TypeConnection == ConnectionType.Dev)
            {
                StartTheRealGame();
                return;
            }
            
            if(_startSequenceStarted) return;
            if (_readyClients.Count < LocalTestOrNot.NumberPlayer) return;

            _startSequenceStarted = true;

            StartCoroutine(WaitForAnimation());
        }

        private IEnumerator WaitForAnimation()
        {
            yield return new WaitForSeconds(0.5f);
            OnStartAnimationClientRpc();
        }

        public void StartTheRealGame()
        {
            if(!IsServer) return;
            
            _isGameStated.Value = true;
            OnStartGameClientRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void OnStartAnimationClientRpc()
        {
            InvokeEvent(new OnLoadingScreenAppear { IsVisible = false });
            InvokeEvent(new OnDialogueShow_EVENT{KeyEvent = _cinematicDialogueKey});
        }
        
        [Rpc(SendTo.Everyone)]
        private void OnStartGameClientRpc()
        {
            _eventStartGame?.Invoke();
            InvokeEvent(new OnLoadingScreenAppear { IsVisible = false });
            InvokeEvent(new OnStartTheGame());
            InvokeEvent(new OnCinematicFinish_EVENT());
        }
        
        [Rpc(SendTo.Server)]
        public void ClientReadyRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            _readyClients.Add(sender);

            if (_isGameStated.Value)
            {
                StartForLateJoinerRpc(RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            CheckIfTotalPlayerAreHere();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void StartForLateJoinerRpc(RpcParams rpcParams = default)
        {
            InvokeEvent(new OnLoadingScreenAppear { IsVisible = false });
            InvokeEvent(new OnStartTheGame());
        }
    }
}