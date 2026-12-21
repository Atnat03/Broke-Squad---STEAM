using Gameplay.Items;
using System;
using System.Collections.Generic;
using System.Text;
using Gameplay.UI;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public class PlayerHasSpecialItemCondition : LDConditionModule
    {
        [Tooltip("Le joueur doit avoir un de ces items en main")]
        [SerializeField] private SO_Item[] _items;

        protected override void OnInitialize()
        {
            if (_items == null || _items.Length == 0)
                Debug.Log($"[LD] {name} : aucun items dans la liste");
        }
        public override bool CanActivate(LDActivation activation)
        {
            if (_items == null) return false;

            if (!activation.TryGetInstigator(out var player)) return false;

            PlayerInventory inventory = player.GetComponentInChildren<PlayerInventory>();
            if (inventory == null) return false;

            ulong clientId = player.OwnerClientId;
            ItemInstance item = inventory.GetCurrentItemInHand();
            if (item == null)
            {
                ShowPopupToClient(clientId, $"You need the {NeededItemsText()}.");
                return false;
            }

            foreach (SO_Item so in _items)
            {
                if (so == item.Data) return IsUsable(item);
                Debug.Log($"[LD] item {IsUsable(item)}");
            }

            return false;
         }
        private static bool IsUsable(ItemInstance item)
        {
            foreach (IFirstAction action in item.FirstActionList)
            {
                if (action.Condition != null && !action.Condition.CheckCondition())
                    return false;
            }
            return true;
        }
        
        private string NeededItemsText()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (SO_Item so in _items)
                if (so != null) names.Add(so.ItemName);

            if (names.Count == 0) return "a special item";
            return "the " + string.Join(" or the ", names);
        }
        
        private void ShowPopupToClient(ulong clientId, string message)
        {
            var rpcParams = new RpcParams
            {
                Send = new RpcSendParams { Target = RpcTarget.Single(clientId, RpcTargetUse.Temp) }
            };
            ShowPopupRpc(message, rpcParams);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ShowPopupRpc(string message, RpcParams rpcParams = default)
        {
            InvokeEvent(new OnShowPopupInfo_EVENT()
            {
                KeyEvent = $"SPECIAL_ITEM_{name}_EVENT",
                Message = message,
                ColorBackground = Color.bisque,
                Duration = 1.5f,
                Priority = 2
            });
        }
    }
}
