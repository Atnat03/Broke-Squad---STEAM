using Bus;
using SFX_Manage;
using UnityEngine;

namespace Gameplay.LD
{
	public class SfxEffect : LDEffectModule
	{
		[SerializeField, SoundName] private string[] _sounds;
		[SerializeField, Range(0f, 1f)] private float _volume = 0.5f;
		[SerializeField] private Vector2 _pitchRange = new Vector2(0.95f, 1.05f);
		[SerializeField] private bool _is2D;

		public override EffectTarget RunsOn => EffectTarget.AllClients;

		public override void Activate(LDActivation activation)
		{
			if (_sounds == null || _sounds.Length == 0) return;

			EventBus.InvokeEvent(new OnPlaySoundEvent
			{
				SoundName = _sounds[Random.Range(0, _sounds.Length)],
				Position = transform.position,
				Volume = _volume,
				Pitch = Random.Range(_pitchRange.x, _pitchRange.y),
				Is2D = _is2D
			});
		}
	}
}