using System;
using Bus;
using Network.Connections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PlayerNetworkSetting : MonoBusListener
{
    [Header("Game code")]
    [SerializeField] private GameObject _gameCodeUI;
    [SerializeField] private TextMeshProUGUI _gameCodeText;
    
    [Header("Quit")]
    [SerializeField] private Button _quitButton;
    [SerializeField] private Button _popUpActivatedButton;
    [SerializeField] private Button _cancelQuitButton;
    [SerializeField] private GameObject _popUpSureToLeave;

    private void OnEnable()
    {
        _gameCodeText.text = RelayManager.LastJoinCode;
        
        _quitButton.onClick.AddListener(() => RelayManager.instance.LeaveGame());
        _cancelQuitButton.onClick.AddListener(() => _popUpSureToLeave.SetActive(false));
        _popUpActivatedButton.onClick.AddListener(() => _popUpSureToLeave.SetActive(true));
    }

    private void OnDisable()
    {
        _quitButton.onClick.RemoveAllListeners();
        _cancelQuitButton.onClick.RemoveAllListeners();
        _popUpActivatedButton.onClick.RemoveAllListeners();
    }
}
