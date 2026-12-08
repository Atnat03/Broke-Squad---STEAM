using System.Collections.Generic;
using Bus;
using Gameplay.Items;
using MyPrint;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gameplay.Other.Cheats.Scripts
{
    public class PlayerInteractCheat : NetworkBusListener
    {
        [SerializeField] private PlayerInteract _playerInteract;
        [SerializeField] private GameObject _onCheatInfo;
        private bool _isInCheatMode = false;
        
        private float _interactStep = 0.2f;
        private float _elapsedTime = 0f;
        
        private List<IHoldInteractable> _interactableList = new List<IHoldInteractable>();
        
        private Player _playerInputs;

        void Awake()
        {
            _onCheatInfo.SetActive(false);
        }
        
        public override void OnNetworkSpawn()
        {
            if(!IsOwner) return;
            
            _playerInputs = new Player();

            _playerInputs.Enable();
            _playerInputs.Cheats.AlwaysInteract.performed += SetCheatMode;

            _playerInteract.OnInteractOnObject += AddInteractObject;
        }

        private void SetCheatMode(InputAction.CallbackContext obj)
        {
            if(!IsOwner) return;
            
            _isInCheatMode = !_isInCheatMode;
            
            _onCheatInfo.SetActive(_isInCheatMode);

            if (!_isInCheatMode)
            {
                foreach (var interactable in _interactableList)
                {
                    interactable?.HoldEnd(OwnerClientId);
                }
                
                _interactableList.Clear();
            }
            else
            {
                _interactableList = new List<IHoldInteractable>();
                _elapsedTime = _interactStep;
            }
        }

        private void AddInteractObject(IHoldInteractable obj)
        {
            if (!IsOwner) return;
            
            if (!_isInCheatMode) return;
            
            if (_interactableList.Contains(obj)) return;
            
            _interactableList.Add(obj);
        }

        void Update()
        {
            if (!_isInCheatMode || !IsOwner) return;

            if (_elapsedTime > 0)
            {
                _elapsedTime -= Time.deltaTime;

                if (_elapsedTime <= 0)
                {
                    InteractOnAll();
                    _elapsedTime = _interactStep;
                }
            }
        }

        void InteractOnAll()
        {
            ABPrint.Print("Count : " + _interactableList.Count, ABColor.Pink);
            
            foreach (var interactable in _interactableList)
            {
                interactable?.HoldStart(OwnerClientId);
            }
        }
    }
}