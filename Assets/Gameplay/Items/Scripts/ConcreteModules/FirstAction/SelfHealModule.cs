using Gameplay.PlayerData;
using System;
using System.Collections.Generic;
using System.Text;
using Gameplay.UI;
using MyPrint;
using UnityEngine;

namespace Gameplay.Items
{
	public class SelfHealModule : ActionModule, IFirstAction, IServerAction
	{
		public override string Emoji => "💉";
		
		public string _keyEvent = "SELF_HEALING_EVENT";
		
		public ICondition Condition => ConditionParent;

		[SerializeField] private float _amount = 10f;

		public void OnNotInHand()
		{
			
		}

		public void OnThrow()
		{
			
		}

		
		public void StartFirstAction()
		{
			if (!CanUse()) return;
			
			PlayerHealth player = Context.Inventory.Controller.Health;

			if (player.CurrentHp >= player.MaxHp)
			{
				Context.Inventory.InvokeEvent(new OnShowPopupInfo_EVENT()
				{
					KeyEvent = _keyEvent,
					Message = "Already full life !",
					ColorBackground =  Color.lightGreen,
					Duration = 1,
					Priority = 3
				});
				
				return;
			}

			Context.SendToServer(this, new OnModuleDoAction_EVENT
			{
				ClientId = Context.Inventory.OwnerClientId,
				Target = player.NetworkObject,
				ValueF = _amount
			});

			ConsumeCondition(new OnModuleDoAction_EVENT());

		}

		public void StopFirstAction()
		{
			
		}

		public void ServerExecute(OnModuleDoAction_EVENT data)
		{
			PlayerHealth player = data.GetTarget().GetComponentInChildren<PlayerHealth>();

			ABPrint.Print("heal : " + player);
			
			if(player)
			{ 
				player.Heal(data.ValueF);
			}
		}
	}
}
