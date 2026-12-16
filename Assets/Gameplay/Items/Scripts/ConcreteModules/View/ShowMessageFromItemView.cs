using System;
using Bus;
using MyPrint;
using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.Items
{
    public class ShowMessageFromItemView : MonoBusListener
    {
        [Header("Keys events")]
        [SerializeField] private string _keyEventAppear = "APPEAR_MESSAGE_DEBUG";
        [SerializeField] private string _keyEventDisappear = "DISAPPEAR_MESSAGE_DEBUG";

        [Header("Events")] 
        [SerializeField] private UnityEvent _appearEvent;
        [SerializeField] private UnityEvent _disappearEvent;
        
        private void OnEnable()
        {
            ListenToEvent<OnModuleDoAction_EVENT>(UpdateMessage);
        }

        private void UpdateMessage(OnModuleDoAction_EVENT data)
        {
            if (data.KeyEvent == _keyEventAppear)
            {
                _appearEvent.Invoke();
            }
            
            if(data.KeyEvent == _keyEventDisappear)
            {
                _disappearEvent.Invoke();
            }
        }
    }
}