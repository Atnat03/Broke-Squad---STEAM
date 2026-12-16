using System;
using System.Collections;
using Gameplay.LD;
using Gameplay.LD.Scripts;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class MeleeDamageModule : ActionModule, IServerAction, IFirstAction
    {
        public override string Emoji => "⚔️";
        
        [SerializeField] private float _range = 3f;
        [SerializeField] private float _damage = 10f;
        [SerializeField] private float _attackCooldown = 1f;
        [SerializeField] private float _offsetTimerTrigger = 0.5f;
        [SerializeField] private float _attackRange = 2;

        [Header("SFX")]
        [SerializeField, SoundName] private string _attackSound;
        [SerializeField, SoundName] private string _touchSound;
        [SerializeField] private float _offsetTimerDoTouchSound = 0.5f;
        
        private bool _isAttacking = false;
        private Coroutine _attackCoroutine;
        private Coroutine _offsetTriggerCoroutine;
        
        public ICondition Condition => ConditionParent;

        public void StartFirstAction()
        {
            if (!CanUse()) return;
            
            if (_isAttacking) return;
            
            _isAttacking = true;
            
            _attackCoroutine = Context.StartCoroutine(PerformAttackRoutine());
            
            PlaySoundLocal(_attackSound);
            
            Transform cam = Context.Camera.transform;

            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, _attackRange, ~LayerMask.NameToLayer("Ignore Raycast"), QueryTriggerInteraction.Ignore))
            {
                PlaySoundLocal(_touchSound);
                
                if (hit.transform.TryGetComponent(out NetworkBehaviour n))
                {
                    Context.SendToServer(this, new OnModuleDoAction_EVENT
                    {
                        ClientId = Context.Inventory.OwnerClientId,
                        Target = n.NetworkObject
                    });
                    
                    ConsumeCondition(new OnModuleDoAction_EVENT());
                }
            }
        }

        IEnumerator PerformAttackRoutine()
        {
            yield return new WaitForSeconds(_attackCooldown);
            
            _isAttacking = false;
        }
        
        public void StopFirstAction() { }
                
        public void ServerExecute(OnModuleDoAction_EVENT data)
        {
            NetworkObject n = data.GetTarget();

            IDamageable d = n.GetComponent<IDamageable>();
            
            if (d == null)
            {
                d = n.GetComponentInChildren<IDamageable>();
            }

            if(d != null && _offsetTriggerCoroutine == null)
            {
                _offsetTriggerCoroutine = Context.StartCoroutine(PerformAttackOffset(d, data.ClientId));
            }
        }

        private IEnumerator PerformAttackOffset(IDamageable d, ulong idAttacker)
        {
            yield return new WaitForSeconds(_offsetTimerTrigger);
            
            d?.ApplyDamage(_damage, NetworkManager.Singleton.ConnectedClients[idAttacker].PlayerObject);

            _offsetTriggerCoroutine = null;
        }
        
        public void OnNotInHand()
        {
            ResetAttack();
        }

        public void OnThrow()
        {
            ResetAttack();
        }

        void ResetAttack()
        {
            Context.StopCoroutine(_attackCoroutine);
            _attackCoroutine = null;

            Context.StopCoroutine(_offsetTriggerCoroutine);
            _offsetTriggerCoroutine = null;
            
            _isAttacking = false;
        }

        private void PlaySoundLocal(string soundName, bool isInstant = false)
        {
            if (isInstant)
            {
                Context.Inventory.StartCoroutine(OffsetSoundRoutine(soundName));
                return;
            }
            
            Context.Inventory.InvokeEvent(new OnPlaySoundEvent
            {
                SoundName = soundName,
                Position = Context.Camera.transform.position,
            });
        }

        private IEnumerator OffsetSoundRoutine(string soundName)
        {
            yield return new WaitForSeconds(_offsetTimerDoTouchSound);
            PlaySoundLocal(soundName);
        }
    }
}