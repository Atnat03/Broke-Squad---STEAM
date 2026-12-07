using System.Collections.Generic;
using Bus;
using Gameplay.IA;
using Gameplay.LD.Scripts;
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

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly NetworkVariable<bool> isActive = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<bool> isDead = new NetworkVariable<bool>(false);
        private readonly NetworkVariable<float> health = new NetworkVariable<float>(100f);
        private readonly NetworkVariable<ulong> targetId = new NetworkVariable<ulong>(ulong.MaxValue);

        private float nextFireTime;
        private Vector3 restForward;
        private MaterialPropertyBlock propertyBlock;
        private Color[] baseColors;
        private float flashTimer;

        public bool IsActive => isActive.Value;
        public bool IsDead => isDead.Value;
        public float Health => health.Value;
        public float HealthNormalized => maxHealth > 0f ? health.Value / maxHealth : 0f;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            restForward = turretHead.forward;
            restForward.y = 0f;
            if (restForward.sqrMagnitude < 0.001f) restForward = Vector3.forward;
            restForward.Normalize();

            if (IsServer) health.Value = maxHealth;

            CacheTint();

            isActive.OnValueChanged += OnStateChanged;
            isDead.OnValueChanged += OnStateChanged;
            ListenToEvent<OnLockDownStart_EVENT>(_ => SetActive(true));
            ListenToEvent<OnLockDownEnd_EVENT>(_ => SetActive(false));
            RefreshVisuals();
        }

        public override void OnNetworkDespawn()
        {
            isActive.OnValueChanged -= OnStateChanged;
            isDead.OnValueChanged -= OnStateChanged;
            base.OnNetworkDespawn();
        }

        private void OnStateChanged(bool previous, bool current) => RefreshVisuals();

        public void SetActive(bool value)
        {
            if (!IsServer) return;
            if (value && isDead.Value) return;

            isActive.Value = value;
            if (!value) targetId.Value = ulong.MaxValue;
            else nextFireTime = Time.time + 0.5f;
        }

        public void ApplyDamage(float damage, NetworkObject source = null)
        {
            if (!IsServer) return;
            if (!canBeKilled || isDead.Value || damage <= 0f) return;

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
            targetId.Value = ulong.MaxValue;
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

        private void CacheTint()
        {
            var list = new List<Renderer>();
            if (tintRenderers != null && tintRenderers.Length > 0)
            {
                list.AddRange(tintRenderers);
            }
            else
            {
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    if (r is LineRenderer || r is ParticleSystemRenderer) continue;
                    list.Add(r);
                }
            }

            tintRenderers = list.ToArray();
            propertyBlock = new MaterialPropertyBlock();
            baseColors = new Color[tintRenderers.Length];

            for (int i = 0; i < tintRenderers.Length; i++)
            {
                Color c = Color.white;
                var mat = tintRenderers[i] != null ? tintRenderers[i].sharedMaterial : null;
                if (mat != null)
                {
                    if (mat.HasProperty(BaseColorId)) c = mat.GetColor(BaseColorId);
                    else if (mat.HasProperty(ColorId)) c = mat.GetColor(ColorId);
                }
                baseColors[i] = c;
            }
        }

        private void ApplyTint()
        {
            if (baseColors == null) return;

            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var r = tintRenderers[i];
                if (r == null) continue;

                Color c;
                if (isDead.Value) c = deadColor;
                else if (flashTimer > 0f && flashDuration > 0f)
                    c = Color.Lerp(baseColors[i], damageColor, flashTimer / flashDuration);
                else c = baseColors[i];

                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, c);
                propertyBlock.SetColor(ColorId, c);
                r.SetPropertyBlock(propertyBlock);
            }
        }

        private void ServerLogic()
        {
            NetworkObject target = FindClosestTarget();
            targetId.Value = target != null ? target.NetworkObjectId : ulong.MaxValue;

            if (target == null || Time.time < nextFireTime) return;

            nextFireTime = Time.time + fireInterval;
            Fire(target.transform.position + Vector3.up * aimOffsetY);
        }

        private NetworkObject FindClosestTarget()
        {
            NetworkObject best = null;
            float bestDist = detectionRange;
            Vector3 origin = muzzle.position;

            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (player == null) continue;

                Vector3 pos = player.transform.position + Vector3.up * aimOffsetY;
                float d = Vector3.Distance(origin, pos);
                if (d > bestDist) continue;

                if (requireLineOfSight &&
                    Physics.Linecast(origin, pos, obstacleMask, QueryTriggerInteraction.Ignore))
                    continue;

                best = player;
                bestDist = d;
            }
            return best;
        }

        private void Fire(Vector3 aimPoint)
        {
            Vector3 dir = (aimPoint - muzzle.position).normalized;

            var proj = Instantiate(projectilePrefab, muzzle.position, Quaternion.LookRotation(dir));
            proj.GetComponent<NetworkObject>().Spawn(true);
            proj.Init(dir);
        }

        private bool TryGetTarget(out NetworkObject target)
        {
            target = null;
            return targetId.Value != ulong.MaxValue &&
                   NetworkManager.Singleton != null &&
                   NetworkManager.Singleton.SpawnManager.SpawnedObjects
                       .TryGetValue(targetId.Value, out target);
        }

        private void AimVisual()
        {
            if (turretHead == null) return;

            Quaternion desired;
            float speed;

            if (isDead.Value || !isActive.Value)
            {
                float pitch = isDead.Value ? destroyedPitch : inactivePitch;
                Vector3 right = Vector3.Cross(Vector3.up, restForward);
                Vector3 downDir = Quaternion.AngleAxis(pitch, right) * restForward;
                desired = Quaternion.LookRotation(downDir);
                speed = inactiveRotationSpeed;
            }
            else if (TryGetTarget(out NetworkObject target))
            {
                Vector3 dir = (target.transform.position + Vector3.up * aimOffsetY) - turretHead.position;
                if (dir.sqrMagnitude < 0.001f) return;
                desired = Quaternion.LookRotation(dir);
                speed = rotationSpeed;
            }
            else
            {
                desired = Quaternion.LookRotation(restForward);
                speed = rotationSpeed;
            }

            turretHead.rotation = Quaternion.Slerp(turretHead.rotation, desired, speed * Time.deltaTime);
        }

        private void UpdateLaser()
        {
            if (lineRenderer == null) return;

            bool showLaser = isActive.Value && !isDead.Value;
            lineRenderer.enabled = showLaser;
            if (!showLaser) return;

            Vector3 start = muzzle.position;
            Vector3 end;
            Color color;

            if (TryGetTarget(out NetworkObject target))
            {
                end = target.transform.position + Vector3.up * aimOffsetY;
                color = lockedLaserColor;
            }
            else
            {
                end = start + muzzle.forward * detectionRange;
                if (Physics.Raycast(start, muzzle.forward, out RaycastHit hit, detectionRange,
                        obstacleMask, QueryTriggerInteraction.Ignore))
                    end = hit.point;
                color = idleLaserColor;
            }

            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, start);
            lineRenderer.SetPosition(1, end);
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        private void RefreshVisuals()
        {
            if (lineRenderer != null) lineRenderer.enabled = isActive.Value && !isDead.Value;
            if (destroyedVfx != null) destroyedVfx.SetActive(isDead.Value);
            ApplyTint();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
        }
    }
}