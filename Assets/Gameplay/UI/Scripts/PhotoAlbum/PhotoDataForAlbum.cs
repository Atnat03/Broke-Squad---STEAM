using System;
using Unity.Collections;
using Unity.Netcode;

namespace Gameplay.UI
{
    public struct PhotoDataForAlbum :
        INetworkSerializable,
        IEquatable<PhotoDataForAlbum>
    {
        public FixedList4096Bytes<byte> BytesPicture;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            int length = BytesPicture.Length;

            serializer.SerializeValue(ref length);

            if (serializer.IsReader)
            {
                BytesPicture.Clear();
            }

            for (int i = 0; i < length; i++)
            {
                byte value = serializer.IsReader ? (byte)0 : BytesPicture[i];

                serializer.SerializeValue(ref value);

                if (serializer.IsReader)
                {
                    BytesPicture.Add(value);
                }
            }
        }

        public bool Equals(PhotoDataForAlbum other)
        {
            return BytesPicture.Equals(other.BytesPicture);
        }

        public override bool Equals(object obj)
        {
            return obj is PhotoDataForAlbum other && Equals(other);
        }

        public override int GetHashCode()
        {
            return BytesPicture.GetHashCode();
        }
    }
}