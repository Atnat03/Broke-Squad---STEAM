using System.Collections.Generic;
using Bus;
using Gameplay.Items;
using Gameplay.UI;
using MyPrint;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gameplay.Other
{
    public class TruckQG : NetworkBusListener, IInteractable
    {
        [SerializeField] private Outline _outline;
        [SerializeField] TooltipConfig _tooltipConfig;
        [SerializeField] private BoxCollider _trigger;
        private readonly Collider[] _colliders = new Collider[100];

        [Header("Event pop up")] 
        [SerializeField] private string _keyEventCantWin = "CANT_WIN_EVENT";
        [SerializeField] private string _keyEventTreasureSecured = "TREASURE_SECURED";

        public override void OnNetworkSpawn()
        {
            _trigger.isTrigger = true;
        }

        public Tooltip GetTooltip(ItemModule[] playerModules)
        {
            return _tooltipConfig.GetTooltip(playerModules);
        }

        public Outline outline => _outline;
        public void SetOutline(StartOutliningData data)
        {
            _outline.enabled = data.State;
        }

        public void Interact(ulong clientId)
        {
            TryToWinServerRpc();
        }
        
        [Rpc(SendTo.Server)]
        private void TryToWinServerRpc()
        {
            int totalMoney = 0;
            bool hasTheGoal = false;
            int totalPlayerIn = 0;
            
            int count = Physics.OverlapBoxNonAlloc(_trigger.bounds.center, _trigger.bounds.extents, _colliders, _trigger.transform.rotation, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider col = _colliders[i];

                if (col == _trigger) continue;
                if(col.isTrigger) continue;

                if (col.transform.root.TryGetComponent(out ItemPickup item))
                {
                    if (item.Instance.GetModule(typeof(TreasureModule)) is TreasureModule treasure)
                    {
                        totalMoney += treasure.MoneyValue;
                    }
                    
                    if (item.Instance.GetModule(typeof(GoalModule)) is GoalModule goal)
                    {
                        hasTheGoal = true;
                    }
                }
                
                PlayerInventory inventory = col.transform.GetComponentInChildren<PlayerInventory>();
                if (inventory != null)
                {
                    totalPlayerIn++;
                    
                    foreach (var p in inventory.ItemsInInventory)
                    {
                        if(p == null) continue;
                        
                        if (p.GetModule(typeof(TreasureModule)) is TreasureModule treasure)
                        {
                            totalMoney += treasure.MoneyValue;
                        }

                        if (p.GetModule(typeof(GoalModule)) is GoalModule goal)
                        {
                            hasTheGoal = true;
                        }
                    }
                }
            }

            if(!hasTheGoal) SendPopUpCantWinRpc(false);
            if (totalPlayerIn != NetworkManager.ConnectedClients.Count)
            {
                SendPopUpCantWinRpc(hasTheGoal);
                hasTheGoal = false;
            }
            
            InvokeEvent(new OnTryToWin_EVENT
            {
                TotalMoney = totalMoney,
                HasGoal = hasTheGoal
            });
        }

        [Rpc(SendTo.Everyone)]
        private void SendPopUpCantWinRpc(bool hasTheGoal)
        {
            if (hasTheGoal)
            {
                InvokeEvent(new OnShowPopupInfo_EVENT()
                {
                    KeyEvent = _keyEventCantWin,
                    Message = "Need everybody in the truck !",
                    ColorBackground =  Color.orange,
                    Duration = 1,
                    Priority = 2
                });
            }
            else
            {
                InvokeEvent(new OnShowPopupInfo_EVENT()
                {
                    KeyEvent = "NEED_OBJECTIVE_POPUP",
                    Message = "Need the objective to leave !",
                    ColorBackground =  Color.orange,
                    Duration = 1,
                    Priority = 2
                });
            }
        }
    }
}