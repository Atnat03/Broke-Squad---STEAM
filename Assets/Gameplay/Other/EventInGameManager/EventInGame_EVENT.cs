using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Other
{
    public enum TypeMessage{Team, Player}
    
    public struct EventInGame : INetworkSerializable, IEquatable<EventInGame>
    {
        public float Time;
        public FixedString128Bytes Message;
        
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Time);
            serializer.SerializeValue(ref Message);
        }

        public bool Equals(EventInGame other)
        {
            return Mathf.Approximately(Time, other.Time) && Message.Equals(other.Message);
        }

        public override bool Equals(object obj)
        {
            return obj is EventInGame other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Time, Message);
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