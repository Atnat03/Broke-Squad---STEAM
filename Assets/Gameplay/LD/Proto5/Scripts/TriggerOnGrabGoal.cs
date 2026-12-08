using Bus;
using Gameplay.Items;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.LD.Proto5.Scripts
{
    public class TriggerOnGrabGoal : NetworkBusListener
    {
        [SerializeField] private UnityEvent _eventWhenTrigger;
        
        private void OnEnable()
        {
            ListenToEvent<OnGrabGoal_EVENT>(TriggerEvents);
        }

        private void TriggerEvents(OnGrabGoal_EVENT e)
        {
            if (!IsServer) return;

            ReplicateTriggerEventRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void ReplicateTriggerEventRpc()
        {
            _eventWhenTrigger?.Invoke();
        }
    }
}