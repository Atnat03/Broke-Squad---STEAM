using Gameplay.Controller;
using Unity.Collections;
using UnityEngine;
using Unity.Netcode;

namespace Gameplay.LD
{
    public struct LDActivation : INetworkSerializable
    {
        public bool HasInstigator;
        public ulong InstigatorClientId;
        public ulong InstigatorObjectId;
        public Vector3 Position;
        public FixedString128Bytes TriggerPlayerName;
        public int TriggerPlayerColorId;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref InstigatorClientId);
            serializer.SerializeValue(ref InstigatorObjectId);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref HasInstigator); 
            serializer.SerializeValue(ref TriggerPlayerName); 
            serializer.SerializeValue(ref TriggerPlayerColorId); 
        }

        public LDActivation(NetworkObject instigator, Vector3 position, string playerNameTrigger = null, int playerColorId = -1)
        {
            HasInstigator = instigator != null;
            InstigatorClientId = instigator != null ? instigator.OwnerClientId : 0;
            InstigatorObjectId = instigator != null ? instigator.NetworkObjectId : 0;
            Position = position;
            TriggerPlayerName = new FixedString128Bytes(playerNameTrigger);
            TriggerPlayerColorId = playerColorId;
        }

        public bool TryGetInstigator(out NetworkObject instigator)
        {
            instigator = null;
            if (!HasInstigator || NetworkManager.Singleton == null) return false;
            return NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(InstigatorObjectId, out instigator);
        }
    }
}