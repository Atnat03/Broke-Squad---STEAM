using Bus;
using Network.HUB;
using TMPro;
using UnityEngine;

namespace Gameplay.UI
{
    public class CinematicPlayerHavePass : MonoBusListener
    {
        [SerializeField] private TextMeshProUGUI _playerAlreadyReadyText;
        
        void OnEnable()
        {
            ListenToEvent<OnNewPlayerFinish>(UpdateText);
            _playerAlreadyReadyText.gameObject.SetActive(false);
        }

        private void UpdateText(OnNewPlayerFinish data)
        {
            _playerAlreadyReadyText.gameObject.SetActive(true);
            
            _playerAlreadyReadyText.text = data.PlayerAlreadyFinished.Count + "/" + data.MaxPlayerExpected;
        }
    }
}