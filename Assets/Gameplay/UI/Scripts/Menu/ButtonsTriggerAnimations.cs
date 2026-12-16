using System.Collections;
using Bus;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gameplay.UI
{
    public class ButtonsTriggerAnimations : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private UnityEvent _eventOn;
        [SerializeField] private UnityEvent _eventOff;
        [SerializeField] private Animator _mainAnimator;
        [SerializeField] private GameObject _onMouseDown;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _eventOn?.Invoke();
            _mainAnimator.enabled = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _eventOff?.Invoke();
            StartCoroutine(WaitBeforeEnableMainAnimator());
        }

        IEnumerator WaitBeforeEnableMainAnimator()
        {
            yield return new WaitForSeconds(0.25f);
            _mainAnimator.enabled = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _onMouseDown?.SetActive(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _onMouseDown?.SetActive(false);
        }
    }
}