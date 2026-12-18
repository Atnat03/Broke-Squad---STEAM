using System.Collections;
using Bus;
using Gameplay.Items;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay.UI
{
    public struct OnShowPopupInfo_EVENT
    {
        public FixedString128Bytes KeyEvent;
        public FixedString128Bytes Message;
        public Color32 ColorBackground;
        public int Priority;
        public float Duration;
    }
    
    public class PopupView : MonoBusListener
    {
        [SerializeField] private GameObject popUpPrefab;
        private GameObject _currentPopup;
        private string _currentKeyPopup;
        private int _currentPriority;
        private Coroutine _coroutine;
        
        void OnEnable()
        {
            ListenToEvent<OnShowPopupInfo_EVENT>(TryCreatePopup);
        }

        private void TryCreatePopup(OnShowPopupInfo_EVENT data)
        {
            if (data.KeyEvent == _currentKeyPopup) return;
            if(_currentPriority > data.Priority) return;
            if(popUpPrefab == null) return;

            CloseCurrentPopup();
            SpawnPopup(data);
        }

        private void CloseCurrentPopup()
        {
            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }

            if (_currentPopup != null)
            {
                var objectToDestroy = _currentPopup;
                objectToDestroy.GetComponent<Animator>().SetTrigger("CloseAnim");
                Destroy(objectToDestroy, 1);
                _currentPopup = null;
            }

            _currentKeyPopup = "";
            _currentPriority = int.MinValue;
        }

        private void SpawnPopup(OnShowPopupInfo_EVENT data)
        {
            _currentPopup = Instantiate(popUpPrefab, transform);
            _currentKeyPopup = data.KeyEvent.ToString();
            _currentPriority = data.Priority;
            _currentPopup.GetComponentInChildren<TextMeshProUGUI>().text = data.Message.ToString();
            _currentPopup.GetComponentInChildren<Image>().color = data.ColorBackground;
            _coroutine = StartCoroutine(PopupCooldown(data.Duration));
        }
        
        IEnumerator PopupCooldown(float duration)
        {
            yield return new WaitForSeconds(duration);
            CloseCurrentPopup();
        }
    }
}