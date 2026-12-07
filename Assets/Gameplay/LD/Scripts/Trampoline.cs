using Gameplay.Controller;
using UnityEngine;

namespace Gameplay.LD
{
    public class Trampoline : MonoBehaviour
    {
        [Header("Bounce")]
        [SerializeField] private float minBounceSpeed = 8f;
        [SerializeField] private float maxBounceSpeed = 30f;
        [SerializeField, Range(0f, 1.5f)] private float speedRetention = 0.9f;
        [SerializeField] private float cooldown = 0.15f;

        [Header("Surface check")]
        [SerializeField, Range(1f, 89f)] private float maxSurfaceAngle = 45f;
        [SerializeField] private float feetTolerance = 0.1f;
        [SerializeField] private bool bounceWhileStanding = true;

        [Header("Feedback")]
        [SerializeField, SoundName] private string bounceSound;
        [SerializeField] private Animator animator;

        private float _nextAllowedTime;

        private void OnCollisionEnter(Collision collision) => TryBounce(collision);

        private void OnCollisionStay(Collision collision)
        {
            if (bounceWhileStanding) TryBounce(collision);
        }

        private void TryBounce(Collision collision)
        {
            if (Time.time < _nextAllowedTime) return;

            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsOwner || player.Motor == null) return;

            if (!HitTop(collision, player)) return;

            float speed = Mathf.Clamp(Mathf.Max(minBounceSpeed, player.FallSpeed * speedRetention), minBounceSpeed, maxBounceSpeed);

            player.Bounce(speed);
            _nextAllowedTime = Time.time + cooldown;

            if (!string.IsNullOrEmpty(bounceSound)) player.PlaySound(bounceSound, 0.8f);
            if (animator != null) animator.SetTrigger("Bounce");
        }

        private bool HitTop(Collision collision, PlayerController player)
        {
            Vector3 up = transform.up;
            float minDot = Mathf.Cos(maxSurfaceAngle * Mathf.Deg2Rad);
            float feetHeight = Vector3.Dot(player.Body.FeetPosition, up);

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint c = collision.GetContact(i);
                
                bool flatEnough = Mathf.Abs(Vector3.Dot(c.normal, up)) >= minDot;
                bool feetAbove = feetHeight >= Vector3.Dot(c.point, up) - feetTolerance;

                if (flatEnough && feetAbove) return true;
            }
            return false;
        }
    }
}