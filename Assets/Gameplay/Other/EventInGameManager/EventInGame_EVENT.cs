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

    public struct PlayerDataInGame : INetworkSerializable, IEquatable<PlayerDataInGame>
    {
        public ulong ClientID;
        public FixedString128Bytes PlayerName;
        public int NumberKill;
        public int NumberDeath;
        public int Participation;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientID);
            serializer.SerializeValue(ref PlayerName);
            serializer.SerializeValue(ref NumberKill);
            serializer.SerializeValue(ref NumberDeath);
            serializer.SerializeValue(ref Participation);
        }
        
        public bool Equals(PlayerDataInGame other)
        {
            return PlayerName == other.PlayerName && NumberKill == other.NumberKill && NumberDeath == other.NumberDeath && Participation == other.Participation && ClientID == other.ClientID;
        }

        public override bool Equals(object obj)
        {
            return obj is PlayerDataInGame other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(NumberKill, NumberDeath, Participation);
        }
    }
    
    public struct OnAdd_EventInGame_EVENT
    {
        public bool NotRegister;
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
    
    public struct OnAddKill_EVENT
    {
        public ulong ClientID;
    }
    public struct OnAddDeath_EVENT
    {
        public ulong ClientID;
    }
    public struct OnAddSuccess_EVENT
    {
        public ulong ClientID;
        public int Value;
    }

    public struct OnDisplayRecapDataPlayer_EVENT
    {
        public int MaxParticipation;
        public NetworkList<PlayerDataInGame> PlayerDataInGameList;
    }
}