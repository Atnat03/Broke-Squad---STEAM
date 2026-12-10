
using System.Collections;
using Bus;
using MyPrint;
using UnityEngine;

namespace Gameplay.Items
{
    public class ModuleFeedbackView : MonoBusListener
    {
        [SerializeField] private string _keyEvent;
        [SerializeField] private GameObject _objectToActivateOrNot;

        private void OnEnable()
        {
            ListenToEvent<OnModuleDoAction_EVENT>(ApplyFeedback);
        }

        private ItemInstance GetItemInstance()
        {
            ItemPickup pickup = transform.root.GetComponentInChildren<ItemPickup>();

            if (pickup != null)
                return pickup.Instance;

            ItemCore core = transform.root.GetComponentInChildren<ItemCore>();

            if (core != null)
                return core.Instance;

            return null;
        }

        private void ApplyFeedback(OnModuleDoAction_EVENT data)
        {
            if (data.KeyEvent.Value != _keyEvent)
                return;

            ItemInstance instance = GetItemInstance();
            
            if (instance == null)
                return;
            
            if (data.InstanceId != instance.InstanceId)
                return;
            
            _objectToActivateOrNot?.SetActive(data.ValueB);
            
            InvokeEvent(new OnPlaySoundEvent
            {
                SoundName = data.ValueS.Value,
                Position = transform.position,
            });
        }
    }
}
