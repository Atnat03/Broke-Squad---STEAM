using Bus;
using Gameplay.UI;
using MyPrint;
using Network.HUB;
using NUnit.Framework;
using Unity.Netcode;

public struct OnNewPlayerFinish
{
    public NetworkList<ulong> PlayerAlreadyFinished;
    public int MaxPlayerExpected;
}

namespace Gameplay.Other.Cinematic
{
    public class CinematicManager : NetworkBusListener
    {
        private readonly NetworkList<ulong> _hasFinish = new NetworkList<ulong>();

        public override void OnNetworkSpawn()
        {
            ListenToEvent<OnFinishDialogue>(data => SendPlayerFinishRpc(data.ClientId));

            _hasFinish.OnListChanged += _ => UpdateList();
        }

        private void UpdateList()
        {
            InvokeEvent(new OnNewPlayerFinish
            {
                PlayerAlreadyFinished = _hasFinish,
                MaxPlayerExpected = NetworkManager.Singleton.ConnectedClients.Count
            });
        }

        [Rpc(SendTo.Server)]
        private void SendPlayerFinishRpc(ulong clientId)
        {
            PlayHasFinish(clientId);
        }

        private void PlayHasFinish(ulong clientId)
        {
            if (!IsServer) return;

            if (_hasFinish.Contains(clientId)) return;
            
            _hasFinish.Add(clientId);
            
            ABPrint.Print("Finish : " + _hasFinish.Count + " / " + LocalTestOrNot.NumberPlayer, ABColor.Yellow);
            
            if (_hasFinish.Count == LocalTestOrNot.NumberPlayer)
            {
                ABPrint.Print("All finish !!", ABColor.Orange);
                
                GameManager.instance.StartTheRealGame();
            }
        }
    }
}