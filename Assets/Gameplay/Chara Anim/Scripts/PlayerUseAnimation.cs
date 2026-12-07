using System.Collections;
using Gameplay.Controller;
using UnityEngine;

namespace Gameplay.Animation
{
	public class PlayerUseAnimation : MonoBehaviour, IUseAnimationUser
	{
		[SerializeField] private PlayerHands _hands;
		[SerializeField] private PlayerController _controller;
		[SerializeField] private Animator _animator;
		[SerializeField] private string _usingParam = "Using";

		private int _usingHash;
		private Coroutine _routine;

		private void Awake()
		{
			_usingHash = Animator.StringToHash(_usingParam);
		}

		public void BeginUse(float duration)
		{
			if (_routine != null) return;
			_routine = StartCoroutine(UseAnimation(duration));
		}

		private IEnumerator UseAnimation(float duration)
		{
			_hands.Hide(HandSide.Right);
			_animator.SetBool(_usingHash, true);
			
			_controller.Stun(duration);

			yield return new WaitForSeconds(duration);

			_animator.SetBool(_usingHash, false);
			_hands.Show(HandSide.Right);
			_routine = null;
		}

		[ContextMenu("Test Use Animation")]
		private void Test() => BeginUse(1f);
	}
}
