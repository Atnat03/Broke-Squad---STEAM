using System;
using System.Collections;
using Bus;
using Gameplay.Other;
using MyPrint;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gameplay.UI
{
    public class GameEndView : MonoBusListener
    {
        [Header("UI")]
        [SerializeField] private GameObject _popup;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _moneyText;
        [SerializeField] private Button _leaveButton;

        [Header("Money")] 
        [SerializeField] private float _filingTextSpeed = 5f;
        private bool _canUpdateMoney;
        private int _targetMoneyValue;
        private int _currentDisplayMoney;
        
        private bool _leaving;

        private void Awake()
        {
            _popup.SetActive(false);
            _leaveButton.onClick.AddListener(LeaveGame);
            ListenToEvent<OnGameEnded_EVENT>(ShowPopup);
        }

        private void OnEnable()
        {
            var networkManager = NetworkManager.Singleton;
            
            if (networkManager != null && networkManager.IsClient && !networkManager.IsServer) networkManager.OnClientDisconnectCallback += OnDisconnected;

            MissionReport.OnFinishPrintingReport += UpdateMoneyText;
        }
        

        private void OnDisable()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisconnected;
        }

        private void ShowPopup(OnGameEnded_EVENT data)
        {
            _titleText.text = data.Win ? "You win!" : "You lose";
            
            _moneyText.text = "";
            _targetMoneyValue = data.TotalMoney;
            
            _popup.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisconnected(ulong clientId)
        {
            if (clientId == NetworkManager.Singleton.LocalClientId) LeaveGame();
        }

        private void LeaveGame()
        {
            if (_leaving) return;
            _leaving = true;

            var networkManager = NetworkManager.Singleton;
            if (networkManager != null)
            {
                networkManager.OnClientDisconnectCallback -= OnDisconnected;
                networkManager.Shutdown();
            }

            SceneManager.LoadScene("HUB");
        }
        
        private void UpdateMoneyText()
        {
            _currentDisplayMoney = 0;
            _canUpdateMoney = true;
        }

        private void Update()
        {
            if (_canUpdateMoney)
            {
                _currentDisplayMoney = (int)Mathf.MoveTowards(_currentDisplayMoney, _targetMoneyValue, _filingTextSpeed * Time.deltaTime);
                
                _moneyText.text = "You win " + _currentDisplayMoney + " $";
                
                if (Mathf.Approximately(_currentDisplayMoney, _targetMoneyValue))
                {
                    _canUpdateMoney = false;
                }
            }
        }
    }
}