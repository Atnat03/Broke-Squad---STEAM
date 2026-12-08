using Bus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class ToggleVoiceChat : MonoBusListener
{
    void OnEnable()
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            Destroy(gameObject);
        }
    }
    
    public void Activated(Toggle toggle)
    {
        InvokeEvent(new OnUpdateVoiceChatState
        {
            IsActive = toggle.isOn
        });
    }
}
