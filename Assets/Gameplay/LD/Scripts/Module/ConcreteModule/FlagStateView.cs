using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

namespace Gameplay.LD
{
    public class FlagStateView : LDElementModule
    {
        [SerializeField] private LDFlag _flag = LDFlag.Active;
        [SerializeField] private UnityEvent _onSet;
        [SerializeField] private UnityEvent _onCleared;
        
        [Header("Sfx")]
        [SerializeField, SoundName] private string _setSfx;
        [SerializeField, SoundName] private string _clearedSfx;

        private bool _state;

        protected override void OnInitialize()
        {
            _state = Context.HasFlag(_flag);
            Apply(_state);
            Context.OnFlagChanged += OnFlagsChanged;
        }

        private void OnFlagsChanged(LDFlag flags)
        {
            bool state = (flags & _flag) != 0;
            if (state == _state) return;
            _state = state;
            Apply(state);
        }

        private void Apply(bool state)
        {
            string sfxName;
            
            if (state)
            {
                _onSet.Invoke();
                
                sfxName = _setSfx;
            }
            else
            {
                _onCleared.Invoke();
                sfxName = _clearedSfx;
            }
            
            InvokeEvent(new OnPlaySoundEvent
            {
                SoundName = sfxName,
                Position = transform.position,
            });
        }
    }
}