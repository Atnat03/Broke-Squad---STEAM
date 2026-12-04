using System;
using Gameplay.Controller;
using Gameplay.Other;
using MyPrint;
using UnityEngine;
using UnityEngine.Events;

namespace Gameplay.LD
{
	public enum TypeMessage{Team, Player}
	
	[Serializable]
	public struct MessageToRecap
	{
		public TypeMessage Type;
		public string Message;
		public InteractTrigger InteractTrigger;
		public string MessageWithoutInteract;
	}

	public class TriggerEventInGameEffect : LDEffectModule
	{
		[SerializeField] private MessageToRecap _dataMessage;
		
		public override void Activate(LDActivation activation)
		{
			SendMessageEventInGame();
		}
		
		private void SendMessageEventInGame()
		{
			Debug.Log("Activate");
			
			string message = "Activated From TriggerEventInGameEffect";

			ABPrint.Print("Message : "  + message, ABColor.Pink);
			
			switch (_dataMessage.Type)
			{
				case TypeMessage.Team:
					message = $"The team {_dataMessage.Message}";
					break;
				case TypeMessage.Player:
					ulong playerId = transform.parent.GetComponentInChildren<InteractTrigger>().PlayerWhoTriggerId;
					
					PlayerController player = NetworkManager.ConnectedClients[playerId].PlayerObject.GetComponent<PlayerController>();
					
					if(player != null)
					{
						string playerName = player.PlayerName;
						message = $"{playerName} {_dataMessage.Message}";
						break;
					}
					
					message = $"{_dataMessage.Message}";
					
					break;
				default:
					throw new ArgumentOutOfRangeException();
			}

			if (_dataMessage.InteractTrigger)
			{
				message += $" with {_dataMessage.InteractTrigger.ItemNeedData.ItemName}";
			}
			else
			{
				message += $" {_dataMessage.MessageWithoutInteract}";
			}
			
			InvokeEvent(new OnAdd_EventInGame_EVENT
			{
				Message = message
			});
		}
	}
}