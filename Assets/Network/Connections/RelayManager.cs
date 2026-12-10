using System;
using System.Collections;
using System.Threading.Tasks;
using MyPrint;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network.Connections
{
    public class RelayManager : MonoBehaviour
    {
        [SerializeField] private int _maxPlayerConnexions = 5;
        [SerializeField] private string _hubSceneName = "HUB";
        [SerializeField] private float _joinTimeout = 15f;
        
        private const string PREF_LAST_CODE = "LastJoinCode";
        
        public static string SavedJoinCode => PlayerPrefs.GetString(PREF_LAST_CODE, "");
        public static bool IsJoining { get; private set; }
        public static string LastJoinCode;
        public static RelayManager instance;

        private void Awake()
        {
            instance = this;
        }

        async Task InitializeServices()
        {
            while (!AuthenticationService.Instance.IsSignedIn)
                await Task.Yield();
        }

        private async Task EnsureNetworkStopped()
        {
            NetworkManager nm =  NetworkManager.Singleton;
            if (nm == null) return;
            
            if(nm.IsListening) nm.Shutdown();

            while (nm.ShutdownInProgress)
            {
                await Task.Yield();
            }
        }
        
        private void SaveCode(string code)
        {
            LastJoinCode = code;
            PlayerPrefs.SetString(PREF_LAST_CODE, code);
            PlayerPrefs.Save();
            
            GUIUtility.systemCopyBuffer = LastJoinCode;
        }
        
        #region Create a relay

        public async Task<string> CreateRelay()
        {
            try
            {
                await InitializeServices();

                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(_maxPlayerConnexions - 1);

                ABPrint.Print("[START CREATE GAME]", ABColor.Yellow);
                
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                SaveCode(joinCode);
                
                ABPrint.Print("[GAME CREATE WITH CODE : " + joinCode + "]", ABColor.Green);
                
                var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
                utp.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));

                var nm = NetworkManager.Singleton;
                nm.ConnectionApprovalCallback = (req, res) =>
                {
                    res.Approved = true;
                    res.CreatePlayerObject = false;
                    res.Pending = false;
                };
                
                nm.StartHost();

                return joinCode;
            }
            catch (Exception e)
            {
                ABPrint.Print("[FAILED TO CREATE GAME] : " + e, ABColor.Red);
                return null;
            }
        }

        #endregion
        
        #region Join a relay
        
        public async Task<bool> JoinRelay(string joinCode)
        {
            if (IsJoining) return false;

            joinCode = joinCode?.Trim().ToUpperInvariant();
            Debug.Log($"[JoinRelay] code = '{joinCode}'");

            if (string.IsNullOrEmpty(joinCode) || joinCode == "0")
            {
                Debug.LogWarning("[JoinRelay] code vide ou 0");
                return false;
            }

            IsJoining = true;
            try
            {
                await InitializeServices();
                Debug.Log("[JoinRelay] services OK");

                await EnsureNetworkStopped();

                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
                Debug.Log("[JoinRelay] allocation OK");

                var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
                utp.SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls"));

                NetworkManager.Singleton.OnClientDisconnectCallback += OnDisc;
                if (!NetworkManager.Singleton.StartClient())
                {
                    Debug.LogWarning("[JoinRelay] StartClient a renvoyé false");
                    return false;
                }

                float t = _joinTimeout;
                while (!NetworkManager.Singleton.IsConnectedClient)
                {
                    t -= Time.unscaledDeltaTime;
                    if (t <= 0f || !NetworkManager.Singleton.IsListening)
                    {
                        Debug.LogWarning($"[JoinRelay] échec connexion (timeout={t <= 0f}, listening={NetworkManager.Singleton.IsListening})");
                        await EnsureNetworkStopped();
                        return false;
                    }
                    await Task.Yield();
                }

                SaveCode(joinCode);
                return true;
            }
            catch (RelayServiceException e)
            {
                Debug.LogWarning("Code invalide ou partie terminée : " + e.Message);
                return false;
            }
            catch (Exception e)
            {
                Debug.LogError("Erreur dans JoinRelay: " + e);
                return false;
            }
            finally
            {
                IsJoining = false;
                if (NetworkManager.Singleton != null)
                    NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisc;
            }
        }

        private void OnDisc(ulong id) =>
            Debug.LogWarning($"[JoinRelay] déconnecté : '{NetworkManager.Singleton.DisconnectReason}'");
            
        #endregion
        
        #region Disconneted
        
        private void OnApplicationQuit()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
        }
        
        public async void LeaveGame()
        {
            await EnsureNetworkStopped();
            SceneManager.LoadScene(_hubSceneName);
        }
        
        #endregion
    }
}