using Gameplay.Items;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
	public class KeyCondition : LDConditionModule
	{
		[Tooltip("Identifiant de la serrure.")]
		[SerializeField] private int _idKey;
		
		[Header("Sfx")]
		[SerializeField, SoundName] private string _sfxGoodKey;
		[SerializeField, SoundName] private string _sfxWrongKey;

		public bool IsOpen => _isOpen.Value;
		
		private readonly NetworkVariable<bool> _isOpen = new NetworkVariable<bool>();
		
		public override bool CanActivate(LDActivation activation)
		{
			if(IsOpen) return false;
			if (!activation.TryGetInstigator(out var playerNO)) return false;
			
			PlayerInventory inventory = playerNO.GetComponentInChildren<PlayerInventory>();
			if (inventory == null) return false;

			ItemInstance item = inventory.GetCurrentItemInHand();
			if (item == null) return false;

			foreach (IFirstAction first in item.FirstActionList)
			{
				if (first is OpenDoorModule key)
				{
					bool b = KeyFits(key.Range);
					
					if (b)
					{
						_isOpen.Value = true;
						first.Condition?.UseItem();
					}

					ReplicateSoundRpc(b);
					
					return b;
				}
			}

			return false;
		}

		[Rpc(SendTo.Everyone)]
		private void ReplicateSoundRpc(bool isGood)
		{
			InvokeEvent(new OnPlaySoundEvent
			{
				SoundName = isGood ? _sfxGoodKey : _sfxWrongKey,
				Position = transform.position
			});
		}
		
		private bool KeyFits(Vector2Int range)
		{
			if (range == new Vector2Int(-1, -1)) return true;
			return range.x <= _idKey && range.y >= _idKey;
		}
	}
}