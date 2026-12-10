using Unity.Netcode;
using UnityEngine;

public class SpawnedObjectsDebug : MonoBehaviour
{
    [ContextMenu("Scan")]
    public void Scan()
    {
        var nm = NetworkManager.Singleton;
        Debug.Log($"IsHost={nm.IsHost} IsListening={nm.IsListening} spawned={nm.SpawnManager.SpawnedObjectsList.Count}");

        foreach (var no in nm.SpawnManager.SpawnedObjectsList)
        {
            if (no == null) { Debug.LogError("NetworkObject null/détruit"); continue; }

            Debug.Log($"{no.name} | id={no.NetworkObjectId} | scene={no.gameObject.scene.name} " +
                      $"| inScenePlaced={no.IsSceneObject} | owner={no.OwnerClientId} " +
                      $"| player={no.IsPlayerObject} | parent={(no.transform.parent ? no.transform.parent.name : "none")} " +
                      $"| active={no.gameObject.activeInHierarchy}", no);
        }
    }
}