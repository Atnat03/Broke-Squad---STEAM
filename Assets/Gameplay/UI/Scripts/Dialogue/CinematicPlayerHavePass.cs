using System.Collections;
using Bus;
using Network.HUB;
using TMPro;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.UI
{
    public class CinematicPlayerHavePass : MonoBusListener
    {
        [SerializeField] private TextMeshProUGUI _playerAlreadyReadyText;

        [Header("Events")] 
        [SerializeField] private UnityEvent _eventWaiting;
        [SerializeField] private UnityEvent _eventGameCanStart;
        
        void OnEnable()
        {
            ListenToEvent<OnNewPlayerFinish_EVENT>(UpdateText);
            ListenToEvent<OnCinematicFinish_EVENT>(OnGameStart);
            ListenToEvent<OnFinishDialogue>(PlayerFinishDialogue);
            _playerAlreadyReadyText.gameObject.SetActive(false);
        }

        private void OnGameStart(OnCinematicFinish_EVENT data)
        {
            _eventGameCanStart?.Invoke();
        }
        
        private void PlayerFinishDialogue(OnFinishDialogue data)
        {
            if (data.ClientId != NetworkManager.Singleton.LocalClientId) return;
            
            _eventWaiting?.Invoke();
        }

        private void UpdateText(OnNewPlayerFinish_EVENT data)
        {
            _playerAlreadyReadyText.gameObject.SetActive(true);
            
            _playerAlreadyReadyText.text = data.PlayerAlreadyFinished.Count + "/" + data.MaxPlayerExpected;
        }
    }
}