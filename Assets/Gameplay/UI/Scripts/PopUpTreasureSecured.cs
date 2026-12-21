using Bus;
using Gameplay.Items;
using Gameplay.Other;
using Gameplay.UI;
using Unity.Netcode;
using UnityEngine;

public class PopUpTreasureSecured : NetworkBusListener
{
    [SerializeField] private int _valueGainWhenDropTreasure = 15;
    
    public void OnCollisionEnter(Collision other)
    {
        if(!IsServer) return;
        
        if (other.collider.transform.root.TryGetComponent(out ItemPickup item))
        {
            if (item.Instance.GetModule(typeof(TreasureModule)) is TreasureModule treasure)
            {
                InvokeEvent(new OnAddSuccess_EVENT
                {
                    ClientID = item.ThrownBy.Value,
                    Value = _valueGainWhenDropTreasure,
                });
                
                SendPopUpRpc();
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SendPopUpRpc()
    {
        InvokeEvent(new OnShowPopupInfo_EVENT
        {
            KeyEvent = "TREASURE_SECURED",
            Message = "Treasure secured !",
            ColorBackground =  Color.gold,
            Duration = 1,
            Priority = 3
        });
    }
}
