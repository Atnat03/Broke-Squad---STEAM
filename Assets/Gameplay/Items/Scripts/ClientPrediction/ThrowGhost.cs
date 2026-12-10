    using System;
    using System.Collections.Generic;
    using Bus;
    using MyPrint;
    using Unity.Netcode;
    using UnityEngine;

    namespace Gameplay.Items
    {
        public class ThrowGhost : MonoBehaviour
        {
            //Ghost life variables
            private const float ClaimTimeout = 2.5f;
            private const float MaxLifeTime = 4f;
            private const float BlendDuration = 0.35f;
            private const float SettledSpeed = 0.05f;
            
            private float _hitTime;
            private bool _hitDynamic;
            
            private const float StillTime = 0.15f;
            private float _stillTimer;
            
            private bool _frozen;
            private Vector3 _hitPos;
            private float _frozenAt;
            private const float ArriveRadius = 0.6f;
            private const float MaxFreeze = 0.7f;
            
            const float HandoffDelay = 0.05f;

            private float _speedTimer;
            private Vector3 _speedRefPos;
            private float _realSpeed = float.MaxValue;
            
            private const float FollowRamp = 0.7f;
            private const float RealSmoothTime = 0.1f;

            private bool _hit;
            private float _followStart = -1f;
            private Vector3 _realSmooth, _realVel;

            private const bool EnableFollow = false;
            
            private float _blendDuration;
            
            private float _claimedAt;

            private static readonly List<ThrowGhost> Alive = new();

            //Physic ghost variables
            private Rigidbody _rb;
            private float _age;
            private Action _onUnclaimed;

            //Real Item
            private ItemPickup _real;
            private bool _claimed;
            private Vector3 _lastRealPos;
            private readonly List<Renderer> _hiddenRenderers = new();
            private readonly List<Collider> _hiddenColliders = new();

            //Final Blend
            private bool _blending;
            private float _blendT;
            private Vector3 _blendFromPos;
            private Quaternion _blendFromRot;

            #region Creation

            public static void Create(ItemPickup prefab, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, Collider[] ignoredColliders, Action onUnclaimed = null)
            {
                //On Instancie un holder vide et pour pas faire proc les Awake, OnEnable sur sur ItemPickup, on le desactive
                GameObject holder = new GameObject("ThrowGhostHolder");
                holder.SetActive(false);
                
                GameObject go = Instantiate(prefab.gameObject, position, rotation, holder.transform);

                //On supprime tout les composant en dehors des collider et rigidbody et visuels
                MonoBehaviour[] comps = go.GetComponentsInChildren<MonoBehaviour>(true);
                
                for (int i = comps.Length - 1; i >= 0; i--)
                {
                    if (comps[i] is NetworkBehaviour || comps[i] is MonoBusListener)
                        DestroyImmediate(comps[i]);
                }
                DestroyImmediate(go.GetComponent<NetworkObject>());

                //Maintenant que le ghost est vide de logique, on peut l'enlever du parent.
                go.transform.SetParent(null, true);
                Destroy(holder);
                
                if (!go.TryGetComponent(out Rigidbody rb))
                {
                    Destroy(go);
                    onUnclaimed?.Invoke();
                    return;
                }
                
                //On set le rigidbody correctement pour qu'il colle avec ItemPickup
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.position = position;
                rb.rotation = rotation;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = velocity;
                rb.angularVelocity = angularVelocity;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                //On ajoute ce script sur le nouvel item
                ThrowGhost ghost = go.AddComponent<ThrowGhost>();
                ghost._rb = rb;
                
                //On s'abonne a la delegate passé en parametre une fois la claim reclamé
                ghost._onUnclaimed = onUnclaimed;
                Alive.Add(ghost);
                
                if(ignoredColliders != null)
                {
                    Collider[] ghostCols = go.GetComponentsInChildren<Collider>();
                    foreach (var gc in ghostCols)
                    {
                        foreach (var ic in ignoredColliders)
                        {
                            if (ic != null)
                                Physics.IgnoreCollision(gc, ic, true);
                        }
                    }
                }
                
                if (go.TryGetComponent(out BoxCollider box))
                    box.isTrigger = true;
            }

            #endregion

            #region Rencontre avec le vrai item

            //Une fois que le vrai ItemPickup a ete recu par le client, on appele son ghost pour vérifier son état
            public static bool TryClaim(ItemPickup real)
            {
                foreach (ThrowGhost ghost in Alive)
                {
                    if (ghost._claimed) continue;

                    ghost.Claim(real);
                    return true;
                }
                return false;
            }

            private void Claim(ItemPickup real)
            {
                _claimed = true;
                _claimedAt = Time.time;
                _real = real;
                _lastRealPos = real.transform.position;
                _speedRefPos = real.transform.position;
                _realSpeed = float.MaxValue;

                _realSmooth = real.transform.position;
                
                foreach (Renderer r in real.GetComponentsInChildren<Renderer>())
                {
                    if (r.enabled)
                    {
                        r.enabled = false;
                        _hiddenRenderers.Add(r);
                    }
                }

                foreach (Collider c in real.GetComponentsInChildren<Collider>())
                {
                    if (c.enabled)
                    {
                        c.enabled = false;
                        _hiddenColliders.Add(c);
                    }
                }
            }

            private void RevealReal()
            {
                foreach (Renderer r in _hiddenRenderers) 
                    if (r != null) 
                        r.enabled = true;
                
                foreach (Collider c in _hiddenColliders)
                    if (c != null) 
                        c.enabled = true;
                _hiddenRenderers.Clear();
                _hiddenColliders.Clear();
            }

            #endregion

            #region Vie du fantôme
            
            private void Update()
            {
                _age += Time.deltaTime;

                if (!_claimed)
                {
                    if (_age > ClaimTimeout) { _onUnclaimed?.Invoke(); Destroy(gameObject); }
                    return;
                }

                if (_real == null) { Destroy(gameObject); return; }

                if (!_blending)
                {
                    _speedTimer += Time.deltaTime;
                    if (_speedTimer >= 0.1f)
                    {
                        Vector3 realPos = _real.transform.position;
                        _realSpeed = (realPos - _speedRefPos).magnitude / _speedTimer;
                        _speedRefPos = realPos;
                        _speedTimer = 0f;
                    }
                    
                    // Le ghost est "posé" (pas besoin d'attendre le sleep de PhysX, qui est lent)
                    bool ghostStill = _rb.linearVelocity.sqrMagnitude < 0.0025f
                                      && _rb.angularVelocity.sqrMagnitude < 0.04f;
                    bool realStill = _realSpeed < SettledSpeed;

                    _stillTimer = (ghostStill && realStill) ? _stillTimer + Time.deltaTime : 0f;

                    if (_hit)
                    {
                        if (!_frozen) Freeze();

                        bool arrived = (_real.transform.position - _hitPos).sqrMagnitude < ArriveRadius * ArriveRadius;
                        if (arrived || Time.time - _frozenAt > MaxFreeze)
                            Destroy(gameObject); // OnDestroy -> RevealReal : le vrai item prend le relais
                        return;
                    }
                    
                    if (_stillTimer >= StillTime || _age > MaxLifeTime)
                        BeginBlend();
                    return;
                }

                _blendT += Time.deltaTime / BlendDuration;
                float t = Mathf.SmoothStep(0f, 1f, _blendT);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(_blendFromPos, _real.transform.position, t),
                    Quaternion.Slerp(_blendFromRot, _real.transform.rotation, t));

                if (_blendT >= 1f)
                    Destroy(gameObject);
            }

            private void Freeze()
            {
                _frozen = true;
                _frozenAt = Time.time;

                _rb.interpolation = RigidbodyInterpolation.None;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }
            
            private void BeginBlend()
            {
                float dist = Vector3.Distance(transform.position, _real.transform.position);
                float angle = Quaternion.Angle(transform.rotation, _real.transform.rotation);
                Debug.Log($"[Ghost] BLEND dist={dist:F3} angle={angle:F1}° age={_age:F2}");

                if (dist < 0.03f && angle < 3f) { Destroy(gameObject); return; }

                _blendDuration = _hitDynamic ? 0.12f : 0.2f;
                _blendT = 0f;
                _blending = true;
                _blendFromPos = transform.position;
                _blendFromRot = transform.rotation;

                _rb.interpolation = RigidbodyInterpolation.None;
                _rb.isKinematic = true;
            }

            private void OnDestroy()
            {
                Alive.Remove(this);
                RevealReal();
            }

            private void FixedUpdate()
            {
                if (!EnableFollow) return;
                
                if (!_claimed || _real == null || _blending || !_hit) return;

                if (_followStart < 0f)
                {
                    _followStart = Time.time;
                    _realSmooth = _real.transform.position;
                    _realVel = Vector3.zero;
                }

                _realSmooth = Vector3.SmoothDamp(_realSmooth, _real.transform.position,
                    ref _realVel, RealSmoothTime, Mathf.Infinity, Time.fixedDeltaTime);

                float w = Mathf.Clamp01((Time.time - _followStart) / FollowRamp);
                w *= w;                                           // départ très doux
                float k = (1f - Mathf.Exp(-(4f + 10f * w) * Time.fixedDeltaTime)) * w;

                _rb.position        = Vector3.Lerp(_rb.position, _realSmooth, k);
                _rb.rotation        = Quaternion.Slerp(_rb.rotation, _real.transform.rotation, k);
                _rb.linearVelocity  = Vector3.Lerp(_rb.linearVelocity, _realVel, k);
                _rb.angularVelocity *= 1f - k;
            }
            
            private void OnCollisionEnter(Collision c)
            {
                if (c.collider.transform.root == transform.root) return;
                if (_hit || c.relativeVelocity.sqrMagnitude < 0.25f) return;

                _hit = true;
                _hitPos = transform.position;
                _hitTime = Time.time;
                _hitDynamic = c.rigidbody != null || c.collider.GetComponentInParent<NetworkObject>() != null;

                Debug.Log($"[Ghost] first hit age={_age:F2} with {c.collider.name} dynamic={_hitDynamic}");
            }
            
            #endregion
        }
    }