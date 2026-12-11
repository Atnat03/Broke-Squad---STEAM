
using System;
using System.Collections;
using Gameplay.PlayerData;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.IA
{
    public struct AggroParam
    {
        public Transform Target;
    }
    
    [Serializable]
    public class AggroState_GUARD : BaseState_GUARD<AggroParam>
    {
        private Transform _target;
        public PlayerHealth PlayerHealth;

        [SerializeField] private float _bufferAttackForAnimation = 0.25f;
        
        //Attack
        private Coroutine _attackCoroutine;
        private bool IsAttacking { get; set; }
        private bool _wasInAttackRange = false;
        private float _elapsedTimePresAttack = 0f;
        
        public override void EnterState(AggroParam data)
        {
            _target = data.Target;

            PlayerHealth = GetPlayerHealth(_target);
            
            Brain.Motor.SetSpeed(Brain.CurrentSetting.AggroSpeed);
            Brain.Motor.SetTarget(_target.position);

            Brain.ResetLockDownTimer();

            Brain.OnAggroStateChangeServerRpc(true);
            
            _wasInAttackRange = false;
            _elapsedTimePresAttack = 0f;
        }
        
        public override void ExitState()
        {
            if (!Brain.IsServer) return;

            Brain.OnAggroStateChangeServerRpc(false);
        }

        public override void UpdateState()
        {
            bool stimulated = IsTargetClose() && WasRecentlyHit();
            
            Transform target = Brain.LineSight.PerformFindingPlayer(stimulated ? _target : null);
            
            if (!target || (PlayerHealth && PlayerHealth.IsDowned))
            {
                Brain.ChangeState<PatrolState_GUARD, PatrolParam>(new PatrolParam { IsAlerted = false });
                return;
            }
            
            _target = target;

            PlayerHealth = GetPlayerHealth(_target);

            Vector3 destination = Brain.LineSight.CanSeeTarget ? _target.position : Brain.LineSight.LastSeenPosition;

            Brain.Motor.SetTarget(destination - _transform.forward * (Brain.CurrentSetting.AttackRange * 0.5f));

            _transform.LookAt(_target);
            
            HandleAttack();
        }

        private bool IsTargetClose()
        {
            if (!_target) return false;
 
            float radius = Brain.CurrentSetting.AggroCloseRadius;
            return (_target.position - _transform.position).sqrMagnitude <= radius * radius;
        }
 
        private bool WasRecentlyHit()
        {
            return Brain.Health.TimeSinceLastDamage <= Brain.CurrentSetting.AggroDamageMemory;
        }

        public void UpdateSetting()
        {
            Brain.Motor.SetSpeed(Brain.CurrentSetting.AggroSpeed);
        }
        
        #region Attack

        private void HandleAttack()
        {
            if (!_target || !PlayerHealth) return;

            float attackRange = Brain.CurrentSetting.AttackRange;

            bool isInRangeToAttack = (_transform.position - _target.position).sqrMagnitude <= attackRange * attackRange;

            if (!isInRangeToAttack)
            {
                _wasInAttackRange = false;
                _elapsedTimePresAttack = 0f;
                return;
            }

            if (!_wasInAttackRange)
            {
                _elapsedTimePresAttack = 0f;
                _wasInAttackRange = true;
            }

            if (_elapsedTimePresAttack < Brain.CurrentSetting.PresAttackCooldown)
            {
                _elapsedTimePresAttack += Time.deltaTime;
                return;
            }

            if (_attackCoroutine == null && !IsAttacking && !Brain.Health.IsStun)
            {
                _attackCoroutine = Brain.StartCoroutine(AttackRoutine());
            }
        }

        IEnumerator AttackRoutine()
        {
            if (!_target || !PlayerHealth)
            {
                _attackCoroutine = null;
                yield break;
            }

            float attackRange = Brain.CurrentSetting.AttackRange;

            bool isInRange = (_transform.position - _target.position).sqrMagnitude <= attackRange * attackRange;

            if (!isInRange)
            {
                _attackCoroutine = null;
                yield break;
            }

            IsAttacking = true;
            Brain.Motor.StopAgent(true);

            Brain.StartCoroutine(PerformAttack());
            
            yield return new WaitForSeconds(Brain.CurrentSetting.AttackCooldown);

            IsAttacking = false;
            Brain.Motor.StopAgent(false);

            _attackCoroutine = null;
        }

        private IEnumerator PerformAttack()
        {
            if (!_target || !PlayerHealth)
                yield break;
            
            Brain.ReplicateAttackClientRpc();
            
            yield return new WaitForSeconds(_bufferAttackForAnimation);
            
            PlayerHealth.ApplyDamage(Brain.CurrentSetting.Damage, Brain.NetworkObject);
        }

        private PlayerHealth GetPlayerHealth(Transform target)
        {
            PlayerHealth pH = null;
            
            foreach (Transform t in target)
            {
                if (t.TryGetComponent(out PlayerHealth health))
                {
                    pH = health;
                }
            }

            return pH;
        }
        
        #endregion
    }
}