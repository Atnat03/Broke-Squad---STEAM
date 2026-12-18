using System;
using Gameplay.UI;
using MyPrint;
using Unity.Collections;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class ElectricUseModule : ItemModule, ICondition, IServerAction, IReplicatedModule
    {
        public override string Emoji => "⚡";
        
        private FixedString32Bytes _keyEventUse = "ELECTRIC_USE_MODULE";
        private FixedString32Bytes _keyEventPile = "ELECTRIC_UPDATE_PILE";
        private FixedString128Bytes _keyEventAddNewPile = "ELECTRIC_ADD_PILE_POPUP";
        
        [SerializeField] private float _startPercentValue = 100;
        [SerializeField, Tooltip("En %")] private float _electricNeededToUse = 10;
        
        [Header("Popup")]
        [SerializeField] private string _keyEventCantUse = "CANT_USE_ELECTRIC";
        [SerializeField] string popupMessage = "You don't have battery !";
        [SerializeField] private Color popupColor = Color.softRed;
        [SerializeField] private float popupDuration = 1f;
        [SerializeField] private int priority = 5;

        [Header("SFX")] 
        [SerializeField, SoundName] private string _sfxCharge;
        
        private float _maxPercentValue = 100;
        private float _currentPercentValue;
        private bool _isInHand;
        
        protected override void SetModule()
        {
            _currentPercentValue = _startPercentValue;
        }
        
        public bool CheckCondition()
        {
            bool r = _currentPercentValue - _electricNeededToUse >= 0;
            
            if (!r)
            {
                Context.Inventory.InvokeEvent(new OnShowPopupInfo_EVENT()
                {
                    KeyEvent = _keyEventCantUse,
                    Message = popupMessage,
                    ColorBackground =  popupColor,
                    Duration = popupDuration,
                    Priority = priority
                });
                
                Context.SendEventTo(Context.Inventory.OwnerClientId, new OnModuleDoAction_EVENT
                {
                    KeyEvent = _keyEventCantUse,
                });
            }

            return r;
        }

        public void UseItem()
        {
            if (!CheckCondition()) return;
            
            _currentPercentValue -= _electricNeededToUse;
            
            if(Context.Inventory.IsItemInHand(Context.Core.Instance))
            {
                Context.SendEventTo(Context.Inventory.OwnerClientId, new OnModuleDoAction_EVENT
                {
                    ClientId = Context.Inventory.OwnerClientId,
                    KeyEvent = _keyEventUse,
                    ValueB = CheckCondition(),
                    ValueF = _currentPercentValue,
                    ValueI = 0,
                    ValueS = _sfxCharge
                });
            }
            
            SendHasPileView(_currentPercentValue > 0);
            
            Context.NotifyStateChanged(this);
        }

        protected override void OnComeInHand()
        {
            ABPrint.Print("OnComeinHand", ABColor.White);
            _isInHand = true;
            if (!Context.Inventory.IsServer) return;
            

            SendUI(true, _currentPercentValue, -1);
            SendHasPileView(_currentPercentValue > 0);
        }

        public void DisableItemInHand()
        {
            _isInHand = false;
            if (!Context.Inventory.IsServer) return;

            SendUI(false, 0f, 0);
        }
        
        public bool AddEnergy(float amount)
        {
            if (amount <= 0f || _currentPercentValue + amount > _maxPercentValue)
                return false;

            _currentPercentValue = Mathf.Min(_currentPercentValue + amount, _maxPercentValue);

            SendHasPileView(_currentPercentValue > 0);

            Context.SendEventTo(Context.Inventory.OwnerClientId, new OnModuleDoAction_EVENT
            {
                ClientId = Context.Inventory.OwnerClientId,
                KeyEvent = _keyEventAddNewPile
            });
            
            Context.Inventory.InvokeEvent(new OnShowPopupInfo_EVENT()
            {
                KeyEvent = _keyEventAddNewPile,
                Message = "Battery inserted",
                ColorBackground =  Color.softYellow,
                Duration = 1,
                Priority = 3
            });
            
            if (_isInHand)
                SendUI(true, _currentPercentValue, 0);
            
            return true;
        }
        
        private void SendUI(bool visible, float value, int snapFlag)
        {
            Context.SendEventTo(Context.Inventory.OwnerClientId, new OnModuleDoAction_EVENT
            {
                ClientId = Context.Inventory.OwnerClientId,
                KeyEvent = _keyEventUse,
                ValueB = visible,
                ValueF = value,
                ValueI = snapFlag
            });
        }

        public void ServerExecute(OnModuleDoAction_EVENT data) => UseItem();
        
        public int GetState() => (int)_currentPercentValue;

        public void SetState(int value)
        {
            _currentPercentValue = Mathf.Clamp(value, 0, _maxPercentValue);

            SendHasPileView(_currentPercentValue > 0);
        }

        private void SendHasPileView(bool state)
        {
            if (Context == null) return;

            ulong instanceId;
            ulong clientId = 0;

            if (Context.IsHold)
            {
                if (Context.Core?.Instance == null || Context.Inventory == null) return;
                instanceId = Context.Core.Instance.InstanceId;
                clientId = Context.Inventory.OwnerClientId;
            }
            else
            {
                if (Context.Pickup?.Instance == null) return;
                instanceId = Context.Pickup.Instance.InstanceId;
            }

            var e = new OnModuleDoAction_EVENT
            {
                ClientId = clientId,
                KeyEvent = _keyEventPile,
                InstanceId = instanceId,
                ValueB = state
            };

            if (Context.IsHold) Context.SendEventToEveryone(e);
            else Context.SendEventToEveryoneNotHold(e);
        }

        public void SetCorrectVisual()
        {
            SendHasPileView(_currentPercentValue > 0);
        }
    }
}