using Gameplay.IA;
using Gameplay.UI;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class ShowPopupEffect : LDEffectModule
    { 
        [Header("Popup")]
        [SerializeField] string keyPopup = "";
        [SerializeField] string popupMessage = "";
        [SerializeField] private Color popupColor = Color.softRed;
        [SerializeField] private float popupDuration = 1f;
        [SerializeField] private int priority = 3;
        [SerializeField] private bool localPopup = true;
        
        public override void Activate(LDActivation activation)
        {

            if(localPopup) ShowPopupTo(activation.InstigatorClientId);
            else ShowPopupToEveryoneRpc();
            
        }

        [Rpc(SendTo.Everyone)]
        private void ShowPopupToEveryoneRpc()
        {
            InvokeEvent(new OnShowPopupInfo_EVENT()
            {
                KeyEvent = keyPopup,
                Message = popupMessage,
                ColorBackground = popupColor,
                Duration = popupDuration,
                Priority = priority
            });
        }

        public void ShowPopupTo(ulong clientId)
        {
            if (!IsServer) return;
            ShowPopupRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }
        
        [Rpc(SendTo.SpecifiedInParams)]
        private void ShowPopupRpc(RpcParams rpcParams = default)
        {
            InvokeEvent(new OnShowPopupInfo_EVENT()
            {
                KeyEvent = keyPopup,
                Message = popupMessage,
                ColorBackground = popupColor,
                Duration = popupDuration,
                Priority = priority
            });
        }
    }
}