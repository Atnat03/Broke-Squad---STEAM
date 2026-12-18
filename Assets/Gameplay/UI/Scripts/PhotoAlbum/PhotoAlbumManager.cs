using System.Collections.Generic;
using Bus;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;


namespace Gameplay.UI
{
    public struct OnSendPhoto_EVENT
    {
        public Sprite Photo;
    }
    
    public class PhotoAlbumManager : NetworkBusListener
    {
        public static PhotoAlbumManager Instance;
        
        private readonly List<byte[]> _album = new();

        private const string PHOTO_MESSAGE = "ReceivePhoto";

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Instance = this;
            }
            
            NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(PHOTO_MESSAGE, OnReceivePhoto);
        }

        public override void OnNetworkDespawn()
        {
            NetworkManager.CustomMessagingManager
                .UnregisterNamedMessageHandler(PHOTO_MESSAGE);
        }

        public void SendPhotoToEveryone(byte[] imageBytes)
        {
            if (!IsServer)
                return;

            foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            {
                SendPhoto(clientId, imageBytes);
            }
        }

        private void SendPhoto(ulong clientId, byte[] imageBytes)
        {
            using var writer = new FastBufferWriter(imageBytes.Length + sizeof(int), Allocator.Temp);

            writer.WriteValueSafe(imageBytes.Length);
            writer.WriteBytesSafe(imageBytes);

            NetworkManager.CustomMessagingManager.SendNamedMessage(PHOTO_MESSAGE, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void OnReceivePhoto(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);

            byte[] imageBytes = new byte[length];

            reader.ReadBytesSafe(ref imageBytes, length);

            _album.Add(imageBytes);

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            
            if (texture.LoadImage(imageBytes))
            {
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));

                InvokeEvent(new OnSendPhoto_EVENT{Photo = sprite});
            }
            else
            {
                Destroy(texture);
            }
        }
    }
}