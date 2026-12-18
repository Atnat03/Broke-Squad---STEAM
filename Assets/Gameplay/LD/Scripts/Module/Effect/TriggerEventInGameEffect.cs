using System;
using Gameplay.Controller;
using Gameplay.Other;
using UnityEngine;

namespace Gameplay.LD
{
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
		[SerializeField] private int _participationGain = 15;
		
		public override void Activate(LDActivation activation)
		{
			SendMessageEventInGame();
		}
		
		private void SendMessageEventInGame()
		{
			string message = string.Empty;
			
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
						string playerName = EventInGame_Utils.GetPlayerNameWithColor(player.PlayerName, player.PlayerColorId);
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
			
			InvokeEvent(new OnAddSuccess_EVENT
			{
				ClientID = transform.parent.GetComponentInChildren<InteractTrigger>().PlayerWhoTriggerId,
				Value = _participationGain
			});
		}
	}
}