using Bus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public struct OnUpdateVoiceChatState
{
    public bool IsActive;
}

public class VoiceChatState : NetworkBusListener
{
    public static bool Activated = true;

    private readonly NetworkVariable<bool> _activated = new();
    
    public override void OnNetworkSpawn()
    {
        _activated.OnValueChanged += OnActivatedChanged;
        Activated = _activated.Value;
        
        ListenToEvent<OnUpdateVoiceChatState>(data =>
        {
            if (!IsServer) return;
            _activated.Value = data.IsActive;
        });        
        
        if (IsServer)
        {
            GetComponent<AudioSource>().volume = 50f;
        }
    }

    public override void OnNetworkDespawn()
    {
        _activated.OnValueChanged -= OnActivatedChanged;
    }
    
    private void OnActivatedChanged(bool previous, bool current)
    {
        Activated = current;
    }
}