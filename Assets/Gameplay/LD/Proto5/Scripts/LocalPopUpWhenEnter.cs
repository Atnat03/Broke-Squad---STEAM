using Bus;
using Gameplay.Controller;
using Gameplay.Items;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD.Proto5.Scripts
{
    public class LocalPopUpWhenEnter : NetworkBusListener
    {
        [SerializeField] private string _keyEvent;
        [SerializeField] private bool _triggerEveryTime = false;
        private bool _alreadyTrigger;

        public void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out PlayerController playerController))
                return;

            if (!playerController.IsOwner)
                return;

            if (_alreadyTrigger)
            {
                if (!_triggerEveryTime) return;
            }
            
            InvokeEvent(new OnModuleDoAction_EVENT
            {
                KeyEvent = _keyEvent,
            });

            _alreadyTrigger = true;
        }
    }
}