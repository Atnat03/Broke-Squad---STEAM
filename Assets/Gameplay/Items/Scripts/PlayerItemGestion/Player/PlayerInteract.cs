    using System;
    using Bus;
    using Gameplay.Controller;
    using MyPrint;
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
                if (_heldInteractable != null)
                {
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
                Vector3 originBody = _centerBody.position;
                Vector3 direction = _camera.transform.forward;
                Vector3 originCamera = _camera.transform.position;
                
                Vector3 crossVec1 = Vector3.Cross(originCamera,originBody);
                Vector3 crossVec2 = Vector3.Cross(direction,originBody);
                
                float s = Vector3.Dot(crossVec1, crossVec2) / _maxDistanceToInteract;
                
                Vector3 intersection = originCamera + direction * s;
                
                Debug.DrawRay(originCamera, direction * _maxDistanceToInteract, Color.blue, 0.1f);
                Debug.DrawLine(originCamera, originBody, Color.green, 0.1f);
                Debug.DrawLine(originCamera, intersection, Color.yellow, 0.1f);
                Debug.DrawLine(originBody, intersection, Color.red, 0.1f);
                Debug.DrawRay(intersection, Vector3.up * 0.2f, Color.magenta, 0.1f);
                
                return intersection.magnitude;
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
                if (_playerCamera != null && _playerCamera.HasOverride)
                {
                    _playerCamera.ReleaseOverride();
                    return;
                }
                
                IInteractable target = _currentHoverInteractable ?? GetAimingInteractable();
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
                _heldInteractable.HoldEnd(OwnerClientId);
                _heldInteractable = null;
                _heldComponent = null;
            }
        }
    }