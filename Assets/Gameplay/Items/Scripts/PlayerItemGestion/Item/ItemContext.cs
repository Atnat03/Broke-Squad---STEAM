using Unity.Netcode;
using System.Collections;
using Gameplay.Other.SuspiciousSound;
using UnityEngine;

namespace Gameplay.Items
{
    public class ItemContext
    {
        public ItemCore Core { get; }
        public ItemPickup Pickup { get; }
        public PlayerInventory Inventory { get; }
        public Camera Camera { get; }
        private readonly PlayerInventoryReplication _replication;
        public bool IsHold { get; }

        public ItemContext(ItemCore core, Camera camera, PlayerInventory inventory)
        {
            Core = core;
            Camera = camera;
            Inventory = inventory;
            _replication = inventory.GetComponent<PlayerInventoryReplication>();

            IsHold = true;
        }

        public ItemContext(ItemPickup pickup)
        {
            IsHold = false;
            Pickup = pickup;
        }

        public void SendToServer(IItemModule module, OnModuleDoAction_EVENT itemEvent)
        {
            int idx = Core.Instance.IndexOf(module);
            _replication.Send(idx, itemEvent);
        }
        
        public void SendEventTo(ulong clientId, OnModuleDoAction_EVENT data) => _replication.SendEvent(clientId, data);
        public void SendEventToEveryone(OnModuleDoAction_EVENT data) => _replication.SendEventToEveryOne(data);
        public void SendEventToEveryoneNotHold(OnModuleDoAction_EVENT data) => Pickup.EventEveryoneRpc(data);
        
        public Coroutine StartCoroutine(IEnumerator routine) => _replication != null ? _replication.StartCoroutine(routine) : null;

        public void StopCoroutine(Coroutine routine)
        {
            if (routine != null && _replication != null) _replication.StopCoroutine(routine);
        }
        
        public GameObject InstantiateGameObject(GameObject prefab, Vector3 position, Quaternion rotation) => _replication.InstantiateGameObject(prefab, position, rotation);

        public NetworkObject SpawnGameObject(GameObject prefab, Vector3 position, Quaternion rotation) => _replication.SpawnGameObject(prefab, position, rotation);
        
        public void NotifyStateChanged(IItemModule module)
        {
            if (module is not IReplicatedModule replicated) return;
            _replication.PublishState(Core.Instance.IndexOf(module), replicated.GetState());
        }

        public void SendSuspiciousSound(ulong clientId, Vector3 pos, SO_SuspiciousSoundSettings settings) => _replication.SendSuspiciousSoundEvent(clientId, pos, settings);
        
        public void SendSoundToEveryone(OnModuleDoAction_EVENT data) => _replication.SendSoundToEveryoneRpc(data);
    }
}