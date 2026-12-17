using Gameplay.IA;
using Gameplay.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Serialization;

namespace Gameplay.LD
{
    public class ShowDialogueEffect : LDEffectModule
    { 
        [Header("Popup")]
        [SerializeField] string keyDialogue = "";
        [SerializeField] private bool localDialogue = true;
        
        public override void Activate(LDActivation activation)
        {
            if(localDialogue) ShowDialogueTo(activation.InstigatorClientId);
            else ShowPopupToEveryoneRpc();
            
        }

        [Rpc(SendTo.Everyone)]
        private void ShowPopupToEveryoneRpc()
        {
            InvokeEvent(new OnDialogueShow_EVENT()
            {
                KeyEvent = keyDialogue,
            });
        }

        public void ShowDialogueTo(ulong clientId)
        {
            if (!IsServer) return;
            ShowPopupRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }
        
        [Rpc(SendTo.SpecifiedInParams)]
        private void ShowPopupRpc(RpcParams rpcParams = default)
        {
            InvokeEvent(new OnDialogueShow_EVENT()
            {
                KeyEvent = keyDialogue,
            });
        }
    }
}