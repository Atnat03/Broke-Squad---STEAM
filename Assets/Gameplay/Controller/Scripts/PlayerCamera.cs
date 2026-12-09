using System;
using Bus;
using Unity.VisualScripting;
using UnityEngine;

namespace Gameplay.Controller
{
    [RequireComponent(typeof(Camera))]
    public class PlayerCamera : MonoBusListener
    {
        
        [SerializeField] private CameraProfileSO profile;
        public bool autoUpdateProfileValue = true;
        
        [Header("References")]
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform eyeTarget;
        [SerializeField] private CameraShake shake;

        [Header("Look")]
        [SerializeField] private float sensX = 0.1f;
        [SerializeField] private float sensY = 0.1f;
        private int _maxLookAngle = 90;
        private int _minLookAngle = -90;

        [Header("Follow")]
        private float _verticalSmoothTime = 0.08f;
        private float _followReferenceSpeed = 7f;
        private float _speedFactorLerp = 12f;

        [Header("Follow - Still")]
         private float _horizontalSmoothTimeStill = 0.1f;
         private float _maxHorizontalLagStill = 0.15f;

        [Header("Follow - Fast")]
         private float _horizontalSmoothTimeFast = 0f;
         private float _maxHorizontalLagFast = 0.02f;

        [Header("FOV")]
         private float _baseFov = 70f;
         private float _crouchFov = 62f;
         private float _sprintFov = 78f;
         private float _fovLerpSpeed = 8f;

        [Header("Head bob")]
        private bool _bobEnabled = true;
        private BobProfile _walkBob = new BobProfile { amplitudeY = 0.025f, amplitudeX = 0.015f, roll = 0.3f, frequency = 1.6f };
        private BobProfile _sprintBob = new BobProfile { amplitudeY = 0.04f, amplitudeX = 0.025f, roll = 0.6f, frequency = 2.2f };
        private BobProfile _crouchBob = new BobProfile { amplitudeY = 0.015f, amplitudeX = 0.01f, roll = 0.2f, frequency = 1.1f };
        private BobProfile _downBob = new BobProfile { amplitudeY = 0.015f, amplitudeX = 0.01f, roll = 0.2f, frequency = 0.7f };
        private float _backwardBobMultiplier = 0f;
        private float _profileLerpSpeed = 6f;
        private float _bobFadeIn = 0.15f;
        private float _bobFadeOut = 0.25f;
        
        [Header("Lean")]
        private bool _leanEnabled = true;
        private float _leanDistance = 0.45f;    
        private float _leanRollAngle = 12f;      
        private float _leanDip = 0.01f;          
        private float _leanSmoothTime = 0.08f;
        private float _leanCameraRadius = 0.15f;
        private float _leanWallPadding = 0.05f;
        private float _leanModeSensitivity = 0.02f;
        private bool _invertLeanMode = false;
        private bool _lockControllerOnLean = true;
        private bool _leanMode;
        private float _leanEffective;
        public float LeanValue => _leanEffective;
        
        public bool IsLeanMode => _leanMode;
        public float Pitch => _xRotation;
        public bool LocksController => (_leanMode && _lockControllerOnLean) || (_override?.LocksController ?? false);
        
        public bool HasOverride => _override != null && _override.LocksController;
        public void ReleaseOverride() => _override?.Release();
        public bool CamIsLock { get; set; }

        private float _leanModeValue;
        [SerializeField] private LayerMask leanObstacleMask; 
        
        private float _leanAmount;  
        private float _leanVel;

        private Camera _cam;
        private Vector2 _mouseMovement;
        private float _xRotation;
        private float _yRotation;

        private Vector3 _smoothPos;
        private Vector3 _velH;
        private float _velY;
        private float _speedFactor;

        private BobProfile _bob;
        private float _bobPhase;
        private float _bobWeight;
        private float _backwardFactor;
        
        private ICameraOverride _override;
        private float _lastWeight;
        private float _sensMultiplier = 1f;
        public float OverrideWeight => _override?.Weight ?? 0f;

        
        
        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _sensMultiplier = PlayerPrefs.GetFloat("MouseSensitivity", 1f);
            playerInput.OnMouseMovement += OnMouseMove;
            playerInput.OnLeanInput += EnterLeanMode;
            playerInput.OnLeanInputCanceled += ExitLeanMode;
            _bob = _walkBob;
            ListenToEvent<SensitivityChange_EVENT>(_ => ReloadSensitivity());
        }

        protected override void OnDestroy()
        {
            playerInput.OnMouseMovement -= OnMouseMove;
            playerInput.OnLeanInput -= EnterLeanMode;
            playerInput.OnLeanInputCanceled -= ExitLeanMode;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _cam.fieldOfView = _baseFov;
            _smoothPos = eyeTarget.position;
        }

        private void Update()
        {
            if(autoUpdateProfileValue) GetDataFromProfile();

            if (!player.InputEnabled) return;
            if (_override != null && player.IsDown) _override.Release();
            
            
            if (_leanMode && _override == null) 
            {
                float dir = _invertLeanMode ? -1f : 1f;
                _leanModeValue = Mathf.Clamp(_leanModeValue + _mouseMovement.x * _leanModeSensitivity * dir, -1f, 1f);
            }
            else
            {
                _yRotation += _mouseMovement.x * sensX * _sensMultiplier;
                _xRotation -= _mouseMovement.y * sensY * _sensMultiplier;
                _xRotation = Mathf.Clamp(_xRotation, _minLookAngle, _maxLookAngle);
                _override?.ProcessLook(ref _yRotation, ref _xRotation);
            }

            player.SetYaw(_yRotation);
        }

        private void LateUpdate()
        {
            
            if (CamIsLock) return;
            if (shake == null) Debug.LogWarning("PlayerCamera: shake reference is NULL");
            else if (shake.CurrentOffset != Vector3.zero) Debug.Log($"shake offset {shake.CurrentOffset}");
            
            Debug.Log(shake.CurrentOffset != Vector3.zero);
            float dt = Time.deltaTime;

            UpdateFov(dt);
            UpdateFollow(dt);
            
            Vector3 bobOffset = UpdateBob(dt, out float bobRoll);

            Quaternion yawOnly = Quaternion.Euler(0f, _yRotation, 0f);
            Vector3 leanOffset = UpdateLean(dt, yawOnly, out float leanRoll);

            Quaternion look = Quaternion.Euler(_xRotation, _yRotation, 0f);
            Vector3 shakeOffset = shake != null ? look * shake.CurrentOffset : Vector3.zero;
            
            var pose = new CameraPose
            {
                position = _smoothPos + yawOnly * (bobOffset + leanOffset) + shakeOffset,
                rotation = look * Quaternion.Euler(0f, 0f, bobRoll + leanRoll),
                fov = _cam.fieldOfView
            };

            if (_override != null)
            {
                _override.Tick(dt);
                pose = _override.Apply(pose);
                if (_override.IsFinished) _override = null;
            }

            transform.SetPositionAndRotation(pose.position, pose.rotation);
            _cam.fieldOfView = pose.fov;
            
            float w = OverrideWeight;
            if (!Mathf.Approximately(w, _lastWeight))
            {
                _lastWeight = w;
                InvokeEvent(new KeyholeWeightChanged_EVENT { Weight = w });
            }
            
        }

        public void ReloadSensitivity() => _sensMultiplier = PlayerPrefs.GetFloat("MouseSensitivity", 1f);
        private void OnMouseMove(Vector2 value) => _mouseMovement = value;
        private void EnterLeanMode() => _leanMode = true;

        public void SetOverride(ICameraOverride o)
        {
            _override = o;
            _leanMode = false;
            _leanModeValue = 0f;
            o.OnEnter(ref _yRotation, ref _xRotation);
        }
        
        private void ExitLeanMode()
        {
            _leanMode = false;
            _leanModeValue = 0f; 
        }
        
        private void UpdateFov(float dt)
        {
            float target = player.IsCrouching ? _crouchFov
                : player.IsSprinting ? _sprintFov
                : _baseFov;

            float alpha = 1f - Mathf.Exp(-_fovLerpSpeed * dt);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, target, alpha);
        }

        private void UpdateFollow(float dt)
        {
            Vector3 target = eyeTarget.position;

            float rawFactor = Mathf.Clamp01(player.HorizontalVelocity.magnitude / _followReferenceSpeed);
            _speedFactor = Mathf.Lerp(_speedFactor, rawFactor, 1f - Mathf.Exp(-_speedFactorLerp * dt));

            float smoothTime = Mathf.Lerp(_horizontalSmoothTimeStill, _horizontalSmoothTimeFast, _speedFactor);
            float maxLag = Mathf.Lerp(_maxHorizontalLagStill, _maxHorizontalLagFast, _speedFactor);

            Vector3 h = new Vector3(_smoothPos.x, 0f, _smoothPos.z);
            Vector3 hTarget = new Vector3(target.x, 0f, target.z);

            h = smoothTime > 0.0001f
                ? Vector3.SmoothDamp(h, hTarget, ref _velH, smoothTime)
                : hTarget;

            Vector3 offset = h - hTarget;
            if (offset.sqrMagnitude > maxLag * maxLag)
                h = hTarget + offset.normalized * maxLag;

            float y = _verticalSmoothTime > 0.0001f
                ? Mathf.SmoothDamp(_smoothPos.y, target.y, ref _velY, _verticalSmoothTime)
                : target.y;

            _smoothPos = new Vector3(h.x, y, h.z);
        }

        private Vector3 UpdateBob(float dt, out float roll)
        {
            roll = 0f;
            if (!_bobEnabled || player.NoclipActive) return Vector3.zero;

            Vector3 horizVel = player.HorizontalVelocity;
            bool moving = player.IsGrounded && horizVel.magnitude > 0.1f;

            BobProfile targetProfile = player.IsCrouching ? _crouchBob
                : player.IsSprinting ? _sprintBob
                : _walkBob;
            if (player.IsDown) targetProfile = _downBob;
            
            
            _bob = BobProfile.Lerp(_bob, targetProfile, 1f - Mathf.Exp(-_profileLerpSpeed * dt));
            
            float targetBackward = moving ? Mathf.Clamp01(-player.ForwardDot) : 0f; 
            _backwardFactor = Mathf.Lerp(_backwardFactor, targetBackward, 1f - Mathf.Exp(-_profileLerpSpeed * dt));
            
            float backwardScale = Mathf.Lerp(1f, _backwardBobMultiplier, _backwardFactor);

            float fade = Mathf.Max(0.01f, moving ? _bobFadeIn : _bobFadeOut);
            _bobWeight = Mathf.MoveTowards(_bobWeight, moving ? 1f : 0f, dt / fade);

            _bobPhase = (_bobPhase + _bob.frequency * dt * Mathf.PI * 2f) % (Mathf.PI * 2f);

            float weight = _bobWeight * backwardScale;

            float x = Mathf.Sin(_bobPhase) * _bob.amplitudeX * weight;
            float y = Mathf.Sin(_bobPhase * 2f) * _bob.amplitudeY * weight;
            roll = Mathf.Sin(_bobPhase) * _bob.roll * weight;
            
            return new Vector3(x, y, 0f);
        }

        private Vector3 UpdateLean(float dt, Quaternion yawOnly, out float roll)
        {
            float input = _leanMode ? _leanModeValue : player.LeanInput;
            float target = _leanEnabled && !player.IsSprinting ? input : 0f;
            _leanAmount = Mathf.SmoothDamp(_leanAmount, target, ref _leanVel, _leanSmoothTime);

            roll = 0f;
            if (Mathf.Abs(_leanAmount) < 0.001f)
            {
                _leanEffective = 0f;    
                return Vector3.zero;
            }

            float side = Mathf.Sign(_leanAmount);
            float wanted = Mathf.Abs(_leanAmount) * _leanDistance;
            float allowed = wanted;
            
            Vector3 dir = yawOnly * Vector3.right * side;
            if (Physics.SphereCast(_smoothPos, _leanCameraRadius, dir, out RaycastHit hit,
                    wanted + _leanWallPadding, leanObstacleMask, QueryTriggerInteraction.Ignore))
            {
                allowed = Mathf.Max(0f, hit.distance - _leanWallPadding);
            }
            
            float effective = _leanDistance > 0f ? allowed / _leanDistance : 0f;
            _leanEffective = side * effective;

            roll = -side * effective * _leanRollAngle;
            return new Vector3(side * allowed, -effective * _leanDip, 0f);
        }

        void GetDataFromProfile()
        {
            if(profile == null) return;
            _verticalSmoothTime = profile.verticalSmoothTime;
            _followReferenceSpeed = profile.followReferenceSpeed;
            _speedFactorLerp = profile.speedFactorLerp;
            _horizontalSmoothTimeStill = profile.horizontalSmoothTimeStill;
            _maxHorizontalLagStill = profile.maxHorizontalLagStill;
            _horizontalSmoothTimeFast = profile.horizontalSmoothTimeFast;
            _maxHorizontalLagFast = profile.maxHorizontalLagFast;
            _baseFov = profile.baseFov;
            _crouchFov = profile.crouchFov;
            _sprintFov = profile.sprintFov;
            _fovLerpSpeed = profile.fovLerpSpeed;
            _bobEnabled = profile.bobEnabled;
            _walkBob = profile.walkBob;
            _sprintBob = profile.sprintBob;
            _crouchBob = profile.crouchBob;
            _fovLerpSpeed = profile.fovLerpSpeed;
            _bobFadeIn = profile.bobFadeIn;
            _bobFadeOut = profile.bobFadeOut;
            _profileLerpSpeed = profile.profileLerpSpeed;
            _backwardBobMultiplier = profile.backwardBobMultiplier;
            _maxLookAngle = profile.maxLookAngle;
            _minLookAngle = profile.minLookAngle;
            _leanEnabled = profile.leanEnabled;
            _leanDistance = profile.leanDistance;
            _leanRollAngle = profile.leanRollAngle;
            _leanDip = profile.leanDip;
            _leanSmoothTime = profile.leanSmoothTime;
            _leanCameraRadius = profile.leanCameraRadius;
            _leanWallPadding = profile.leanWallPadding;
            _downBob = profile.downBob;
            _leanModeSensitivity = profile.leanModeSensitivity;
            _invertLeanMode = profile.invertLeanMode;
            _lockControllerOnLean = profile.lockControllerOnLean;

        }
        
    }
}

[System.Serializable]
public struct BobProfile
{
    public float amplitudeY;
    public float amplitudeX;
    public float roll;
    public float frequency;

    public static BobProfile Lerp(BobProfile a, BobProfile b, float t) => new BobProfile
    {
        amplitudeY = Mathf.Lerp(a.amplitudeY, b.amplitudeY, t),
        amplitudeX = Mathf.Lerp(a.amplitudeX, b.amplitudeX, t),
        roll = Mathf.Lerp(a.roll, b.roll, t),
        frequency = Mathf.Lerp(a.frequency, b.frequency, t),
    };
}