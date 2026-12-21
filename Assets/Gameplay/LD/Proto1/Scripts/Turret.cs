using Bus;
using Gameplay.IA;
using Gameplay.LD.Scripts;
using Gameplay.UI;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD.Proto1
{
    public class Turret : NetworkBusListener, IDamageable
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool canBeKilled = true;
        [SerializeField] private GameObject destroyedVfx;

        [Header("Damage feedback")]
        [SerializeField] private Renderer[] tintRenderers;
        [SerializeField] private Color damageColor = Color.red;
        [SerializeField] private Color deadColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        [SerializeField] private float flashDuration = 0.15f;

        [Header("Detection")]
        [SerializeField] private float detectionRange = 7f;
        [SerializeField] private bool requireLineOfSight = true;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private float switchMargin = 1.5f;
        [SerializeField] private float lostSightDelay = 0.5f;

        [Header("Shooting")]
        [SerializeField] private TurretProjectile projectilePrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float fireInterval = 1.5f;
        [SerializeField] private float aimOffsetY = 1f;

        [Header("Visuals")]
        [SerializeField] private Transform turretHead;
        [SerializeField] private float rotationSpeed = 8f;

        [Header("Laser")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Color idleLaserColor = new Color(1f, 0.8f, 0f, 0.6f);
        [SerializeField] private Color lockedLaserColor = new Color(1f, 0.1f, 0.1f, 1f);

        [Header("Inactive / Destroyed")]
        [SerializeField] private float inactivePitch = 60f;
        [SerializeField] private float inactiveRotationSpeed = 3f;
        [SerializeField] private float destroyedPitch = 85f;

        [Header("Target warning")]
        [SerializeField] private float warningCooldown = 8f;
        [SerializeField] private float warningDuration = 2f;
        [SerializeField] private int warningPriority = 1;
        [SerializeField] private Color warningColor = Color.softRed;

        private const ulong NoTarget = ulong.MaxValue;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static float nextWarningTime;

        private readonly NetworkVariable<bool> isActive = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<bool> isDead = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<float> health = new NetworkVariable<float>(100f);
        private readonly NetworkVariable<ulong> targetId = new NetworkVariable<ulong>(NoTarget);

        private float nextFireTime;
        private float lastSeenTime;
        private float flashTimer;
        private Vector3 restForward;
        private MaterialPropertyBlock propertyBlock;
        private Color[] baseColors;

        public bool IsActive => isActive.Value;
        public bool IsDead => isDead.Value;
        public float Health => health.Value;
        public float HealthNormalized => maxHealth > 0f ? health.Value / maxHealth : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetWarningCooldown() => nextWarningTime = 0f;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            restForward = Vector3.ProjectOnPlane(turretHead.forward, Vector3.up).normalized;
            if (restForward == Vector3.zero) restForward = Vector3.forward;

            if (IsServer) health.Value = maxHealth;

            CacheTint();

            isActive.OnValueChanged += OnStateChanged;
            isDead.OnValueChanged += OnStateChanged;
            targetId.OnValueChanged += OnTargetChanged;
            ListenToEvent<OnLockDownStart_EVENT>(_ => SetActive(true));
            ListenToEvent<OnLockDownEnd_EVENT>(_ => SetActive(false));
            RefreshVisuals();
        }

        public override void OnNetworkDespawn()
        {
            isActive.OnValueChanged -= OnStateChanged;
            isDead.OnValueChanged -= OnStateChanged;
            targetId.OnValueChanged -= OnTargetChanged;
            base.OnNetworkDespawn();
        }

        public void SetActive(bool value)
        {
            if (!IsServer || (value && isDead.Value)) return;

            isActive.Value = value;
            if (value) nextFireTime = Time.time + 0.5f;
            else targetId.Value = NoTarget;
        }

        public void ApplyDamage(float damage, NetworkObject source = null)
        {
            if (!IsServer || !canBeKilled || isDead.Value || damage <= 0f) return;

            health.Value = Mathf.Max(0f, health.Value - damage);
            DamageFlashClientRpc();
            if (health.Value <= 0f) Die();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DamageFlashClientRpc()
        {
            flashTimer = flashDuration;
            ApplyTint();
        }

        private void Die()
        {
            isDead.Value = true;
            isActive.Value = false;
            targetId.Value = NoTarget;
        }

        private void Update()
        {
            if (IsServer && isActive.Value && !isDead.Value) ServerLogic();

            if (flashTimer > 0f)
            {
                flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
                ApplyTint();
            }

            AimVisual();
            UpdateLaser();
        }

        private void ServerLogic()
        {
            NetworkObject target = FindTarget();
            targetId.Value = target != null ? target.NetworkObjectId : NoTarget;

            if (target == null || Time.time < nextFireTime || !CanSee(target)) return;

            nextFireTime = Time.time + fireInterval;
            Fire(AimPoint(target));
        }

        private NetworkObject FindTarget()
        {
            NetworkObject closest = FindClosestVisiblePlayer();

            if (TryGetTarget(out NetworkObject current))
            {
                if (CanSee(current))
                {
                    lastSeenTime = Time.time;
                    bool muchCloser = DistanceTo(current) - DistanceTo(closest) > switchMargin;
                    return muchCloser ? closest : current;
                }

                if (Time.time - lastSeenTime < lostSightDelay) return current;
            }

            lastSeenTime = Time.time;
            return closest;
        }

        private NetworkObject FindClosestVisiblePlayer()
        {
            NetworkObject closest = null;

            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (player == null || !CanSee(player)) continue;
                if (closest == null || DistanceTo(player) < DistanceTo(closest)) closest = player;
            }

            return closest;
        }

        private Vector3 AimPoint(NetworkObject target) => target.transform.position + Vector3.up * aimOffsetY;

        private float DistanceTo(NetworkObject target) => Vector3.Distance(turretHead.position, AimPoint(target));

        private bool CanSee(NetworkObject target)
        {
            float distance = DistanceTo(target);
            if (distance > detectionRange) return false;
            if (!requireLineOfSight) return true;

            Vector3 origin = turretHead.position;
            Vector3 direction = (AimPoint(target) - origin).normalized;

            foreach (var hit in Physics.RaycastAll(origin, direction, distance, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<TurretProjectile>() != null) continue;

                var netObject = hit.collider.GetComponentInParent<NetworkObject>();
                if (netObject != null && netObject.IsPlayerObject) continue;

                return false;
            }

            return true;
        }

        private void Fire(Vector3 aimPoint)
        {
            Vector3 direction = (aimPoint - muzzle.position).normalized;

            var projectile = Instantiate(projectilePrefab, muzzle.position, Quaternion.LookRotation(direction));
            projectile.GetComponent<NetworkObject>().Spawn(true);
            projectile.Init(direction);
        }

        private bool TryGetTarget(out NetworkObject target)
        {
            target = null;
            return targetId.Value != NoTarget &&
                   NetworkManager.Singleton != null &&
                   NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(targetId.Value, out target);
        }

        private void OnTargetChanged(ulong previous, ulong current)
        {
            var localPlayer = NetworkManager.LocalClient?.PlayerObject;
            if (localPlayer == null || current != localPlayer.NetworkObjectId) return;
            if (Time.time < nextWarningTime) return;

            nextWarningTime = Time.time + warningCooldown;

            InvokeEvent(new OnShowPopupInfo_EVENT
            {
                KeyEvent = "turret_targeted",
                Message = "You are targeted by a turret !",
                ColorBackground = warningColor,
                Priority = warningPriority,
                Duration = warningDuration
            });
        }

        private void AimVisual()
        {
            if (turretHead == null) return;

            Vector3 direction = restForward;
            float speed = rotationSpeed;

            if (isDead.Value || !isActive.Value)
            {
                float pitch = isDead.Value ? destroyedPitch : inactivePitch;
                Vector3 right = Vector3.Cross(Vector3.up, restForward);
                direction = Quaternion.AngleAxis(pitch, right) * restForward;
                speed = inactiveRotationSpeed;
            }
            else if (TryGetTarget(out NetworkObject target))
            {
                direction = AimPoint(target) - turretHead.position;
            }

            if (direction.sqrMagnitude < 0.001f) return;

            turretHead.rotation = Quaternion.Slerp(turretHead.rotation, Quaternion.LookRotation(direction), speed * Time.deltaTime);
        }

        private void UpdateLaser()
        {
            if (lineRenderer == null) return;

            lineRenderer.enabled = isActive.Value && !isDead.Value;
            if (!lineRenderer.enabled) return;

            Vector3 start = muzzle.position;
            Vector3 end = start + muzzle.forward * detectionRange;
            Color color = idleLaserColor;

            if (TryGetTarget(out NetworkObject target))
            {
                end = AimPoint(target);
                color = lockedLaserColor;
            }
            else if (Physics.Raycast(start, muzzle.forward, out RaycastHit hit, detectionRange, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
            }

            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, start);
            lineRenderer.SetPosition(1, end);
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        private void CacheTint()
        {
            if (tintRenderers == null || tintRenderers.Length == 0)
                tintRenderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(),
                    r => !(r is LineRenderer || r is ParticleSystemRenderer));

            propertyBlock = new MaterialPropertyBlock();
            baseColors = new Color[tintRenderers.Length];

            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var material = tintRenderers[i] != null ? tintRenderers[i].sharedMaterial : null;
                baseColors[i] = Color.white;

                if (material == null) continue;
                if (material.HasProperty(BaseColorId)) baseColors[i] = material.GetColor(BaseColorId);
                else if (material.HasProperty(ColorId)) baseColors[i] = material.GetColor(ColorId);
            }
        }

        private void ApplyTint()
        {
            if (baseColors == null) return;

            float flash = flashDuration > 0f ? flashTimer / flashDuration : 0f;

            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var r = tintRenderers[i];
                if (r == null) continue;

                Color color = isDead.Value ? deadColor : Color.Lerp(baseColors[i], damageColor, flash);

                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, color);
                propertyBlock.SetColor(ColorId, color);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        private void OnStateChanged(bool previous, bool current) => RefreshVisuals();

        private void RefreshVisuals()
        {
            if (lineRenderer != null) lineRenderer.enabled = isActive.Value && !isDead.Value;
            if (destroyedVfx != null) destroyedVfx.SetActive(isDead.Value);
            ApplyTint();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(turretHead != null ? turretHead.position : transform.position, detectionRange);
        }
    }
}