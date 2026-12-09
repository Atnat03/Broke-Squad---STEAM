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

		public void BeginUse(float duration, HandSide handSide)
		{
			if (_routine != null) return;
			Debug.Log("[Anim] Begin use pass");

			_routine = StartCoroutine(UseAnimation(duration, handSide));
		}

		private IEnumerator UseAnimation(float duration, HandSide handSide)
		{
			_hands.Hide(handSide);
			_animator.SetBool(_usingHash, true);

			_controller.Stun(duration);
			yield return new WaitForSeconds(duration);

			_animator.SetBool(_usingHash, false);
			_hands.Show(handSide);

			_routine = null;
		}

		[ContextMenu("Test Use Animation")]
		private void Test() => BeginUse(1f, HandSide.Left);
	}
}
