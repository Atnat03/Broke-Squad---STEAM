using System;
using System.Collections;
using System.Collections.Generic;
using Bus;
using Gameplay.Items.PickingUp;
using Gameplay.Other.SuspiciousSound;
using MyPrint;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Gameplay.Items
{
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(NetworkTransform))]
    public class ItemPickup : NetworkBusListener, IInteractable
    {
        public static readonly HashSet<ItemPickup> VisionItems = new();
        public static event Action<ItemPickup> VisionItemAdded;
        public static event Action<ItemPickup> VisionItemRemoved;
        
        //Inspector
        [SerializeField] private SO_Item _itemData;
        [SerializeField] private bool _isKinematicStart = true;

        //Components
        private NetworkTransform _nt;
        private Rigidbody _rb;
        private BoxCollider _box;
        private Outline _outline;
        private GameObject _model;
        
        //States
        private ItemInstance _instance;
        private bool _canCollide;
        private readonly NetworkVariable<ulong> _networkInstanceId = new();
        [HideInInspector] public readonly NetworkVariable<ulong> ThrownBy = new(ulong.MaxValue);
        private Coroutine _bufferRoutine;
        
        //Saving for vision
        private bool _alreadySaving = false;
        public readonly NetworkVariable<bool> _isSaveForVision = new();
        public bool IsSaveForVision => _isSaveForVision.Value;
        
        //Hover
        private IHoverItemInfo _hoverInfo;

        //Properties
        public Outline outline => _outline;
        public ItemInstance Instance => _instance ??= new ItemInstance(_itemData);
        public Rigidbody RB => _rb;

        //Actions
        public Action OnCollide;

        private void Awake()
        {
            _outline = GetComponentInChildren<Outline>();
            
            _rb = GetComponent<Rigidbody>();
            _box = GetComponent<BoxCollider>();
            _nt = GetComponent<NetworkTransform>();
            
            _model = transform.GetChild(0).gameObject;
            
            _nt.InLocalSpace = true;
            _nt.SyncScaleX = false;
            _nt.SyncScaleY = false;
            _nt.SyncScaleZ = false;
            _nt.Interpolate = false;
            
            _hoverInfo = GetComponent<IHoverItemInfo>();
        }
        
        public override void OnNetworkSpawn()
        {
            _rb.isKinematic = _isKinematicStart;

            _isSaveForVision.OnValueChanged += ChangeLayerForModel;
            _alreadySaving = _isSaveForVision.Value;
            
            if (_isSaveForVision.Value)
                ChangeLayerForModel(false, true);

            if (_itemData.AlreadyOnVision)
                _isSaveForVision.Value = true;
            
            if (IsServer)
            {
                if (_instance == null)
                {
                    ABPrint.Print("Initialize cause no instance");
                    
                    ItemContext context = new ItemContext(this);
                    _instance = new ItemInstance(_itemData);
                    foreach (var module in Instance.AllModules())
                        module.Initialize(context);
                }

                _networkInstanceId.Value = _instance.InstanceId;
                
                SyncByteModulesToClients();

                _bufferRoutine = StartCoroutine(BufferCollision());

                if (_rb)
                {
                    _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    _rb.interpolation = RigidbodyInterpolation.None;
                }
            }
            else
            {
                _networkInstanceId.OnValueChanged += OnInstanceIdChanged;

                if (_networkInstanceId.Value != 0)
                    OnInstanceIdChanged(0, _networkInstanceId.Value);
            }
            
            if (ThrownBy.Value == NetworkManager.LocalClientId)
            {
                ThrowGhost.TryClaim(this);
            }
        }

        public override void OnNetworkPreDespawn()
        {
            _alreadySaving = false;
        }

        public void ChangeLayerForModel(bool previousValue, bool newValue)
        {
            if (!newValue) return;

            SetLayerRecursively(_model, LayerMask.NameToLayer("SaveForVision"));
            ApplyVisionColor(Instance.Data.VisionColor);

            if (VisionItems.Add(this))
                VisionItemAdded?.Invoke(this);
        }

        
        private void SetLayerRecursively(GameObject g, int layer)
        {
            g.layer = layer;

            foreach (Transform child in g.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        public override void OnNetworkDespawn()
        {
            _isSaveForVision.OnValueChanged -= ChangeLayerForModel;
            _networkInstanceId.OnValueChanged -= OnInstanceIdChanged;

            if (VisionItems.Remove(this))
                VisionItemRemoved?.Invoke(this);
            
            base.OnNetworkDespawn();
        }


        private void OnInstanceIdChanged(ulong previous, ulong current)
        {
            if (current == 0) return;

            Instance.SetInstanceId(current);
        }

        private IEnumerator BufferCollision()
        {
            _canCollide = false;

            yield return new WaitForSeconds(0.1f);

            _canCollide = true;
        }
        
        public void SetOutline(StartOutliningData data)
        {
            bool state = data.State;
            
            if (Instance.GetModule(typeof(NotGrabbableModule)) != null)
            {
                state = false;
            }
            
            if(outline)
                outline.enabled = state;

            if (_hoverInfo != null)
            {
                _hoverInfo.OnHoverUpdate(state);
            }

            if (!_alreadySaving && !_isSaveForVision.Value && IsSpawned)
            {
                _alreadySaving = true;
                AskForSaveForVisionRpc();
            }
        }

        [Rpc(SendTo.Server)]
        private void AskForSaveForVisionRpc()
        {
            _isSaveForVision.Value = true;
        }
        
        public void Interact(ulong clientId)
        {
            if (DetectNotGrabbable())
                return;

            if (NetworkObject == null || !NetworkObject.IsSpawned)
            {
                return;
            }

            InvokeEvent(new OnPickupItem_EVENT
            {
                ClientId = clientId,
                ItemPickUpRef = new NetworkObjectReference(NetworkObject)
            });
        }

        
        public void Setup(ItemInstance instance)
        {
            _instance = instance;
            instance?.SetAnchor(transform, NetworkObjectId);
            
            _rb.isKinematic = false;
            
            if (IsServer && IsSpawned)
            {
                if (instance != null)
                    _networkInstanceId.Value = instance.InstanceId;
                
                SyncByteModulesToClients();
            }
        }

        public void SetKinematic() => _rb.isKinematic = false;
        
        public void OnCollisionEnter(Collision collision)
        {
            if (!IsServer) return;
            
            if(_instance == null) return;
            if(!_canCollide) return;
            
            foreach (var passif in _instance.Passifs)
            {
                passif.OnCollide(collision, this);
            }
            
            OnCollide?.Invoke();
        }
        
        public void SkipCollisionBuffer()
        {
            if (_bufferRoutine != null) StopCoroutine(_bufferRoutine);
            _canCollide = true;
        }

        bool DetectNotGrabbable()
        {
            if (Instance != null)
            {
                foreach (IPassif passif in _instance.Passifs)
                {
                    if (passif is NotGrabbableModule)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void CreateSuspiciousSound(ulong clientId, float force)
        {
            if (!IsServer)
            {
                CreateSuspiciousSoundRpc(clientId, force);
                return;
            }
            
            InvokeEvent(new OnCreateSuspiciousSound_EVENT
            {
                FromClientID = clientId,
                Force = force,
                Position = transform.position
            });
        }
        
        [Rpc(SendTo.Server)]
        void CreateSuspiciousSoundRpc(ulong clientId, float force) => CreateSuspiciousSound(clientId, force);
        
        public Tooltip GetTooltip(ItemModule[] playerModules)
        {
            if (Instance.GetModule(typeof(NotGrabbableModule)) != null)
            {
                return new Tooltip { Message = string.Empty };
            }
            
            Tooltip tooltip = new Tooltip
            {
                Message = string.Empty,
                Icon = Instance.Data.TooltipInHand.DefaultTooltip.Icon
            };
            
            if(playerModules != null)
            {
                tooltip = Instance.Data.TooltipInHand.GetTooltip(playerModules);
            }
            
            if (tooltip.Message.Equals(string.Empty))
            {
                tooltip.Message = "E to pick " + Instance.Data.ItemName;
            }
            
            return tooltip;
        }
        
        public void SyncByteModulesToClients()
        {
            if (!IsServer || !IsSpawned || _instance == null)
                return;

            int index = 0;

            foreach (var module in _instance.AllModules())
            {
                if (module is IReplicatedByteModule byteModule)
                {
                    SyncByteModuleRpc(index, byteModule.GetByteState());
                }

                index++;
            }
        }
        
        [Rpc(SendTo.ClientsAndHost)]
        private void SyncByteModuleRpc(int moduleIndex, byte[] data)
        {
            if (data == null)
                return;

            int index = 0;

            foreach (var module in Instance.AllModules())
            {
                if (index == moduleIndex)
                {
                    if (module is IReplicatedByteModule byteModule)
                        byteModule.SetByteState(data);

                    return;
                }

                index++;
            }
        }
        
        private static readonly int VisionColorId = Shader.PropertyToID("_VisionColor");
        private MaterialPropertyBlock _visionBlock;

        private void ApplyVisionColor(Color color)
        {
            _visionBlock ??= new MaterialPropertyBlock();

            foreach (var r in _model.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_visionBlock);
                _visionBlock.SetColor(VisionColorId, color);
                r.SetPropertyBlock(_visionBlock);
            }
        }
        
        [Rpc(SendTo.Everyone)]
        public void EventEveryoneRpc(OnModuleDoAction_EVENT data) => EventBus.InvokeEvent(data);
    }
}