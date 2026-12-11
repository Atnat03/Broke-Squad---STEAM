using System.Collections;
using Gameplay.Animation;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
	public class LockAnimationUsingEffect : LDEffectModule
	{
		[SerializeField] private float _duration = 1f;
		[SerializeField] private HandSide _handSide = HandSide.Left;

		private Coroutine _busyRoutine;

		public override EffectTarget RunsOn => EffectTarget.AllClients;

		public override void Activate(LDActivation activation)
		{
			if (Context.IsServer && _busyRoutine == null)
				_busyRoutine = StartCoroutine(LockBusyCoroutine());

			if (!activation.TryGetInstigator(out NetworkObject instigator))
				return;

			PlayerUseAnimation animation = instigator.GetComponentInChildren<PlayerUseAnimation>(true);

			if (animation == null)
			{
				Debug.LogWarning("PlayerUseAnimation introuvable sur l'instigator.");
				return;
			}

			IUseAnimationUser user = instigator.GetComponent<IUseAnimationUser>();
			if(user == null)
			{
				Debug.LogWarning("IUseAnimationUser introuvable sur l'instigator.");
				return;
			}

			animation.BeginUse(_duration, _handSide);
		}

		private IEnumerator LockBusyCoroutine()
		{
			Context.SetFlag(LDFlag.Busy, true);

			yield return new WaitForSeconds(_duration);

			Context.SetFlag(LDFlag.Busy, false);
			_busyRoutine = null;
		}
	}
}