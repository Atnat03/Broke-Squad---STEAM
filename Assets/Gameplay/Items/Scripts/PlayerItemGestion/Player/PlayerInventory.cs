using System;
using Bus;
using Gameplay.Controller;
using MyPrint;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Gameplay.Items
{
    [RequireComponent(typeof(PlayerInventoryReplication))]
    public class PlayerInventory : NetworkBusListener
    {
        public Camera PhotoCamera;
        
        public SO_ItemDataBase DataBase => _database;
        public PlayerController Controller => _playerController;
        public int ItemCount => _itemCount;

        public ItemInstance[] ItemsInInventory => _slots;
        
        [Header("References")]
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerInput _playerInput;
        [SerializeField] private Camera _camera;

        [Header("Pickup / Drop")]
        [SerializeField] private SO_ItemDataBase _database;
        [SerializeField] private Transform _localHand;
        [SerializeField] private Transform _remoteHand;
        [SerializeField] private float _dropRange = 2;
        
        [Header("Inventory")]
        [SerializeField] private int _itemCount = 3;
        private ItemInstance[] _slots;
        private readonly NetworkVariable<int> _selectedSlot = new(0);
        private readonly NetworkVariable<ulong> _heldInstanceId = new(0);

        private readonly NetworkList<int> _slotIds = new();
        
        [Header("SFX")] 
        [SerializeField, SoundName] private string _sfxPickUp;
        [SerializeField, SoundName] private string _sfxDrop;
        [SerializeField, Range(0, 1)] private float _volume = 0.5f;
        
        [Header("Dropping")]
        [SerializeField] private Material _previewMaterial;
        [SerializeField] private Vector3 _baseDropPosition;
        private bool _isPreviewDrop = false;
        private Vector3 _dropPos;
        private Quaternion _dropRot;
        private float _dropAngle = 0f;
        private GameObject _previewVisual;
        private float _previewBottomOffset;
        private bool _hasPos = false;
        
        private PlayerInventoryReplication _replication;
        private readonly NetworkVariable<int> _heldItemId = new(-1);
        private ItemCore _currentItem;
        
        public ItemInstance GetHeldInstance() => _currentItem != null ? _currentItem.Instance : null;
        
        public int SlotCount => _slotIds.Count;
        public int SelectedSlot => _selectedSlot.Value;
        public int GetSlotItemId(int index) => index >= 0 && index < _slotIds.Count ? _slotIds[index] : -1;
        
        //Ghost
        private PickupGhost _ghost;
        
        //Actions
        public Action OnPickupItem;
        public Action OnDropItem;
        public Action<int, int> OnUpdateSlots;
        public Action<bool> OnSlotSelectedChanged;
        public Action<bool, Tooltip, Sprite> OnTooltipChange;
        public Action<bool, ActionInInventory_SO> OnCanComboUpdate;
        
        public Action OnSlotsChanged;
        
        public static event Action<PlayerInventory> OnInventorySpawned;
        public static event Action<PlayerInventory> OnInventoryDespawned;
        
        #region Net Spawn/Despawn
        
        public override void OnNetworkSpawn()
        {
            _replication = GetComponent<PlayerInventoryReplication>();
            
            _slots = new ItemInstance[Mathf.Max(1, _itemCount)];
            
            if (IsServer)
            {
                _slotIds.Clear();
                for (int i = 0; i < _slots.Length; i++)
                    _slotIds.Add(-1);
            }
            
            _slotIds.OnListChanged += OnSlotIdsChanged;
            
            _heldItemId.OnValueChanged += OnHeldItemChanged;
            _selectedSlot.OnValueChanged += OnSelectedSlotChanged;
            _heldInstanceId.OnValueChanged += OnHeldInstanceIdChanged;
                
            if (_heldItemId.Value != -1)
                OnHeldItemChanged(-1, _heldItemId.Value);
            
            if (IsOwner)
            {
                ListenToEvent<OnPickupItem_EVENT>(TryPickupItem);
                _playerInput.OnMouseRoll += OnSelectedItemChange;
            }
            
            _playerInput.OnDropInput += OnDropPreviewStart;
            _playerInput.OnDropInputCanceled += OnPerformDrop;
            
            _playerInput.OnSelectedItemInInventory += SelectSlot;
            
            OnInventorySpawned?.Invoke(this);
        }
        
        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _heldInstanceId.OnValueChanged -= OnHeldInstanceIdChanged;
            
            _slotIds.OnListChanged -= OnSlotIdsChanged;
            OnInventoryDespawned?.Invoke(this);

            ClearGhost();
        }
        
        #endregion
        
        #region Change Current Item Slot
        
        private void SetCurrentItemInHand(ItemCore core)
        {
            _currentItem = core;
            
            if (IsOwner)
            {
                _currentItem.SubscribeToInput(_playerInput);

                bool isItem = _currentItem.Instance.Data.TooltipInHand.IsItem;
                
                OnTooltipChange?.Invoke(isItem, _currentItem.Instance.Data.TooltipInHand.TooltipInHand, _currentItem.Instance.Data.Icon);
            }
        }
        
        private void OnSlotIdsChanged(NetworkListEvent<int> changeEvent)
        {
            OnSlotsChanged?.Invoke();
        }

        public void OnSelectedItemChange(int ratio)
        {
            if (!IsOwner) return;

            if (!_isPreviewDrop)
            {
                AskForChangeSelectedItemRpc(ratio);
            }
            else
            {
                UpdateDropRotate();
            }
        }

        [Rpc(SendTo.Server)]
        private void AskForChangeSelectedItemRpc(int ratio)
        {
            int next = ((_selectedSlot.Value + ratio) % _itemCount + _itemCount) % _itemCount;
            SelectSlot(next);
        }
        
        private void SelectSlot(int index)
        {
            if (index != _selectedSlot.Value)
            {
                ItemInstance previous = GetCurrentItemInHand();

                NotifyNotInHand(previous);
                
                if (previous != null)
                {
                    UnableCondition(previous);
                }
            }
            
            _selectedSlot.Value = index;
            RefreshHeldItem();
        }
        
        private void SetSlot(int index, ItemInstance item)
        {
            _slots[index] = item;
            
            if (IsServer && index < _slotIds.Count)
                _slotIds[index] = item != null ? item.Data.ID : -1;
        }

        private void RefreshHeldItem()
        {
            ItemInstance item = GetCurrentItemInHand();
            int newId = item != null ? item.Data.ID : -1;

            if (IsServer)
                _heldInstanceId.Value = item != null ? item.InstanceId : 0;

            _replication.PublishHeldItem(item);

            if (_heldItemId.Value == newId && newId != -1)
                OnHeldItemChanged(newId, newId);

            _heldItemId.Value = newId;
        }
        
        public ItemInstance GetCurrentItemInHand() => _slots[_selectedSlot.Value];
        public ItemInstance GetLocalInstance() => _currentItem != null ? _currentItem.Instance : null;
        
        private void OnSelectedSlotChanged(int previousValue, int newValue)
        {
            OnSlotSelectedChanged?.Invoke(true);
            OnSlotsChanged?.Invoke();
        }

        private void OnHeldItemChanged(int oldId, int newId)
        {
            if (IsOwner) OnSlotSelectedChanged?.Invoke(true);
            
            if (_currentItem != null)
            {
                UpdateHandWhenDrop();
            }

            if (newId == -1)
                return;
            
            UpdateHandWhenPickup(newId);
        }
        
        private void OnHeldInstanceIdChanged(ulong previous, ulong current)
        {
            if (current == 0 || _currentItem == null)
                return;

            _currentItem.Instance.SetInstanceId(current);
        }

        #endregion
        
        #region Pickup Item

        private void TryPickupItem(OnPickupItem_EVENT data)
        {
            if (OwnerClientId != data.ClientId) return;
            if (_ghost != null) return;

            PickUpRpc(data.ItemPickUpRef, transform.position + transform.forward * 0.5f);  
            
            /*if (IsServer) return;
            if (_currentItem != null) return;
            if (!data.ItemPickUpRef.TryGet(out NetworkObject netObj)) return;
            if (!netObj.TryGetComponent(out ItemPickup pickup)) return;

            SO_Item itemData = pickup.Instance?.Data;
            if (itemData == null) return;

            SetPickupVisible(netObj, false);

            _ghost = PickupGhost.Create(itemData, _localHand, onRollback: () =>
            {
                _ghost = null;
                SetPickupVisible(netObj, true);
            });*/
        }

        public void TryAddItem(ItemInstance instance)
        {
            int slot = FindFreeSlot();
            if (slot == -1) return;
            
            SetSlot(slot, instance);

            SelectSlot(slot);
        }

        [Rpc(SendTo.Server)]
        private void PickUpRpc(NetworkObjectReference pickupRef, Vector3 position)
        {
            if (!pickupRef.TryGet(out NetworkObject netObj)) return;
            if (!netObj.TryGetComponent(out ItemPickup pickup)) return;
            if (pickup.Instance == null) return;
            
            int slot = FindFreeSlot();

            if (slot == -1)
            {
                slot = _selectedSlot.Value;

                ItemInstance currentItem = GetCurrentItemInHand();

                if (currentItem != null)
                {
                    if (!DropItem(currentItem, position, Quaternion.identity))
                        return;

                    ClearCurrentSlot();
                }
            }

            SetSlot(slot, pickup.Instance);
            netObj.Despawn();

            SelectSlot(slot);


            InvokeEvent(new OnPlaySoundEvent
            {
                Position = transform.position,
                Volume = _volume,
                SoundName = _sfxPickUp
            });
        }

        
        private void UpdateHandWhenPickup(int id)
        {
            if (IsOwner) ClearGhost();
            
            SO_Item data = _database.GetItemData(id);

            Transform parent = IsOwner ? _localHand : _remoteHand;
            GameObject prefab = IsOwner ? data.VisualPrefabLocal : data.VisualPrefabRemote == null ? data.VisualPrefabLocal : data.VisualPrefabRemote;

            var go = new GameObject(data.ItemName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            ItemCore core = go.AddComponent<ItemCore>();
            GameObject visual = Instantiate(prefab, core.transform);
            visual.transform.localPosition = data.OffsetInHand;

            if (IsOwner)
            {
                SetLayerRecursively(visual.gameObject, LayerMask.NameToLayer("ItemInHand"));
            }
            
            ItemInstance instance;
            if (NetworkManager.Singleton.IsServer)
            {
                instance = GetCurrentItemInHand();
            }
            else
            {
                instance = new ItemInstance(data);
                _replication.ApplyTo(instance);
                instance.SetInstanceId(_heldInstanceId.Value);
            }
            
            core.SetInstance(instance, _camera, this);
            
            foreach (IPassif passif in instance.Passifs)
            {
                passif.OnStartHolding();
            }

            OnPickupItem?.Invoke();
            
            SetCurrentItemInHand(core);
        }

        private void SetLayerRecursively(GameObject g, int layer)
        {
            if (!IsOwner) return;

            g.layer = layer;

            foreach (Transform child in g.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
        
        private int FindFreeSlot()
        {
            if (_slots[_selectedSlot.Value] == null)
                return _selectedSlot.Value;

            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i] == null) return i;

            return -1;
        }
        
        #endregion

        #region  Drop Item
        
        private void OnDropPreviewStart()
        {
            ItemInstance item = GetLocalInstance();
            if (item == null) return;
            
            _isPreviewDrop = true;
            _dropPos = transform.position + transform.forward * (_baseDropPosition.z) + Vector3.up * (_baseDropPosition.y);
            _dropAngle = 0f;
            _dropRot = Quaternion.Euler(item.Data.OffsetRotationDrop);
            
            _previewVisual = Instantiate(item.Data.PickupPrefab.gameObject);

            Destroy(_previewVisual.GetComponent<ItemPickup>());
            
            foreach (var comp in _previewVisual.GetComponents<Component>())
            {
                if (!(comp is Transform))
                {
                    Destroy(comp);
                }
            }

            foreach (var child in _previewVisual.GetComponentsInChildren<Transform>())
            {
                foreach (var comp in child.GetComponents<Component>())
                {
                    if (!(comp is Transform) && !(comp is MeshFilter) && !(comp is MeshRenderer))
                    {
                        Destroy(comp);
                    }        
                }
            }

            foreach (var r in _previewVisual.GetComponentsInChildren<Renderer>())
                r.material = _previewMaterial;

            _dropRot = Quaternion.Euler(item.Data.OffsetRotationDrop);
            
            _previewBottomOffset = GetBottomOffset(_previewVisual);
        }
        
        private void UpdatePreviewDrop()
        {
            if (_previewVisual == null) return;
            
            if (Physics.Raycast(_camera.transform.position, _camera.transform.forward,
                    out RaycastHit hit, _dropRange, ~0, QueryTriggerInteraction.Ignore))
            {
                _dropPos = hit.point;
                _hasPos = true;
            }
            else
            {
                _hasPos = false;
            }
            
            _previewVisual.SetActive(_hasPos);
            _previewVisual.transform.SetPositionAndRotation(_dropPos + Vector3.up * (_previewBottomOffset + 0.01f), _dropRot);
        }
        
        private void UpdateDropRotate()
        {
            if (_isPreviewDrop)
            {
                ItemInstance item = GetLocalInstance();
                if (item == null) return;
                            
                _dropAngle = (_dropAngle + 90f) % 360f;
                _dropRot = Quaternion.Euler(0f, _dropAngle, 0f) * Quaternion.Euler(item.Data.OffsetRotationDrop);
            }
        }
        
        private void OnPerformDrop()
        {
            _isPreviewDrop = false;

            if (!_hasPos) return;
            
            if (_previewVisual != null)
            {
                Destroy(_previewVisual);
                _previewVisual = null;
            }

            if (HasItemInHand())
                DropItemRpc(_dropPos, _dropRot);
            
            if(IsServer) return;
        }
        

        [Rpc(SendTo.Server)]
        private void DropItemRpc(Vector3 groundPoint, Quaternion rot)
        {
            ItemInstance item = GetCurrentItemInHand();
            if (item == null) return;

            if (!DropItem(item, groundPoint, rot))
                return;

            ClearCurrentSlot();
        }

        private bool DropItem(ItemInstance item, Vector3 groundPoint, Quaternion rot)
        {
            if (item == null) return false;

            float maxDist = _dropRange + 2f;
            if ((groundPoint - transform.position).sqrMagnitude > maxDist * maxDist)
                return false;

            NotifyNotInHand(item);

            ItemPickup pickup = Instantiate(item.Data.PickupPrefab, groundPoint, rot);

            Physics.SyncTransforms();

            float offset = GetBottomOffset(pickup.gameObject);
            pickup.transform.position = groundPoint + Vector3.up * (offset + 0.1f);

            pickup.Setup(item);
            pickup._isSaveForVision.Value = true;
            pickup.ThrownBy.Value = OwnerClientId;

            pickup.GetComponent<NetworkObject>().Spawn();
            pickup.RB.isKinematic = false;

            InvokeEvent(new OnPlaySoundEvent
            {
                Position = transform.position,
                Volume = _volume,
                SoundName = _sfxDrop
            });

            return true;
        }

        
        private void UpdateHandWhenDrop()
        {
            OnDropItem?.Invoke();
            
            foreach (IPassif passif in _currentItem.Instance.Passifs)
            {
                passif?.OnStopHolding();
            }
            
            if (IsOwner)
            {
                _currentItem.UnsubscribeFromInput(_playerInput);
                OnTooltipChange?.Invoke(false, new Tooltip(), null);
            }

            if (!IsServer)
                _currentItem.Instance?.Cleanup();
                
            Destroy(_currentItem.gameObject);
            _currentItem = null;
        }
        
        private float GetBottomOffset(GameObject go)
        {
            Bounds bounds = default;
            bool has = false;

            foreach (Collider c in go.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) 
                    continue;
                
                if (!has)
                {
                    bounds = c.bounds;
                    has = true;
                }
                else 
                    bounds.Encapsulate(c.bounds);
            }

            if (!has)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    if (!has)
                    {
                        bounds = r.bounds; 
                        has = true;
                    }
                    else 
                        bounds.Encapsulate(r.bounds);
                }
            }

            return has ? go.transform.position.y - bounds.min.y : 0f;
        }
        
        #endregion

        #region Clear Slot
        
        public void ClearCurrentSlot()
        {
            ItemInstance item = GetCurrentItemInHand();
            if (item == null) return;
            
            UnableCondition(item);

            SetSlot(_selectedSlot.Value, null);
            RefreshHeldItem();
        }

        private void UnableCondition(ItemInstance item)
        {
            foreach (IFirstAction f in item.FirstActionList)
                f?.Condition?.DisableItemInHand();
            
            foreach (ISecondAction s in item.SecondActionList)
                s?.Condition?.DisableItemInHand();

        }
        
        public void DestroyItemInHand()
        {
            ItemInstance item = GetCurrentItemInHand();
            
            if (item == null)
                return;
            
            item.Cleanup();

            ClearCurrentSlot();
        }
        
        public void RemoveItemFromInventory(ItemInstance itemToRemove)
        {
            if (itemToRemove == null)
                return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != itemToRemove)
                    continue;

                SetSlot(i, null);
                itemToRemove.Cleanup();

                if (i == _selectedSlot.Value)
                    RefreshHeldItem();
                
                OnSlotsChanged?.Invoke();

                return;
            }
        }

        public bool IsItemInHand(ItemInstance itemToCheck)
        {
            return GetCurrentItemInHand() == itemToCheck;
        }
        
        private void NotifyNotInHand(ItemInstance item)
        {
            if (item == null) return;

            foreach (IFirstAction f in item.FirstActionList)
                f?.OnNotInHand();

            foreach (ISecondAction s in item.SecondActionList)
                s?.OnNotInHand();
        }
        
        #endregion
        
        private bool HasItemInHand() => _heldItemId.Value != -1;
        
        public void ApplyReplicatedStates()
        {
            if (IsServer || _currentItem == null) return;
            _replication.ApplyTo(_currentItem.Instance);
        }
        
        private void LateUpdate()
        {
            if (!IsOwner) return;
            
            OnSlotSelectedChanged?.Invoke(false);

            int selected = _selectedSlot.Value;
            int id = _heldItemId.Value;
            
            OnUpdateSlots?.Invoke(selected, id);

            if (_isPreviewDrop)
            {
                UpdatePreviewDrop();
            }
        }

        public bool HasThisItemInInventory(SO_Item item)
        {
            if (!item) return false;
            
            foreach (int id in _slotIds)
            {
                if(id == item.ID) return true;
            }
            
            return false;
        }

        public int RealNumberItemInInventory()
        {
            int i = 0;

            foreach (var id in _slotIds)
            {
                if (id != -1)
                {
                    i++;
                }
            }
            
            return i;
        }
        
        #region Prediction Client 
        
        
        private static void SetPickupVisible(NetworkObject netObj, bool visible)
        {
            if (netObj == null) return;

            foreach (var r in netObj.GetComponentsInChildren<Renderer>()) r.enabled = visible;
            foreach (var c in netObj.GetComponentsInChildren<Collider>()) c.enabled = visible;
        }

        private void ClearGhost()
        {
            if (_ghost == null) return;
            _ghost.Dismiss();
            _ghost = null;
        }

        [Rpc(SendTo.Owner)]
        private void PickupResultRpc(bool accepted)
        {
            if (_ghost == null) return;

            if (accepted) _ghost.Confirm();
            else _ghost.Rollback();
        }
        
        
        #endregion
    }
}