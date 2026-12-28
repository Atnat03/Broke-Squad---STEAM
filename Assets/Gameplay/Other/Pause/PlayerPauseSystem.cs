using Bus;
using Gameplay.Controller;
using MyPrint;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;


namespace Gameplay.Other
{
    public class PlayerPauseSystem :  MonoBusListener
    {
        [SerializeField] private PlayerSetUpBridge _bridge;
        
        [Header("UI")]
        [SerializeField] private GameObject _uiPause;
        [SerializeField] private GameObject _uiSettingsPause;
        
        private static bool _isPause;
        public static bool Paused => _isPause;
        
        public void Start()
        {
            _bridge.PlayerInput.OnPause += UpdatePause;
                
            _uiPause.gameObject.SetActive(false);
            _uiSettingsPause.gameObject.SetActive(false);
        }

        private void UpdatePause()
        {
            _isPause = !_isPause;
            
            _uiPause.gameObject.SetActive(_isPause);
            if(!_isPause) _uiSettingsPause.gameObject.SetActive(false);
            
            Cursor.visible = !_isPause;
            Cursor.lockState = !_isPause ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = _isPause;

            _bridge.PlayerController.SetInputEnabled(!_isPause);
        }
        
        public void TogglePause() => UpdatePause();
    }
}