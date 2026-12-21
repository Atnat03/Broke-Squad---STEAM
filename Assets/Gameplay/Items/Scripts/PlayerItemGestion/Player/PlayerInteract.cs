    using System;
    using System.Collections;
    using Bus;
    using Gameplay.Controller;
    using Gameplay.LD;
    using Gameplay.UI;
    using MyPrint;
    using Unity.Netcode;
    using UnityEngine;

    namespace Gameplay.Items
    {
        public class PlayerInteract : NetworkBusListener
        {
            [Header("References")]
            [SerializeField] private PlayerCamera _playerCamera;
            [SerializeField] private PlayerInput _playerInput;
            [SerializeField] private PlayerController _playerController;
            [SerializeField] private PlayerInventory _playerInventory;
            
            [Header("World Settings")]
            [SerializeField] private Camera _camera;
            [SerializeField] private LayerMask _interactableMask;
            [SerializeField] private LayerMask _obstacleMask;

            [Header("Interact Calculs")] 
            [SerializeField] private bool _gizmoDebug = false;
            [SerializeField] private float _maxDistanceToInteract = 2f;
            [SerializeField] private Transform _centerBody;
            [SerializeField] private float _maxDistanceToKeepHolding = 2.5f;
            private Vector3 _intersectionInteractPoint;
            
            private IInteractable _currentHoverInteractable = null;
            private IHoldInteractable _heldInteractable;
            private Component _heldComponent;

            public Action<bool, Tooltip> OnTooltipChange;
            private string _lastHeldTooltip;

            public Action<IHoldInteractable> OnInteractOnObject;
            public bool HasInteractionTarget => _heldInteractable != null || (_playerCamera != null && _playerCamera.HasOverride) || (_currentHoverInteractable != null && _currentHoverInteractable is not Seat);
            
            private float _blockedUntil;
            private bool CanInteract => Time.unscaledTime >= _blockedUntil;
            
            private static bool IsAlive(object o) => o is UnityEngine.Object u ? u != null : o != null;
            
            Vector3 origin;
            Vector3 direction;
            Vector3 center;
            
            #region Network Start
            
            public override void OnNetworkSpawn()
            {
                if(IsOwner)
                {
                    _playerInput.OnInteractInput += TryToInteract;
                    _playerInput.OnInteractInputCanceled += ReleaseHold;
                    _playerInput.OnStartLeftInput += TryToInteractWithLeftCLick;
                    _playerInput.OnEndLeftInput += TryToStopInteractWithLeftCLick;
                }
            }
            
            public override void OnNetworkDespawn()
            {
                if(IsOwner)
                {
                    _playerInput.OnInteractInput -= TryToInteract;
                    _playerInput.OnInteractInputCanceled -= ReleaseHold;
                    _playerInput.OnStartLeftInput -= TryToInteractWithLeftCLick;
                    _playerInput.OnEndLeftInput -= TryToStopInteractWithLeftCLick;
                    ReleaseHold();
                }
            }
            
            #endregion
            
            // Activate / Desactivate the outline of the IInteractable that we're aiming to
            private void Update()
            {
                if (!IsOwner || _camera == null) return;

                if (_heldInteractable != null && !IsAlive(_heldInteractable))
                {
                    _heldInteractable = null;
                    _heldComponent = null;
                }
                if (_currentHoverInteractable != null && !IsAlive(_currentHoverInteractable))
                {
                    _currentHoverInteractable = null;
                    OnTooltipChange?.Invoke(false, new Tooltip { Message = string.Empty, Icon = null });
                }
                
                if (!CanInteract) return;
                
                if (_heldInteractable != null)
                {
                    if (IsHeldTooFar()) { ReleaseHold(); return; }
                    
                    if (_heldInteractable is IInteractable held)
                    {
                        Tooltip t = held.GetTooltip(null);
                        if (t.Message != _lastHeldTooltip)
                        {
                            _lastHeldTooltip = t.Message;
                            OnTooltipChange?.Invoke(!string.IsNullOrEmpty(t.Message), t);
                        }
                    }
                    return;
                }
                _lastHeldTooltip = null;
                IInteractable target = (_playerCamera != null && _playerCamera.HasOverride) ? null : GetAimingInteractable();

                if (target == _currentHoverInteractable)
                    return;

                if (_currentHoverInteractable != null)
                {
                    _currentHoverInteractable.SetOutline(new StartOutliningData
                    {
                        State = false,
                        Inventory = null
                    });

                    OnTooltipChange?.Invoke(false, new Tooltip
                    {
                        Message = string.Empty,
                        Icon = null
                    });
                }

                _currentHoverInteractable = target;

                if (_currentHoverInteractable == null)
                    return;

                _currentHoverInteractable.SetOutline(new StartOutliningData
                {
                    State = true,
                    Inventory = _playerInventory
                });

                ItemModule[] modules = null;

                ItemInstance currentItem = _playerInventory.GetCurrentItemInHand();

                if (currentItem != null)
                    modules = currentItem.GetAllModules();

                Tooltip data = _currentHoverInteractable.GetTooltip(modules);

                OnTooltipChange?.Invoke(!string.IsNullOrEmpty(data.Message), data);
            }

            private bool IsHeldTooFar()
            {
                if (_heldComponent == null)
                    return true;

                Vector3 origin = _camera.transform.position;
                Vector3 closest;
                
                if (_heldComponent.TryGetComponent(out Collider col))
                {
                    closest = col.ClosestPoint(origin);
                }
                else
                {
                    closest = _heldComponent.transform.position;
                }
                return (closest - origin).sqrMagnitude > _maxDistanceToKeepHolding * _maxDistanceToKeepHolding;
            }

            private IInteractable GetAimingInteractable()
            {
                int rayMask = _interactableMask | _obstacleMask;
                
                if (Physics.Raycast(_camera.transform.position, _camera.transform.forward,
                        out RaycastHit hit, GetDistanceToInteract(), rayMask, QueryTriggerInteraction.Collide))
                {
                    if (hit.collider.TryGetComponent(out IInteractable interact))
                    {
                        return interact;
                    }
                }

                return null;
            }
            
            private float GetDistanceToInteract()
            {
                origin = _camera.transform.position;
                direction = _camera.transform.forward.normalized;
                center = _centerBody.position;

                float radius = _maxDistanceToInteract;

                Vector3 offset = origin - center;

                float b = Vector3.Dot(direction, offset);
                float c = offset.sqrMagnitude - radius * radius;

                float delta = b * b - c;

                if(_gizmoDebug)
                    Debug.DrawRay(origin, direction * radius, Color.blue, 0.1f);

                if (delta < 0)
                {
                    if(_gizmoDebug)
                        Debug.DrawRay(origin, direction * radius, Color.red, 0.1f);
                    return 0f;
                }

                float sqrtDelta = Mathf.Sqrt(delta);

                float t1 = -b - sqrtDelta;
                float t2 = -b + sqrtDelta;

                float t = t1 >= 0f ? t1 : t2;

                if (t < 0f)
                    return 0f;

                Vector3 intersection = origin + direction * t;

                if(_gizmoDebug)
                {
                    Debug.DrawRay(origin, direction * t, Color.blue, 0.1f);
                    Debug.DrawLine(center, intersection, Color.green, 0.1f);
                }
                
                return t;
            }

            private void OnDrawGizmosSelected()
            {
                if (_centerBody == null)
                    return;

                if(!_gizmoDebug) return;
                
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_centerBody.position, _maxDistanceToInteract);
            }

            private void TryToInteractWithLeftCLick()
            {
                if (_playerInventory.GetCurrentItemInHand() == null || _playerInventory.GetCurrentItemInHand().FirstActionList.Count == 0) TryToInteract();
            }
            
            private void TryToStopInteractWithLeftCLick()
            {
                if (_playerInventory.GetCurrentItemInHand() == null || _playerInventory.GetCurrentItemInHand().FirstActionList.Count == 0) ReleaseHold();
            }
            
            // When press E => check if they're an IInteractable in front of us then Interact with it is there is
            private void TryToInteract()
            {
                if (!CanInteract) return;
                
                if (_playerCamera != null && _playerCamera.HasOverride)
                {
                    _playerCamera.ReleaseOverride();
                    InvokeEvent(new OnKeyHole_EVENT{wentIn = false});
                    return;
                }
                
                IInteractable target = IsAlive(_currentHoverInteractable) ? _currentHoverInteractable : GetAimingInteractable();
                if (target == null)
                    return;
                
                if (target is IHoldInteractable hold)
                {
                    _heldInteractable = hold;
                    _heldComponent = hold as Component;
                    hold.HoldStart(OwnerClientId);
                    
                    OnInteractOnObject?.Invoke(hold);
                }
                else
                {
                    target.Interact(OwnerClientId);
                }
            }

            private void ReleaseHold()
            {
                if (_heldInteractable == null) return;
                if (IsAlive(_heldInteractable))
                    _heldInteractable.HoldEnd(OwnerClientId);
                _heldInteractable = null;
                _heldComponent = null;
            }

            public void ClearInteraction()
            {
                ReleaseHold();
                if (IsAlive(_currentHoverInteractable))
                    _currentHoverInteractable.SetOutline(new StartOutliningData { State = false, Inventory = null });

                OnTooltipChange?.Invoke(false, new Tooltip { Message = string.Empty, Icon = null });
                _lastHeldTooltip = null;
                _currentHoverInteractable = null;
                _blockedUntil = Time.unscaledTime + 0.5f;
            }
            
            public void ResetInteractionState()
            {
                if (_heldInteractable != null && IsAlive(_heldInteractable))
                {
                    try { _heldInteractable.HoldEnd(OwnerClientId); }
                    catch (Exception e) { Debug.LogException(e); }
                }
                _heldInteractable = null;
                _heldComponent = null;

                if (_currentHoverInteractable != null && IsAlive(_currentHoverInteractable))
                {
                    try
                    {
                        _currentHoverInteractable.SetOutline(new StartOutliningData { State = false, Inventory = null });
                    }
                    catch (Exception e) { Debug.LogException(e); }
                }
                _currentHoverInteractable = null;

                if (_playerCamera != null && _playerCamera.HasOverride)
                    _playerCamera.ReleaseOverride();

                _lastHeldTooltip = null;
                _blockedUntil = 0f;

                OnTooltipChange?.Invoke(false, new Tooltip { Message = string.Empty, Icon = null });
            }
        }
    }