using System;
using MyPrint;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gameplay.Controller
{
    public class PlayerInput : MonoBehaviour
    {
        [SerializeField] private PlayerController _controller;
        
        private bool Blocked => _controller != null && _controller.IsDown;
        
        private Player _playerInputs;
        
        public Action OnStartLeftInput;
        public Action OnStartRightInput;
        public Action OnEndLeftInput;
        public Action OnEndRightInput;

        public Action OnJumpInput;
        public Action OnJumpInputCanceled;

        public Action OnSprintInput;
        public Action OnSprintInputCanceled;

        public Action OnCrouchInput;
        public Action OnCrouchInputCanceled;
        
        public Action OnInteractInput;
        public Action OnInteractInputCanceled;
        public Action OnDropInput;
        public Action OnDropInputCanceled;
        
        public  Action OnLeanInput;
        public  Action OnLeanInputCanceled;

        public Action<int> OnMouseRoll;

        public Action<Vector2> OnMoveInput;
        public Action<Vector2> OnMouseMovement;

        public Action OnPinging;

        public Action OnStartDropEquipment;
        public Action OnEndDropEquipment;
        
        public Action OnStartShowOtherPlayer;
        public Action OnEndShowOtherPlayer;

        public Action OnStartShowEmoteWheel;
        public Action OnEndShowEmoteWheel;

        public Action OnActionInInventory;
        
        public Action<int> OnSelectedItemInInventory;
        
        public Action OnPause;
        public Action OnNextDialogue;
        
        private void Awake()
        {
            if (_controller == null) _controller = GetComponentInParent<PlayerController>();
            if (_controller == null)
                Debug.LogError($"PlayerInput on '{name}' has no PlayerController", this);
        }
        
        private void OnEnable()
        {
            if (_playerInputs == null)
                _playerInputs = new Player();

            _playerInputs.Enable();
            
            _playerInputs.Gameplay.LeftClick.performed += PerformLeftClick;
            _playerInputs.Gameplay.RightClick.performed += PerformRightClick;
            _playerInputs.Gameplay.LeftRelease.performed += PerformLeftRelease;
            _playerInputs.Gameplay.RightRelease.performed += PerformRightRelease;
            
            _playerInputs.Gameplay.Movement.performed += PerformMovement;
            _playerInputs.Gameplay.Movement.canceled += PerformMovement;
            
            _playerInputs.Gameplay.Jump.performed += PerformJump;
            _playerInputs.Gameplay.Jump.canceled += PerformJumpCanceled;
            
            _playerInputs.Gameplay.Sprint.performed += PerformSprint;
            _playerInputs.Gameplay.Sprint.canceled += PerformSprintCanceled;
            
            _playerInputs.Gameplay.Crouch.performed += PerformCrouch;
            _playerInputs.Gameplay.Crouch.canceled += PerformCrouchCanceled;
            
            _playerInputs.Gameplay.Interact.performed += PerformInteract;
            _playerInputs.Gameplay.Interact.canceled += PerformInteractCanceled;

            _playerInputs.Gameplay.Drop.performed += PerformDrop;
            _playerInputs.Gameplay.Drop.canceled += PerformCanceled;
            
            _playerInputs.Gameplay.Lean.performed += PerformLean;
            _playerInputs.Gameplay.Lean.canceled += PerformLeanCanceled;
            
            _playerInputs.Gameplay.MouseMovement.performed += PerformeMouseMovement;
            _playerInputs.Gameplay.MouseMovement.canceled += PerformeMouseMovement;

            _playerInputs.Gameplay.MouseRoll.performed += PerformMouseRoll;

            _playerInputs.Gameplay.Ping.performed += PerformPing;

            _playerInputs.Gameplay.EquimentDrop.performed += PerformStartDropEquipment;

            _playerInputs.Gameplay.ShowOtherPlayer.performed += PerformShowOtherPlayer;
            _playerInputs.Gameplay.ShowOtherPlayer.canceled += CancelShowOtherPlayer;
            
            _playerInputs.Gameplay.Pause.performed += PerformPause;

            _playerInputs.Gameplay.EmoteWheel.performed += PerformShowEmoteWheel;
            _playerInputs.Gameplay.EmoteWheel.canceled += CancelShowEmoteWheel;
            
            _playerInputs.Inventory.FirstItem.performed += PerformSelectFirstItem;
            _playerInputs.Inventory.SecondItem.performed += PerformSelectSecondItem;
            
            _playerInputs.Gameplay.ActionInInventory.performed += PerformActionInInventory;
            _playerInputs.UI.Next.performed += NextDialogue;
        }

        private void OnDisable()
        {
            _playerInputs.Gameplay.LeftClick.performed -= PerformLeftClick;
            _playerInputs.Gameplay.RightClick.performed -= PerformRightClick;
            _playerInputs.Gameplay.LeftRelease.performed -= PerformLeftRelease;
            _playerInputs.Gameplay.RightRelease.performed -= PerformRightRelease;
            
            _playerInputs.Gameplay.Movement.performed -= PerformMovement;
            _playerInputs.Gameplay.Movement.canceled -= PerformMovement;
            
            _playerInputs.Gameplay.Jump.performed -= PerformJump;
            _playerInputs.Gameplay.Jump.canceled -= PerformJumpCanceled;
            
            _playerInputs.Gameplay.Sprint.performed -= PerformSprint;
            _playerInputs.Gameplay.Sprint.canceled -= PerformSprintCanceled;
            
            _playerInputs.Gameplay.Crouch.performed -= PerformCrouch;
            _playerInputs.Gameplay.Crouch.canceled -= PerformCrouchCanceled;
            
            _playerInputs.Gameplay.Interact.performed -= PerformInteract;
            
            _playerInputs.Gameplay.MouseMovement.performed -= PerformeMouseMovement;
            _playerInputs.Gameplay.MouseMovement.canceled -= PerformeMouseMovement;
            
            _playerInputs.Gameplay.MouseRoll.performed -= PerformMouseRoll;
            
            _playerInputs.Gameplay.Ping.performed -= PerformPing;
            
            _playerInputs.Gameplay.EquimentDrop.performed -= PerformStartDropEquipment;

            _playerInputs.Gameplay.ShowOtherPlayer.performed -= PerformShowOtherPlayer;
            _playerInputs.Gameplay.ShowOtherPlayer.canceled -= CancelShowOtherPlayer;
            
            _playerInputs.Gameplay.ActionInInventory.performed -= PerformActionInInventory;
            
            _playerInputs.Gameplay.Pause.performed -= PerformPause;
            _playerInputs.UI.Next.performed -= NextDialogue;
            
            _playerInputs.Disable();
        }

        private void PerformLeftClick(InputAction.CallbackContext context)
        {
            if (Blocked) return;
            
            OnStartLeftInput?.Invoke();
        }

        private void PerformRightClick(InputAction.CallbackContext context)
        {
            if (Blocked) return;
            
            OnStartRightInput?.Invoke();
        }

        private void PerformLeftRelease(InputAction.CallbackContext context)
        {
            if (Blocked) return;
            
            OnEndLeftInput?.Invoke();
        }

        private void PerformRightRelease(InputAction.CallbackContext context)
        {
            if (Blocked) return;
            
            OnEndRightInput?.Invoke();
        }

        private void PerformMovement(InputAction.CallbackContext context)
        {
            Vector2 movement = context.ReadValue<Vector2>();

            OnMoveInput?.Invoke(movement);
        }

        private void PerformJump(InputAction.CallbackContext context)
        {
            OnJumpInput?.Invoke();
        }

        private void PerformJumpCanceled(InputAction.CallbackContext context)
        {
            OnJumpInputCanceled?.Invoke();
        }

        private void PerformSprint(InputAction.CallbackContext context)
        {
            OnSprintInput?.Invoke();
        }

        private void PerformSprintCanceled(InputAction.CallbackContext context)
        {
            OnSprintInputCanceled?.Invoke();
        }

        private void PerformCrouch(InputAction.CallbackContext context)
        {
            OnCrouchInput?.Invoke();
        }

        private void PerformCrouchCanceled(InputAction.CallbackContext context)
        {
            OnCrouchInputCanceled?.Invoke();
        }

        private void PerformInteract(InputAction.CallbackContext context)
        {
            if (Blocked) return;
            
            OnInteractInput?.Invoke();
        }

        private void PerformInteractCanceled(InputAction.CallbackContext context)
        {
            OnInteractInputCanceled?.Invoke();
        }
        
        private void PerformDrop(InputAction.CallbackContext obj)
        {
            OnDropInput?.Invoke();
        }
        
        private void PerformCanceled(InputAction.CallbackContext obj)
        {
            OnDropInputCanceled?.Invoke();
        }
        
        private void PerformeMouseMovement(InputAction.CallbackContext context)
        {
            OnMouseMovement?.Invoke(context.ReadValue<Vector2>());
        }

        private void PerformLean(InputAction.CallbackContext context)
        {
            OnLeanInput?.Invoke();
        }

        private void PerformLeanCanceled(InputAction.CallbackContext context)
        {
            OnLeanInputCanceled?.Invoke();
        }
        
        private void PerformMouseRoll(InputAction.CallbackContext obj)
        {
            float value = obj.ReadValue<float>();

            if (value > 0)
            {
                OnMouseRoll?.Invoke(-1);
            }
            else
            {
                OnMouseRoll?.Invoke(1);
            }
        }
        
        private void PerformPing(InputAction.CallbackContext obj)
        {
            OnPinging?.Invoke();
        }
        
        private void PerformStartDropEquipment(InputAction.CallbackContext obj)
        {
            OnStartDropEquipment?.Invoke();
        }
        
        private void PerformPause(InputAction.CallbackContext obj)
        {
            OnPause?.Invoke();
        }
        
        private void PerformShowOtherPlayer(InputAction.CallbackContext obj)
        {
            OnStartShowOtherPlayer?.Invoke();
        }
        
        private void CancelShowOtherPlayer(InputAction.CallbackContext obj)
        {
            OnEndShowOtherPlayer?.Invoke();
        }

        private void PerformShowEmoteWheel(InputAction.CallbackContext obj)
        {
            OnStartShowEmoteWheel?.Invoke();
        }
        
        private void CancelShowEmoteWheel(InputAction.CallbackContext obj)
        {
            OnEndShowEmoteWheel?.Invoke();
        }
        
        private void PerformActionInInventory(InputAction.CallbackContext obj)
        {
            OnActionInInventory?.Invoke();
        }
        
        private void PerformSelectSecondItem(InputAction.CallbackContext obj)
        {
            OnSelectedItemInInventory?.Invoke(1);
        }

        private void PerformSelectFirstItem(InputAction.CallbackContext obj)
        {
            OnSelectedItemInInventory?.Invoke(0);
        }

        private void NextDialogue(InputAction.CallbackContext obj)
        {
            OnNextDialogue?.Invoke();
        }
        
        private void OnDestroy() => _playerInputs.Dispose();
    }
}