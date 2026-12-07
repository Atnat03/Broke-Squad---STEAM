using System;
using Unity.Collections;
using Unity.Netcode;

namespace Gameplay.Other
{
    public enum TypeMessage{Team, Player}
    
    public struct EventInGame : INetworkSerializable, IEquatable<EventInGame>
    {
        public int ID;
        public FixedString128Bytes Message;
        
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ID);
            serializer.SerializeValue(ref Message);
        }

        public bool Equals(EventInGame other)
        {
            return ID == other.ID && Message.Equals(other.Message);
        }

        public override bool Equals(object obj)
        {
            return obj is EventInGame other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(ID, Message);
        }
    }
    
    public struct OnAdd_EventInGame_EVENT
    {
        public FixedString128Bytes Message;
    }

    public struct OnWantToDisplayEIG_EVENT
    {
        public FixedString128Bytes Message;
    }

    public struct DisplayMissionReport_EVENT
    {
        public NetworkList<EventInGame> EventInGameList;
    }
}