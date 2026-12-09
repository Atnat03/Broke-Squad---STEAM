using System;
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
        private FixedString32Bytes _keyEventVFX = "ELECTRIC_ADD_VFX";
        
        [SerializeField] private float _startPercentValue = 100;
        [SerializeField, Tooltip("En %")] private float _electricNeededToUse = 10;
        [SerializeField] private string _keyEventCantUse = "CANT_USE_ELECTRIC";

        [Header("SFX")] 
        [SerializeField, SoundName] private string _sfxCharge;
        
        private float _maxPercentValue = 100;
        private float _currentPercentValue;
        private bool _isInHand;
        protected override void SetModule() => _currentPercentValue = _startPercentValue;
        
        public bool CheckCondition()
        {
            bool r = _currentPercentValue - _electricNeededToUse >= 0;
            
            if (!r)
            {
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
            
            Context.NotifyStateChanged(this);
        }

        protected override void OnComeInHand()
        {
            _isInHand = true;
            if (!Context.Inventory.IsServer) return;

            SendUI(true, _currentPercentValue, -1);
        }

        public void DisableItemInHand()
        {
            _isInHand = false;
            if (!Context.Inventory.IsServer) return;

            SendUI(false, 0f, 0);
        }
        
        public bool AddEnergy(float amount)
        {
            if (amount <= 0f || _currentPercentValue >= _maxPercentValue || _currentPercentValue % 50 != 0)
                return false;

            _currentPercentValue = Mathf.Min(_currentPercentValue + amount, _maxPercentValue);

            if (_isInHand)
                SendUI(true, _currentPercentValue, 0);
            
            Context.SendEventToEveryone(new OnModuleDoAction_EVENT
            {
                ClientId = Context.Inventory.OwnerClientId,
                KeyEvent = _keyEventVFX,
                InstanceId = Context.Core.Instance.InstanceId
            });
            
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
        public void SetState(int value) => _currentPercentValue = Mathf.Clamp(value, 0, _maxPercentValue);
    }
}