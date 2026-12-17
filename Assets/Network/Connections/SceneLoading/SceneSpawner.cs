using System.Collections.Generic;
using Bus;
using Gameplay.Controller;
using Network.Connections.SceneLoading;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct OnPlayerSpawn { }

public struct OnPlayerSpawnPersonalisation
{
    public ulong ClientId;
    public string PlayerName;
}

public class SceneSpawner : NetworkBusListener
{
    [SerializeField] GameObject playerPrefab;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        
        NetworkManager.SceneManager.OnLoadEventCompleted += OnSceneLoaded; 
        NetworkManager.SceneManager.OnSynchronizeComplete += OnClientSynchronized;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer) return;
        if (NetworkManager != null && NetworkManager.SceneManager != null)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted -= OnSceneLoaded;
            NetworkManager.SceneManager.OnSynchronizeComplete -= OnClientSynchronized;
        }
    }

    private void OnSceneLoaded(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        foreach (var clientId in completed)
            SpawnPlayerFor(clientId);
    }

    private void OnClientSynchronized(ulong clientId) => SpawnPlayerFor(clientId);

    private void SpawnPlayerFor(ulong clientId)
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client)) return;
        if (client.PlayerObject != null) return;

        var point = SpawnPointManager.instance.GetPlayerSpawnPoint((int)clientId);

        var player = Instantiate(playerPrefab, point.position, point.rotation);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId);
        player.GetComponent<PlayerController>().TeleportClientRpc(point.position, point.rotation);
        
        InvokeEvent(new OnPlayerSpawn());
    }
}